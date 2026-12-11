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
}
