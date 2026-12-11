using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UILayout;

namespace Stompbox
{
    public enum EStompboxInterfaceType
    {
        DAW,
        Mobile,
        Pedalboard
    }

    public class InterfaceBase : Dock
    {
        public static EStompboxInterfaceType InterfaceType { get; set; } = EStompboxInterfaceType.DAW;

        /// <summary>
        /// Called each frame by the layout, before it draws: rebuilds the interface when the client has a new program
        /// (<see cref="UpdateUI"/>), then brings status displays up to date (<see cref="UpdateStatus"/>) and fades the
        /// parameter value displays.
        /// </summary>
        public void UpdateInterface()
        {
            // A remote's plugin config may have arrived (nothing to do otherwise)
            pluginPicker?.UpdateDefinitions();

            if (StompboxClient.Instance.NeedUIReload)
            {
                UpdateUI();

                StompboxClient.Instance.NeedUIReload = false;
            }

            UpdateStatus();

            PluginInterfaceBase.UpdateValuePopups();
        }

        /// <summary>
        /// The interface's plugin picker, for every chain's add button and every plugin's "Swap Plugin": made on first
        /// use (an interface that adds no plugins never makes one), then kept.
        /// </summary>
        protected PluginPicker PluginPicker
        {
            get
            {
                if (pluginPicker == null)
                    pluginPicker = new PluginPicker();

                return pluginPicker;
            }
        }

        PluginPicker pluginPicker;

        /// <summary>Rebuilds the interface from the client's current program.</summary>
        protected virtual void UpdateUI()
        {
        }

        /// <summary>Brings status displays (DSP load, for example) up to date.</summary>
        protected virtual void UpdateStatus()
        {
        }

        protected void DoSavePresetAs()
        {
            Layout.Current.ShowTextInputPopup("File Name:", null, delegate (string presetName)
            {
                if (!string.IsNullOrEmpty(presetName))
                {
                    StompboxClient.Instance.SavePresetAs(presetName);
                }
            });
        }

        /// <summary>The client's presets in a drop-down, with the current one selected (or none).</summary>
        protected static void SetPresets(DropDown<int> dropDown)
        {
            dropDown.SetItems(StompboxClient.Instance.PresetNames.Select((name, index) => (name, index)), StompboxClient.Instance.CurrentPresetIndex);
        }

        /// <summary>The DSP load (maximum and minimum, from 0 to 1) as percentages: "12.3%/4.5%".</summary>
        protected static void UpdateDSPLoad(StringBuilderTextBlock text, float maxDSPLoad, float minDSPLoad)
        {
            StringBuilder builder = text.StringBuilder;

            builder.Clear();

            AppendPercent(builder, maxDSPLoad);
            builder.Append('/');
            AppendPercent(builder, minDSPLoad);
        }

        static void AppendPercent(StringBuilder builder, float load)
        {
            load *= 100;

            int whole = (int)load;

            builder.AppendNumber(whole);
            builder.Append('.');
            builder.AppendNumber((int)Math.Round((load - (float)whole) * 10));
            builder.Append('%');
        }

        public static InterfaceBase GetInterface()
        {
            switch (InterfaceType)
            {
                case EStompboxInterfaceType.DAW:
                    return new DAWInterface();
                case EStompboxInterfaceType.Mobile:
#if ANDROID
                    StompboxActivity.Instance.RequestedOrientation = Android.Content.PM.ScreenOrientation.UserPortrait;
#endif
                    return new MobileInterface();
                case EStompboxInterfaceType.Pedalboard:
#if ANDROID
                    StompboxActivity.Instance.RequestedOrientation = Android.Content.PM.ScreenOrientation.UserLandscape;
#endif
                    return new PedalboardInterface();
            }

            throw new InvalidOperationException();
        }

        public static void SetInterfaceType(EStompboxInterfaceType interfaceType)
        {
            InterfaceType = interfaceType;

            StompboxLayout.Instance.RootUIElement = GetInterface();
        }
    }

    public class ExtraOptionsButton : ImageButton
    {
        public ExtraOptionsButton(EStompboxInterfaceType currentInterfaceType)
            : base("MoreButton")
        {
            ClickAction = delegate
            {
                Layout.Current.ShowPopup(new ExtraOptionsMenu(currentInterfaceType), ContentBounds.Center);
            };
        }
    }

    public class ExtraOptionsMenu : Menu
    {
        public ExtraOptionsMenu(EStompboxInterfaceType currentInterfaceType)
        {
            List<MenuItem> menuItems = new();

            foreach (EStompboxInterfaceType type in Enum.GetValues(typeof(EStompboxInterfaceType)))
            {
                if (type != currentInterfaceType)
                {
                    menuItems.Add(new ContextMenuItem()
                    {
                        Text = "Switch to " + type.ToString() + " interface",
                        AfterCloseAction = delegate
                        {
                            InterfaceBase.SetInterfaceType(type);
                            StompboxClient.Instance.NeedUIReload = true;
                        }
                    });
                }
            }

            menuItems.Add(new ContextMenuItem()
            {
                Text = "Shut down stompbox",
                AfterCloseAction = delegate
                {
                    Layout.Current.ShowConfirmationPopup("Shut down!\n\nAre you sure?",
                        delegate
                        {
                            StompboxClient.Instance.SendCommand("Shutdown");
                        });
                }
            });

            SetMenuItems(menuItems);
        }
    }

    /// <summary>
    /// The Stompbox logo as a button: tinted yellow while the mouse is over it, and a click shows the About popup
    /// (<see cref="AboutPopup"/>). With or without its shadow (the DAW interface's has one, the Mobile one's not).
    /// </summary>
    public class StompboxLogoButton : Button
    {
        static readonly UIColor HoverColor = new UIColor(255, 220, 110);

        ShadowedImage shadowedLogo;
        ImageElement logo;

        public StompboxLogoButton(bool shadowed)
        {
            UIElement element;

            if (shadowed)
                element = shadowedLogo = new ShadowedImage("StompboxLogo");
            else
                element = logo = new ImageElement("StompboxLogo");

            PressedElement = element;
            UnpressedElement = element;

            ClickAction = AboutPopup.Show;
        }

        public override void HandleMouseOverChanged(bool isOver, in System.Numerics.Vector2 lastPosition, in System.Numerics.Vector2 position)
        {
            base.HandleMouseOverChanged(isOver, lastPosition, position);

            // A changed color is redrawn
            UIColor color = IsMouseOver ? HoverColor : UIColor.White;

            if (shadowedLogo != null)
                shadowedLogo.Color = color;
            else
                logo.Color = color;
        }
    }

    /// <summary>
    /// Stompbox's About popup, styled as the plugin info: "Stompbox v(version)" in the regular font, the copyright and
    /// the project's address muted, and a button that opens the GitHub project.
    /// </summary>
    public static class AboutPopup
    {
        const string ProjectUrl = "https://github.com/mikeoliphant/Stompbox";

        public static void Show()
        {
            UITheme theme = Layout.Current.Theme;

            // The version this was built as (StompboxPlugin's <Version>, or CI's for every app it packages)
            Version version = typeof(AboutPopup).Assembly.GetName().Version ?? new Version(0, 0, 0);

            VerticalStack contents = new VerticalStack()
            {
                ChildSpacing = PluginInterface.InfoSectionSpacing,
                Margin = new LayoutPadding(9)
            };

            contents.Children.Add(PluginInterface.InfoText("Stompbox v" + version.ToString(3), theme.Text, theme.Font));

            // A blank line between the copyright and the project's address
            VerticalStack details = new VerticalStack()
            {
                ChildSpacing = theme.SmallFont.TextHeight
            };
            contents.Children.Add(details);

            details.Children.Add(PluginInterface.InfoText("Copyright (c) 2023-2026 Mike Oliphant", theme.MutedText));
            details.Children.Add(PluginInterface.InfoText(ProjectUrl, theme.MutedText));

            Layout.Current.ShowPopup(new InputDialog(contents,
                new DialogInput
                {
                    Text = "Continue",
                    CloseOnInput = true,
                    IsPrimary = true,
                    IsCancel = true
                },
                new DialogInput
                {
                    Text = "View GitHub Project",
                    CloseOnInput = false,
                    Action = OpenProject
                }));
        }

        static void OpenProject()
        {
#if ANDROID
            StompboxActivity.Instance.StartActivity(new Android.Content.Intent(Android.Content.Intent.ActionView,
                Android.Net.Uri.Parse(ProjectUrl)));
#else
            // The default browser (xdg-open on Linux)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ProjectUrl) { UseShellExecute = true });
#endif
        }
    }
}
