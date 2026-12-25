using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using UILayout;

namespace Stompbox
{
    public class PluginChainDisplay : Dock
    {
        public string Name { get; private set; }
        public Action<PluginChainDisplay, PluginInterfaceBase> PluginClickAction { get; set; }

        /// <summary>The interface's plugin picker, for the add button and its plugins' "Swap Plugin".</summary>
        public PluginPicker PluginPicker { get; private set; }

        HorizontalStack pluginStack;

        List<IAudioPlugin> plugins = new List<IAudioPlugin>();
        TextButton addPluginButton;
        bool miniMode;

        // The plugins and the add button
        HorizontalStack chainStack;
        ChainDropHandler dropHandler;

        // What a drag over the chain outlines: the plugins and the add button, or a mini chain's whole row (the room
        // left of it takes drops too)
        UIElement dropArea;

        // The chain's row (its label, if any, is over it)
        HorizontalStack mainHStack;

        /// <summary>The height of the chain's row of plugins (its label not included); 0 for its content's.</summary>
        public float PluginHeight
        {
            get { return mainHStack.DesiredHeight; }
            set { mainHStack.DesiredHeight = value; }
        }

        public PluginChainDisplay(string name, bool miniMode, PluginPicker pluginPicker)
        {
            this.Name = name;
            this.miniMode = miniMode;
            this.PluginPicker = pluginPicker;

            VerticalAlignment = EVerticalAlignment.Top;

            mainHStack = new HorizontalStack() { VerticalAlignment = EVerticalAlignment.Stretch, ChildSpacing = 4 };

            if (!miniMode)
            {
                Children.Add(mainHStack);

                // The chain's heading, beside it
                if (Layout.Current.GetImage(name + "Chain") != null)
                    mainHStack.Children.Add(new ShadowedImage(name + "Chain") { VerticalAlignment = EVerticalAlignment.Center });
            }
            else
            {
                // The chain's name over its right end (the add button)
                VerticalStack labeledStack = new VerticalStack() { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch };
                Children.Add(labeledStack);

                labeledStack.Children.Add(new TextBlock(name)
                {
                    HorizontalAlignment = EHorizontalAlignment.Right,
                    TextColor = Layout.Current.Theme.Text
                });

                // The chain at the right, the room left of it taking drops (at the start: its first plugin is the nearest)
                HorizontalStack rowStack = new HorizontalStack() { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch };
                labeledStack.Children.Add(rowStack);

                rowStack.Children.Add(new UIElement
                {
                    HorizontalAlignment = EHorizontalAlignment.Stretch,
                    VerticalAlignment = EVerticalAlignment.Stretch,
                    DragDropHandler = new ChainSpaceDropHandler(this)
                });

                rowStack.Children.Add(mainHStack);

                dropArea = rowStack;
            }

            chainStack = new HorizontalStack() { VerticalAlignment = EVerticalAlignment.Stretch, ChildSpacing = 4 };
            mainHStack.Children.Add(chainStack);

            dropArea ??= chainStack;

            pluginStack = new HorizontalStack() { ChildSpacing = 0, VerticalAlignment = EVerticalAlignment.Stretch };
            chainStack.Children.Add(pluginStack);

            dropHandler = new ChainDropHandler(this);
            dropHandler.ListElement = pluginStack;
            dropHandler.InternalOnly = false;
            dropHandler.DragType = typeof(PluginInterfaceBase);
            pluginStack.DragDropHandler = dropHandler;

            dropHandler.DragCompleteAction = delegate (object dropObject)
            {
                PluginDropped(dropObject as PluginInterfaceBase);
            };

            // Labelled by the chain's heading or name
            chainStack.Children.Add(addPluginButton = new TextButton("+")
            {
                VerticalAlignment = EVerticalAlignment.Stretch,
                ClickAction = AddPlugin
            });

            // As tall as a full plugin (a mini chain's is as tall as its row)
            if (!miniMode)
                addPluginButton.DesiredHeight = PluginInterface.DefaultHeight;

            // A plugin dropped on the add button goes at the end of the chain
            addPluginButton.DragDropHandler = new ChainEndDropHandler(this, addPluginButton);
        }

        // Takes plugins dropped on the chain's plugins; the drop cue outlines the add button too (a mini chain's whole row)
        class ChainDropHandler : ListUIDragDropHandler
        {
            PluginChainDisplay chain;

            public ChainDropHandler(PluginChainDisplay chain)
            {
                this.chain = chain;
            }

            public override RectF GetDropCueOutline()
            {
                return chain.dropArea.LayoutBounds;
            }
        }

        // Takes plugins dropped in the room left of a mini chain as drops on its plugins: the list is the target, and a
        // drop left of its first plugin goes at the start
        class ChainSpaceDropHandler : DragDropHandler
        {
            PluginChainDisplay chain;

            public ChainSpaceDropHandler(PluginChainDisplay chain)
            {
                this.chain = chain;
            }

            public override UIElement AcceptsDrop(UIElement dragElement, object dropObject, in Touch touch)
            {
                return chain.dropHandler.AcceptsDrop(dragElement, dropObject, touch);
            }
        }

        // A plugin (full, or mini on mobile) was moved into this chain (or within it): the chain it came from and this
        // one are sent again
        void PluginDropped(PluginInterfaceBase dropInterface)
        {
            if (dropInterface.ChainDisplay != this)
            {
                dropInterface.ChainDisplay?.UpdateChain();

                dropInterface.ChainDisplay = this;
            }

            UpdateChain();
        }

        /// <summary>Moves a plugin dragged from a chain to the end of this one.</summary>
        public void DropAtEnd(UIElement dragElement, PluginInterfaceBase dropInterface)
        {
            (dragElement as ListUIElement)?.Children.Remove(dropInterface);

            pluginStack.Children.Add(dropInterface);

            PluginDropped(dropInterface);

            Layout.Current.UpdateLayout();
        }

        // Takes plugins dropped on a chain's add button
        class ChainEndDropHandler : DragDropHandler
        {
            PluginChainDisplay chain;
            UIElement button;

            public ChainEndDropHandler(PluginChainDisplay chain, UIElement button)
            {
                this.chain = chain;
                this.button = button;
            }

            public override UIElement AcceptsDrop(UIElement dragElement, object dropObject, in Touch touch)
            {
                return (dropObject is PluginInterfaceBase) ? button : null;
            }

            public override bool HandleDrop(UIElement dragElement, object dropObject, in Touch touch)
            {
                chain.DropAtEnd(dragElement, dropObject as PluginInterfaceBase);

                return true;
            }

            // The chain's cue with the marker after its last plugin (the button lights too: it's hovered)
            public override void HandleDragOver(UIElement target, object dropObject, in Touch touch)
            {
                RectF outline = chain.dropHandler.GetDropCueOutline();

                Layout.Current.SetDropCue(outline, chain.dropHandler.GetDropMarkerBounds(chain.pluginStack.Children.Count, outline));
            }
        }

        public void UpdateChain()
        {
            plugins.Clear();

            foreach (PluginInterfaceBase pluginInterface in pluginStack.Children)
            {
                plugins.Add(pluginInterface.Plugin);
            }

            StompboxClient.Instance.UpdateChain(this.Name, this.plugins);
        }

        public void SetChain(List<IAudioPlugin> plugins)
        {
            this.plugins = plugins;

            pluginStack.Children.Clear();

            foreach (IAudioPlugin plugin in plugins)
            {
                AddPluginToChain(plugin);
            }
        }

        void AddPluginToChain(IAudioPlugin newPlugin)
        {
            PluginInterfaceBase pluginInterface;

            if (!miniMode)
            {
                pluginInterface = new PluginInterface(newPlugin, this)
                {
                    VerticalAlignment = EVerticalAlignment.Stretch,
                    PluginPicker = PluginPicker
                };
            }
            else
            {
                pluginInterface = new MiniPluginInterface(newPlugin) { ChainDisplay = this };
            }

            // A chain's plugins can be moved and swapped
            pluginInterface.HighlightOnHover = true;

            pluginInterface.ClickAction = delegate
            {
                PluginClicked(pluginInterface);
            };

            pluginStack.Children.Add(pluginInterface);
        }

        void PluginClicked(PluginInterfaceBase pluginInterface)
        {
            if (PluginClickAction != null)
            {
                PluginClickAction(this, pluginInterface);
            }
        }

        public void RemovePlugin(IAudioPlugin plugin)
        {
            Layout.Current.ShowConfirmationPopup("Are you sure you want to\ndelete this plugin?",
                delegate
                {
                    PluginInterfaceBase toDelete = null;

                    foreach (PluginInterfaceBase pluginInterface in pluginStack.Children)
                    {
                        if (pluginInterface.Plugin == plugin)
                        {
                            toDelete = pluginInterface;
                            break;
                        }
                    }

                    if (toDelete != null)
                    {
                        pluginStack.Children.Remove(toDelete);

                        if (PluginClickAction != null)
                            PluginClickAction(this, null);

                        UpdateChain();

                        // The chain's width changed: the chains beside it move too
                        Layout.Current.UpdateLayout();

                        StompboxClient.Instance.PluginFactory.ReleasePlugin(toDelete.Plugin);
                    }
                });
        }

        void AddPlugin()
        {
            PluginPicker.Show(Name, delegate (string pluginName)
            {
                IAudioPlugin newPlugin = StompboxClient.Instance.PluginFactory.CreateNewPlugin(pluginName);

                newPlugin.Enabled = true;

                AddPluginToChain(newPlugin);

                UpdateChain();

                // The chain's width changed: the chains beside it move too
                Layout.Current.UpdateLayout();
            });
        }
    }

    public class PluginInterfaceBase : UIElementWrapper
    {
        /// <summary>
        /// The width a plugin's drop-downs ask for, whatever their current value; stretched, they grow when the plugin is
        /// wider (a stretched element takes the room it's given).
        /// </summary>
        public const float DropDownWidth = 120;

        // The dials (UILayout's Knob, with Stompbox's images from StompboxTheme): how far the pointer turns, the drag for
        // the whole range (units), and how strongly the ring shows on hover and while dragging (of 255)
        const float DialSweepDegrees = 286;
        const float DialDragRange = 71;
        const byte DialRingAlpha = 218;

        public IAudioPlugin Plugin { get; private set; }
        public Action ClickAction { get; set; }

        /// <summary>The chain it's shown in (none for a slot's plugin or the picker's); kept as it's moved between chains.</summary>
        public virtual PluginChainDisplay ChainDisplay { get; set; }
        public bool ShowOutputParameters { get; set; } = true;

        /// <summary>Shows a ring on the box's edge while the mouse is over the plugin (a list to pick from).</summary>
        public bool HighlightOnHover { get; set; }

        protected UIColor backgroundColor;
        protected UIColor foregroundColor;

        /// <summary>Black on light plugins, white on dark ones (the dials' pointers and rings).</summary>
        protected UIColor ContrastColor
        {
            get { return ((foregroundColor.R + foregroundColor.G + foregroundColor.B) / 3) > 128 ? UIColor.Black : UIColor.White; }
        }

        // The ring on the box's edge, over its background and holding its controls: transparent unless highlighted
        NinePatchWrapper highlight;

        public PluginInterfaceBase()
        {

        }

        public PluginInterfaceBase(IAudioPlugin plugin)
        {
            SetPlugin(plugin);
        }

        public override string ToString()
        {
            return Plugin.ToString();
        }

        /// <summary>
        /// Makes the plugin's box, its child: the background in the plugin's color, and over it the highlight ring,
        /// which holds the controls (as a Frame's border does). Returns the ring, whose padding (the box's corners) the
        /// caller can change.
        /// </summary>
        protected NinePatchWrapper SetBox(Dock controlDock)
        {
            Dock box = new Dock { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch };

            box.Children.Add(new NinePatchWrapper(Layout.Current.GetImage("PluginBackground"))
            {
                Color = backgroundColor,
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = EVerticalAlignment.Stretch
            });

            highlight = new NinePatchWrapper(Layout.Current.GetImage("PluginHighlight"))
            {
                Child = controlDock,
                DrawCenter = false,
                Color = UIColor.Transparent,
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = EVerticalAlignment.Stretch
            };

            box.Children.Add(highlight);

            Child = box;

            return highlight;
        }

        public override void HandleMouseOverChanged(bool isOver, in System.Numerics.Vector2 lastPosition,
            in System.Numerics.Vector2 position)
        {
            base.HandleMouseOverChanged(isOver, lastPosition, position);

            if (HighlightOnHover && (highlight != null))
            {
                highlight.Color = isOver ? Layout.Current.Theme.Accent : UIColor.Transparent;

                Layout.Current.AddDirtyRect(highlight.LayoutBounds);
            }
        }

        public virtual void SetPlugin(IAudioPlugin plugin)
        {
            this.Plugin = plugin;

            backgroundColor = UIColor.FromHex(plugin.BackgroundColor);

            if (backgroundColor == UIColor.Transparent)
                backgroundColor = new UIColor(200, 200, 200);

            foregroundColor = UIColor.FromHex(plugin.ForegroundColor);

            if (foregroundColor == UIColor.Transparent)
                foregroundColor = new UIColor(30, 30, 30);
        }

        // The plugin's style, as the dials: the thumb in the foreground color, the groove a gray (light on dark plugins,
        // dark on light ones) a little toward the box's color, the fill the foreground at half alpha over the groove,
        // and a ring that shows black or white while hovered or dragged
        protected void SetSliderColors(Slider slider)
        {
            bool darkPlugin = (ContrastColor == UIColor.Black);

            UIColor grooveGray = darkPlugin ? new UIColor(170, 170, 170) : new UIColor(60, 60, 60);
            UIColor trackColor = UIColor.Lerp(grooveGray, backgroundColor, 0.25f);

            slider.ThumbColor = foregroundColor;
            slider.TrackColor = trackColor;
            slider.FillColor = UIColor.Lerp(trackColor, foregroundColor, 0.5f);
            slider.RingColor = foregroundColor;
            slider.ActiveRingColor = ContrastColor;
        }

        protected virtual void AddControls(Dock dock)
        {
        }

        /// <summary>
        /// How many dials and lamps go on a line (0: all on one): with more than two and no drop-downs (haveTextParams),
        /// two lines, the first with the extra one. Sliders don't count (they go on one line).
        /// </summary>
        protected int ControlsPerLine(bool showAdvanced, out bool haveTextParams)
        {
            haveTextParams = false;

            int paramCount = 0;

            foreach (PluginParameter parameter in Plugin.Parameters)
            {
                if (!parameter.IsAdvanced || showAdvanced)
                {
                    if ((parameter.ParameterType == EParameterType.Enum) || (parameter.ParameterType == EParameterType.File) || (parameter.ParameterType == EParameterType.Int))
                    {
                        haveTextParams = true;
                    }
                    else if (parameter.ParameterType != EParameterType.VSlider)
                    {
                        paramCount++;
                    }
                }
            }

            if (haveTextParams || (paramCount <= 2))
                return 0;

            return (int)Math.Ceiling((float)paramCount / 2.0f);
        }

        protected UIElement CreateControl(PluginParameter parameter)
        {
            VerticalStack controlVStack = new VerticalStack()
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = EVerticalAlignment.Stretch,
            };

            controlVStack.Children.Add(new TextBlock(parameter.Name)
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                TextColor = foregroundColor,
                TextFont = Layout.Current.Theme.SmallFont,
            });

            ControlArea controlDock = new ControlArea() { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Center };
            controlVStack.Children.Add(controlDock);

            if (parameter.ParameterType == EParameterType.Bool)
            {
                ToggleSwitch paramButton = CreatePowerSwitch();

                paramButton.ValueChanged = delegate
                {
                    parameter.Value = paramButton.IsPressed ? 1 : 0;
                };

                paramButton.SetPressed(parameter.Value > 0);

                parameter.SetValue = delegate (float val)
                {
                    paramButton.Value = (val > 0) ? 1 : 0;
                };

                controlVStack.Children.Add(new UIElementWrapper()
                {
                    Child = paramButton,
                    HorizontalAlignment = EHorizontalAlignment.Stretch,
                    VerticalAlignment = EVerticalAlignment.Stretch,
                });
            }
            else if ((parameter.ParameterType == EParameterType.VSlider) || (parameter.ParameterType == EParameterType.Knob))
            {
                // Up and to the left of the control while it changes (placed by the control area), opaque
                ValuePopup valuePopup = new ValuePopup() { Opacity = 1 };

                controlDock.Popup = valuePopup;

                if (parameter.ParameterType == EParameterType.VSlider)
                {
                    Slider slider = new Slider(vertical: true)
                    {
                        DesiredHeight = 67,
                        DefaultValue = parameter.GetNormalizedValue(parameter.DefaultValue),
                        Value = parameter.GetNormalizedValue(parameter.Value)
                    };

                    SetSliderColors(slider);

                    slider.ValueChanged = delegate
                    {
                        parameter.Value = parameter.MinValue + ((parameter.MaxValue - parameter.MinValue) * (float)slider.Value);

                        ShowValue(valuePopup, parameter);

                        // Placed again: it was hidden, or its text is a different width
                        controlDock.UpdateContentLayout();
                    };

                    parameter.SetValue = delegate (float value)
                    {
                        if (!slider.IsEditing)
                            slider.Value = parameter.GetNormalizedValue(value);
                    };

                    controlDock.Children.Add(slider);
                    controlDock.Control = slider;
                }
                else
                {
                    // Black on light dials, white on dark ones (pointer, and the ring, shown only on hover and while
                    // dragging); the shadow image untinted
                    UIColor ringColor = ContrastColor;

                    ringColor.A = DialRingAlpha;

                    Knob dial = new Knob()
                    {
                        SweepDegrees = DialSweepDegrees,
                        DragRange = DialDragRange,
                        ShadowColor = UIColor.White,
                        BodyColor = foregroundColor,
                        PointerColor = ContrastColor,
                        RingColor = UIColor.Transparent,
                        ActiveRingColor = ringColor,
                        DefaultValue = parameter.GetNormalizedValue(parameter.DefaultValue),
                        Value = parameter.NormalizedValue
                    };

                    controlDock.Children.Add(dial);
                    controlDock.Control = dial;

                    dial.ValueChanged = delegate
                    {
                        parameter.NormalizedValue = (float)dial.Value;

                        ShowValue(valuePopup, parameter);

                        // Placed again: it was hidden, or its text is a different width
                        controlDock.UpdateContentLayout();
                    };

                    // Not while the user drags it (the value they're setting comes back here too)
                    parameter.SetValue = delegate (float value)
                    {
                        if (!dial.IsEditing)
                            dial.Value = parameter.GetNormalizedValue(value);
                    };

                    if (parameter.CanSyncToHostBPM)
                    {
                        parameter.UpdateBPMSync = delegate
                        {
                            if ((parameter.HostBPMSyncNumerator != 0) && (parameter.HostBPMSyncDenominator != 0))
                            {
                                StompboxClient.Instance.SendCommand("SetParam " + Plugin.ID + " " + parameter.Name + " " + parameter.HostBPMSyncNumerator + "/" + parameter.HostBPMSyncDenominator);

                                // Moves the dial too (SetValue)
                                parameter.Value = ((60.0f / StompboxClient.Instance.BPM) * ((float)parameter.HostBPMSyncNumerator / (float)parameter.HostBPMSyncDenominator)) * 1000;
                            }
                            else
                            {
                                StompboxClient.Instance.SendCommand("SetParam " + Plugin.ID + " " + parameter.Name + " " + parameter.DefaultValue);

                                dial.Value = parameter.GetNormalizedValue(parameter.DefaultValue);
                            }
                        };
                    }
                }

                // Over the control
                controlDock.Children.Add(valuePopup);
            }
            else if (parameter.ParameterType == EParameterType.Power)
            {
                PowerLevel levelDisplay = new()
                {
                    HorizontalAlignment = EHorizontalAlignment.Center,
                    VerticalAlignment = EVerticalAlignment.Center
                };

                parameter.SetValue = delegate (float value)
                {
                    levelDisplay.SetLevel(parameter.GetNormalizedValue(value));
                };

                // In the room under the label (as tall as the dials beside it), centered, as a switch's lamp
                controlVStack.Children.Add(new UIElementWrapper()
                {
                    Child = levelDisplay,
                    HorizontalAlignment = EHorizontalAlignment.Stretch,
                    VerticalAlignment = EVerticalAlignment.Stretch,
                });
            }

            return controlVStack;
        }

        // How strongly the power lamps' ring shows on hover (of 255), as the dials'
        const byte LampRingAlpha = 218;

        /// <summary>
        /// An on/off lamp (UILayout's ToggleSwitch, with Stompbox's lamp images from StompboxTheme), in the power lamp
        /// green, with a white ring on its edge while the mouse is over it: white on every plugin, as the lamp's dark rim is
        /// what it stands against.
        /// </summary>
        protected static ToggleSwitch CreatePowerSwitch()
        {
            UIColor ringColor = UIColor.White;

            ringColor.A = LampRingAlpha;

            return new ToggleSwitch()
            {
                OnColor = PowerLamp.Color,
                HoverRingColor = ringColor
            };
        }

        // The value popups showing, held and faded by UpdateValuePopups (plugin interfaces are made again as the UI
        // reloads, so only the shown ones are kept)
        static List<ValuePopup> shownPopups = new List<ValuePopup>();

        // A parameter's value in its popup, after a change from its control
        static void ShowValue(ValuePopup popup, PluginParameter parameter)
        {
            popup.Text.Clear();
            popup.Text.AppendFormat(parameter.ValueFormat, parameter.Value);

            popup.Show();

            if (!shownPopups.Contains(popup))
                shownPopups.Add(popup);
        }

        /// <summary>Holds, fades and hides the value popups showing. Call each frame.</summary>
        public static void UpdateValuePopups()
        {
            for (int i = shownPopups.Count - 1; i >= 0; i--)
            {
                ValuePopup popup = shownPopups[i];

                popup.Update();

                if (!popup.Visible)
                    shownPopups.RemoveAt(i);
            }
        }

        // The room under a parameter's name: a Dock that places the value popup (if any) up and to the left of the control
        // after laying out (the popup, placed absolutely, doesn't count in its size)
        class ControlArea : Dock
        {
            public UIElement Control { get; set; }
            public ValuePopup Popup { get; set; }

            public override void UpdateContentLayout()
            {
                base.UpdateContentLayout();

                if ((Popup != null) && (Control != null) && Popup.Visible)
                    Popup.PlaceBy(Control.LayoutBounds, this);
            }
        }

        protected UIElement CreateEnumControl(PluginParameter parameter)
        {
            // The choices are the enum's names, the value the chosen one's index
            return CreateChoiceControl(parameter, parameter.EnumValues ?? Array.Empty<string>(), 0, EVerticalAlignment.Top);
        }

        protected UIElement CreateFileControl(PluginParameter parameter)
        {
            // Only where the engine's folders are on this computer
            bool showFileMenu = !StompboxClient.Instance.InClientMode;

            FileInterface fileInterface = new FileInterface(parameter, showFileMenu)
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = EVerticalAlignment.Top
            };

            fileInterface.SelectionChangedAction = delegate (int index)
            {
                parameter.Value = index;
            };

            fileInterface.SetSelectedIndex((int)parameter.Value);

            parameter.SetValue = delegate (float val)
            {
            };

            return fileInterface;
        }

        protected UIElement CreateIntControl(PluginParameter parameter)
        {
            int min = (int)parameter.MinValue;
            int max = (int)parameter.MaxValue;

            // The choices are the numbers from min to max
            string[] names = Enumerable.Range(min, (max - min) + 1).Select(i => i.ToString()).ToArray();

            return CreateChoiceControl(parameter, names, min, EVerticalAlignment.Center);
        }

        // A drop-down of named choices, choice i setting the parameter to first + i, and following the parameter's value
        // when it changes elsewhere (choosing an item and following don't loop: SelectIndex reports nothing). A
        // DropDown<int> of the indexes, not UILayout's ChoiceDropDown: the parameter is a choice, not a 0-1 value.
        DropDown<int> CreateChoiceControl(PluginParameter parameter, IReadOnlyList<string> names, int first,
            EVerticalAlignment verticalAlignment)
        {
            DropDown<int> dropDown = new DropDown<int>
            {
                DesiredWidth = DropDownWidth,
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = verticalAlignment
            };

            dropDown.SetItems(names.Select((name, index) => (name, index)), (int)parameter.Value - first);

            dropDown.SelectAction = delegate
            {
                parameter.Value = first + dropDown.SelectedIndex;
            };

            parameter.SetValue = delegate (float value)
            {
                dropDown.SelectIndex((int)value - first);
            };

            return dropDown;
        }
    }

    public class MiniPluginInterface : PluginInterfaceBase
    {
        // Between the lines of marks: negative, as the marks fill little of the font's line
        const float MarkLineSpacing = -8;

        public float MinWidth { get; set; } = 0;

        /// <summary>The least height (the plugin picker's tiles all as tall as the tallest).</summary>
        public float MinHeight { get; set; } = 0;

        public MiniPluginInterface(IAudioPlugin plugin)
            : base(plugin)
        {
            HorizontalAlignment = EHorizontalAlignment.Center;
            VerticalAlignment = EVerticalAlignment.Stretch;

            SetPlugin(plugin);
        }

        public override void SetPlugin(IAudioPlugin plugin)
        {
            base.SetPlugin(plugin);

            Dock controlDock = new Dock();

            SetBox(controlDock);

            AddControls(controlDock);
        }

        protected override void GetContentSize(out float width, out float height)
        {
            base.GetContentSize(out width, out height);

            if (width < MinWidth)
                width = MinWidth;

            if (height < MinHeight)
                height = MinHeight;
        }

        protected override void AddControls(Dock dock)
        {
            VerticalStack vStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch };
            dock.Children.Add(vStack);

            vStack.Children.Add(new TextBlock(Plugin.Name)
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                TextColor = foregroundColor,
                TextFont = Layout.Current.Theme.SmallFont
            });

            // In lines as the full plugin's dials and lamps, drawn closer than the font's line height (the marks are
            // short)
            VerticalStack lineStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Center, ChildSpacing = MarkLineSpacing };
            vStack.Children.Add(lineStack);

            int controlsPerLine = ControlsPerLine(false, out _);
            int controlsOnLine = 0;

            HorizontalStack controlStack = null;

            foreach (PluginParameter parameter in Plugin.Parameters)
            {
                if (!ShowOutputParameters && parameter.IsOutput)
                    continue;

                if (!parameter.IsAdvanced && !(parameter.ParameterType == EParameterType.Enum) && !(parameter.ParameterType == EParameterType.File) && !(parameter.ParameterType == EParameterType.Int))
                {
                    if (controlStack == null)
                    {
                        controlStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center };
                        lineStack.Children.Add(controlStack);
                    }

                    if (parameter.ParameterType == EParameterType.VSlider)
                    {
                        controlStack.Children.Add(new UIElementWrapper
                        {
                            DesiredWidth = 7,
                            Child =
                            new TextBlock("|")
                            {
                                TextColor = foregroundColor,
                                HorizontalAlignment = EHorizontalAlignment.Center
                            }
                        });
                    }
                    else
                    {
                        controlStack.Children.Add(new UIElementWrapper
                        {
                            DesiredWidth = 13,
                            Child =
                            new TextBlock("o")
                            {
                                TextColor = foregroundColor,
                                HorizontalAlignment = EHorizontalAlignment.Center
                            }
                        });
                    }

                    controlsOnLine++;

                    if (controlsOnLine == controlsPerLine)
                    {
                        controlsOnLine = 0;
                        controlStack = null;
                    }
                }
            }
        }

        public override bool HandleTouch(in Touch touch)
        {
            if (touch.TouchState == ETouchState.Released)
            {
                if (ClickAction != null)
                    ClickAction();

                return true;
            }

            return base.HandleTouch(touch);
        }
    }

    public class PluginInterface : PluginInterfaceBase
    {
        public static float DefaultHeight = 202;

        // Taken off the top padding (see SetPlugin)
        const float NameTopTrim = 5;

        public UIColor DefaultBackgroundColor { get; private set; }
        public float MinWidth { get; set; } = 142;
        public MiniPluginInterface MiniPlugin { get; set; }

        /// <summary>The chain it's in: for a mini plugin's full interface (mobile), the mini plugin's, which follows it.</summary>
        public override PluginChainDisplay ChainDisplay
        {
            get { return MiniPlugin?.ChainDisplay ?? base.ChainDisplay; }
            set { base.ChainDisplay = value; }
        }

        /// <summary>The interface's plugin picker, for "Swap Plugin" (which does nothing without one).</summary>
        public PluginPicker PluginPicker { get; set; }

        string slotName;
        protected VerticalStack controlStack;
        Menu menu = new Menu();
        List<MenuItem> menuItems = new List<MenuItem>();
        protected bool showOptionsMenu = true;
        protected bool showAdvancedControls = false;

        public PluginInterface()
        {
        }

        public PluginInterface(IAudioPlugin plugin)
            : this(plugin, new UIColor(200, 200, 200), null)
        {
        }

        public PluginInterface(IAudioPlugin plugin, string slotName)
            : this(plugin)
        {
            this.slotName = slotName;
        }

        public PluginInterface(IAudioPlugin plugin, PluginChainDisplay chainDisplay)
            : this(plugin, new UIColor(200, 200, 200), chainDisplay)
        {
        }

        public PluginInterface(IAudioPlugin plugin, UIColor defaultBackgroundColor, PluginChainDisplay chainDisplay)
        {
            this.ChainDisplay = chainDisplay;

            SetPlugin(plugin, defaultBackgroundColor);
        }

        // Replaces this plugin with a new one of another kind (picked in "Swap Plugin"), in its slot or chain
        void SwapPlugin(string pluginName)
        {
            bool enabled = this.Plugin.Enabled;

            if (this.Plugin != null)
                StompboxClient.Instance.PluginFactory.ReleasePlugin(this.Plugin);

            IAudioPlugin newPlugin = StompboxClient.Instance.PluginFactory.CreateNewPlugin(pluginName);

            newPlugin.Enabled = enabled;

            SetPlugin(newPlugin);

            if (slotName != null)
            {
                if (MiniPlugin != null)
                {
                    MiniPlugin.SetPlugin(newPlugin);
                }

                string cmd = "SetPluginSlot " + slotName + " " + Plugin.ID;

                StompboxClient.Instance.SendCommand(cmd);
            }
            else if (ChainDisplay != null)
            {
                ChainDisplay.UpdateChain();
            }

            UpdateContentLayout();
        }

        public override void SetPlugin(IAudioPlugin plugin)
        {
            SetPlugin(plugin, new UIColor(200, 200, 200));
        }

        void SetPlugin(IAudioPlugin plugin, UIColor defaultBackgroundColor)
        {
            base.SetPlugin(plugin);

            this.DefaultBackgroundColor = defaultBackgroundColor;

            DesiredHeight = DefaultHeight;

            Dock controlDock = new Dock();

            NinePatchWrapper box = SetBox(controlDock);

            // The name's capitals as far from the top as the power lamp is from the bottom: the font has room above
            // its capitals, so the top is the box's corner less that
            LayoutPadding corners = box.Padding;

            box.Padding = new LayoutPadding(corners.Left, corners.Top - NameTopTrim, corners.Right, corners.Bottom);

            menuItems.Clear();

            AddControls(controlDock);
        }

        protected void AddMenuItem(MenuItem item)
        {
            menuItems.Add(item);
        }

        protected override void AddControls(Dock dock)
        {
            if (showOptionsMenu && (ChainDisplay != null))
            {
                AddMenuItem(new ContextMenuItem
                {
                    Text = "Remove Plugin",
                    AfterCloseAction = delegate
                    {
                        ChainDisplay.RemovePlugin(this.Plugin);
                    }
                });
            }

            AddMenuItem(new ContextMenuItem
            {
                Text = "Plugin Info",
                AfterCloseAction = delegate
                {
                    Layout.Current.ShowContinuePopup(CreatePluginInfo(Plugin));
                }
            });

            controlStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch, ChildSpacing = 2 };
            dock.Children.Add(controlStack);

            UpdateControlDisplay();

            ToggleSwitch powerButton = CreatePowerSwitch();

            powerButton.VerticalAlignment = EVerticalAlignment.Bottom;

            powerButton.ValueChanged = delegate
            {
                PowerButtonPressed(powerButton.IsPressed);
            };

            powerButton.SetPressed(Plugin.Enabled);
            Plugin.SetEnabled = delegate (bool enabled)
            {
                powerButton.Value = enabled ? 1 : 0;
            };

            dock.Children.Add(powerButton);

            if (showOptionsMenu)
            {
                PluginMenuButton menuButton = new PluginMenuButton(foregroundColor)
                {
                    HorizontalAlignment = EHorizontalAlignment.Right,
                    VerticalAlignment = EVerticalAlignment.Bottom
                };

                List<MenuItem> syncItems = new List<MenuItem>();
                List<MenuItem> midiItems = new List<MenuItem>();

                midiItems.Add(new ContextMenuItem
                {
                    Text = "Clear Map",
                    AfterCloseAction = delegate
                    {
                        StompboxClient.Instance.SendCommand("ClearControllerMap");
                    }
                });

                midiItems.Add(new ContextMenuItem
                {
                    Text = "Enabled",
                    AfterCloseAction = delegate
                    {
                        Layout.Current.ShowPopup(new MidiCCMapPopup(Plugin.ID, "Enabled"), menuButton.ContentBounds.Center, dimBehind: true);
                    }
                });

                bool haveAdvancedControls = false;

                foreach (PluginParameter parameter in Plugin.Parameters)
                {
                    if (parameter.IsAdvanced)
                        haveAdvancedControls = true;

                    if (parameter.CanSyncToHostBPM)
                    {
                        List<MenuItem> paramSyncItems = new List<MenuItem>();

                        foreach (BPMSync timing in BPMSync.Timings)
                        {
                            paramSyncItems.Add(new ContextMenuItem
                            {
                                Text = timing.Name,
                                AfterCloseAction = delegate
                                {
                                    parameter.HostBPMSyncNumerator = timing.Numerator;
                                    parameter.HostBPMSyncDenominator = timing.Denomenator;

                                    if (parameter.UpdateBPMSync != null)
                                        parameter.UpdateBPMSync();
                                }
                            });
                        }

                        Menu syncMenu = new Menu(paramSyncItems);

                        syncItems.Add(new ContextMenuItem
                        {
                            Text = parameter.Name,
                            AfterCloseAction = delegate
                            {
                                Layout.Current.ShowPopup(syncMenu, menuButton.ContentBounds.Center);
                            }
                        });
                    }

                    midiItems.Add(new ContextMenuItem
                    {
                        Text = parameter.Name,
                        AfterCloseAction = delegate
                        {
                            Layout.Current.ShowPopup(new MidiCCMapPopup(Plugin.ID, parameter.Name), menuButton.ContentBounds.Center, dimBehind: true);
                        }
                    });
                }

                if (haveAdvancedControls)
                {
                    menuItems.Add(new ContextMenuItem
                    {
                        Text = "Toggle Advanced Controls",
                        AfterCloseAction = delegate
                        {
                            showAdvancedControls = !showAdvancedControls;
                            UpdateControlDisplay();

                            // The plugin's width changed: the plugins beside it move too
                            Layout.Current.UpdateLayout();
                        }
                    });
                }

                // The picker is read when chosen: the menu is built in the constructor, before an initializer sets it
                menuItems.Add(new ContextMenuItem()
                {
                    Text = "Swap Plugin",
                    AfterCloseAction = delegate
                    {
                        PluginPicker?.ShowSwap(Plugin, ChainDisplay?.Name, SwapPlugin);
                    }
                });

                if (midiItems.Count > 0)
                {
                    Menu midiParamMenu = new Menu(midiItems);

                    menuItems.Add(new ContextMenuItem
                    {
                        Text = "MIDI CC Map",
                        AfterCloseAction = delegate
                        {
                            Layout.Current.ShowPopup(midiParamMenu, menuButton.ContentBounds.Center);
                        }
                    });
                }

                if (syncItems.Count > 0)
                {
                    Menu syncParamMenu = new Menu(syncItems);

                    menuItems.Add(new ContextMenuItem
                    {
                        Text = "Sync To BPM",
                        AfterCloseAction = delegate
                        {
                            Layout.Current.ShowPopup(syncParamMenu, menuButton.ContentBounds.Center);
                        }
                    });
                }

                if (menuItems.Count > 0)
                {
                    menu.SetMenuItems(menuItems);

                    menuButton.ClickAction = delegate
                    {
                        Layout.Current.ShowPopup(menu, menuButton.ContentBounds.Center);
                    };

                    dock.Children.Add(menuButton);
                }
            }
        }

        // The plugin info popup's spacing (the text in the small font as ChartPlayer's help, the titles in the regular one)
        const float InfoNameSpacing = 18;
        internal const float InfoSectionSpacing = 14;
        const float InfoRowSpacing = 1;

        /// <summary>
        /// The plugin info popup's contents, styled as ChartPlayer's help: the plugin's name and description, then a
        /// "Parameters" heading in the accent color, with each parameter's name (in a column as wide as the widest) and
        /// its description muted.
        /// </summary>
        static UIElement CreatePluginInfo(IAudioPlugin plugin)
        {
            UITheme theme = Layout.Current.Theme;

            VerticalStack contents = new VerticalStack()
            {
                ChildSpacing = InfoSectionSpacing,
                Margin = new LayoutPadding(9)
            };

            VerticalStack header = new VerticalStack();
            contents.Children.Add(header);

            header.Children.Add(InfoText(plugin.Name, theme.Text, theme.Font));
            header.Children.Add(InfoText(plugin.Description, theme.MutedText));

            VerticalStack parameters = new VerticalStack()
            {
                ChildSpacing = InfoRowSpacing
            };
            contents.Children.Add(parameters);

            parameters.Children.Add(InfoText("Parameters", theme.Accent, theme.Font));

            List<TextBlock> names = new List<TextBlock>();

            foreach (PluginParameter parameter in plugin.Parameters)
            {
                HorizontalStack row = new HorizontalStack()
                {
                    ChildSpacing = InfoNameSpacing
                };

                TextBlock name = InfoText(parameter.Name, theme.Text);

                // By the first line of a description with several
                name.VerticalAlignment = EVerticalAlignment.Top;

                names.Add(name);
                row.Children.Add(name);

                row.Children.Add(InfoText(parameter.Description, theme.MutedText));

                parameters.Children.Add(row);
            }

            // The descriptions line up after the widest name
            float nameWidth = 0;

            foreach (TextBlock name in names)
            {
                name.GetSize(out float width, out _);

                nameWidth = Math.Max(nameWidth, width);
            }

            foreach (TextBlock name in names)
                name.DesiredWidth = nameWidth;

            return contents;
        }

        // Info popup text (the plugin info's and the logo's About): in the small font unless given another (the titles take
        // the regular one)
        internal static TextBlock InfoText(string text, UIColor color, UIFont font = null)
        {
            return new TextBlock(text)
            {
                TextColor = color,
                TextFont = font ?? Layout.Current.Theme.SmallFont
            };
        }

        protected virtual void PowerButtonPressed(bool pressed)
        {
            Plugin.Enabled = pressed;
        }

        public void UpdateControlDisplay()
        {
            controlStack.Children.Clear();

            controlStack.Children.Add(new TextBlock(Plugin.Name) { HorizontalAlignment = EHorizontalAlignment.Center, TextColor = foregroundColor });

            HorizontalStack currentControlStack = null;

            int controlsPerLine = ControlsPerLine(showAdvancedControls, out bool haveTextParams);

            HorizontalStack textStack = null;

            if (haveTextParams)
            {
                textStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Center, ChildSpacing = 2 };
            }

            int controlsOnLine = 0;

            foreach (PluginParameter parameter in Plugin.Parameters)
            {
                if (!ShowOutputParameters && parameter.IsOutput)
                    continue;

                if (!parameter.IsAdvanced || showAdvancedControls)
                {
                    if ((parameter.ParameterType == EParameterType.Enum) || (parameter.ParameterType == EParameterType.File) || (parameter.ParameterType == EParameterType.Int))
                    {
                        if (parameter.ParameterType == EParameterType.Enum)
                        {
                            textStack.Children.Add(CreateEnumControl(parameter));
                        }
                        else if (parameter.ParameterType == EParameterType.File)
                        {
                            textStack.Children.Add(CreateFileControl(parameter));
                        }
                        else if (parameter.ParameterType == EParameterType.Int)
                        {
                            if (parameter.MinValue != parameter.MaxValue)
                            {
                                textStack.Children.Add(CreateIntControl(parameter));
                            }
                        }
                    }
                    else
                    {
                        if (currentControlStack == null)
                        {
                            // Controls are as wide as their dial or label: the spacing keeps the labels apart
                            currentControlStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center, ChildSpacing = 6 };
                            controlStack.Children.Add(currentControlStack);
                        }

                        currentControlStack.Children.Add(CreateControl(parameter));

                        controlsOnLine++;

                        if (controlsOnLine == controlsPerLine)
                        {
                            controlsOnLine = 0;
                            currentControlStack = null;
                        }
                    }
                }
            }

            if (haveTextParams)
            {
                controlStack.Children.Add(textStack);
            }

            UpdateContentLayout();
        }

        public virtual void Close()
        {
        }

        protected override void GetContentSize(out float width, out float height)
        {
            base.GetContentSize(out width, out height);

            if (width < MinWidth)
                width = MinWidth;
        }

        protected override void DrawContents()
        {
            base.DrawContents();

            if (Plugin.Enabled)
            {
                foreach (PluginParameter param in Plugin.Parameters)
                {
                    if (param.IsOutput)
                    {
                        if (param.SetValue != null)
                            param.SetValue(param.Value);
                    }
                }
            }
        }
    }

    /// <summary>A popup with a button for each MIDI CC number, mapping the one chosen to a plugin's parameter.</summary>
    public class MidiCCMapPopup : PopupWrapper
    {
        public MidiCCMapPopup(string pluginID, string parameterName)
            : base(new VerticalStack() { ChildSpacing = 2 })
        {
            VerticalStack vStack = Child as VerticalStack;

            HorizontalStack hStack = null;

            for (int i = 0; i < 127; i++)
            {
                if ((i % 8) == 0)
                {
                    if (hStack != null)
                        vStack.Children.Add(hStack);

                    hStack = new HorizontalStack() { ChildSpacing = 2 };
                }

                int controller = i + 1;

                hStack.Children.Add(new TextButton(controller.ToString())
                {
                    DesiredWidth = 44,
                    TextFont = Layout.Current.Theme.SmallFont,
                    ClickAction = delegate
                    {
                        StompboxClient.Instance.SendCommand("MapController " + controller + " " + pluginID + " " + parameterName);

                        if (CloseAction != null)
                        {
                            CloseAction();
                        }
                    }
                });
            }

            if (hStack != null)
                vStack.Children.Add(hStack);
        }
    }

    public class GainPluginInterface : PluginInterface
    {
        AudioLevelDisplay levelDisplay;

        public GainPluginInterface(IAudioPlugin plugin)
            : base(plugin)
        {
            HorizontalAlignment = EHorizontalAlignment.Left;

            MinWidth = 0;
        }

        protected override void AddControls(Dock dock)
        {
            ShowOutputParameters = false;

            showOptionsMenu = false;

            // The name and knob (the control stack), with the power lamp at the bottom
            base.AddControls(dock);

            // The level under the knob (to keep the plugin narrow), in the height left above the lamp
            float lampHeight = 0;

            foreach (UIElement child in dock.Children)
            {
                if (child is ToggleSwitch lamp)
                    lamp.GetSize(out _, out lampHeight);
            }

            levelDisplay = new AudioLevelDisplay
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                Margin = new LayoutPadding(0, 0, 0, lampHeight + controlStack.ChildSpacing)
            };

            controlStack.Children.Add(levelDisplay);
        }

        protected override void DrawContents()
        {
            levelDisplay.SetValue(Plugin.GetParameter("Level").Value);

            base.DrawContents();
        }
    }

    /// <summary>
    /// A file parameter: a drop-down of its files, and, where the files are on this computer, a button with a menu:
    /// import a file (copied into the parameter's folder, then selected), open the folder, delete the selected file.
    /// After an import or delete the engine scans the folder again.
    /// </summary>
    public class FileInterface : HorizontalStack
    {
        // Where the last import came from, to start the next one there
        static string lastImportFolder;

        public Action<int> SelectionChangedAction { get; set; }

        PluginParameter parameter;
        DropDown<int> dropDown;
        ImageButton menuButton;

        public FileInterface(PluginParameter parameter, bool showFileMenu)
        {
            this.parameter = parameter;

            ChildSpacing = 2;

            dropDown = new DropDown<int>
            {
                DesiredWidth = PluginInterfaceBase.DropDownWidth,
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                MaxVisibleItems = 16,
                NoSelectionText = "---"
            };

            dropDown.SetItems((parameter.EnumValues ?? []).Select((name, index) => (name, index)), -1);

            dropDown.SelectAction = delegate
            {
                if (SelectionChangedAction != null)
                    SelectionChangedAction(dropDown.Value);
            };

            Children.Add(dropDown);

            if (showFileMenu && !string.IsNullOrEmpty(parameter.FilePath))
            {
                menuButton = new ImageButton("FileOpen")
                {
                    VerticalAlignment = EVerticalAlignment.Stretch,
                    ClickAction = ShowFileMenu
                };

                Children.Add(menuButton);
            }
        }

        public void SetSelectedIndex(int index)
        {
            dropDown.SelectIndex(index);
        }

        // Built when shown: Delete only with a file selected
        void ShowFileMenu()
        {
            List<MenuItem> items = new List<MenuItem>
            {
                new ContextMenuItem { Text = "Import File...", AfterCloseAction = Import },
                new ContextMenuItem
                {
                    Text = "Open Folder",
                    AfterCloseAction = delegate
                    {
                        try
                        {
                            OpenFolder(Path.Combine(StompboxClient.Instance.PluginPath, parameter.FilePath));
                        }
                        catch { }
                    }
                }
            };

            if (GetSelectedName() != null)
            {
                items.Add(new ContextMenuItem { Text = "Delete current " + parameter.Name + "...", AfterCloseAction = ConfirmDelete });
            }

            Layout.Current.ShowPopup(new Menu(items), menuButton.ContentBounds.Center);
        }

        string GetSelectedName()
        {
            int index = (int)parameter.Value;
            string[] names = parameter.EnumValues ?? [];

            return ((index >= 0) && (index < names.Length)) ? names[index] : null;
        }

        void ConfirmDelete()
        {
            string name = GetSelectedName();

            if (name == null)
                return;

            Layout.Current.ShowConfirmationPopup("Delete \"" + name + "\" from " + parameter.FilePath + "?", delegate
            {
                Delete(name);
            }, defaultToNo: true);
        }

        void Delete(string name)
        {
            string folder = parameter.FilePath;
            string[] extensions = parameter.FileExtensions ?? [];

            // The list has names without extensions: the file of the folder's with that name and one of the extensions
            string path = Directory.EnumerateFiles(Path.Combine(StompboxClient.Instance.PluginPath, folder))
                .Where(file => (Path.GetFileNameWithoutExtension(file) == name) && extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                .Order(StringComparer.Ordinal)
                .FirstOrDefault();

            if (path == null)
            {
                ShowError("\"" + name + "\" is no longer in " + folder + ".");
            }
            else
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception ex)
                {
                    ShowError("Could not delete \"" + name + "\": " + ex.Message);

                    return;
                }
            }

            // Parameters with the file selected go to none
            StompboxClient.Instance.RescanFiles(folder);
        }

        void Import()
        {
            string folder = parameter.FilePath;
            string[] extensions = parameter.FileExtensions ?? [];

#if ANDROID
            // No file dialogs (and never shown: Android is only a remote, which has no file menu)
            string source = null;
#else
            string source = Layout.Current.GetFile(lastImportFolder ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                folder + " (" + string.Join(", ", extensions) + ")", string.Join(",", extensions.Select(extension => extension.TrimStart('.'))));
#endif

            if (string.IsNullOrEmpty(source))
                return;

            lastImportFolder = Path.GetDirectoryName(source);

            string name = Path.GetFileNameWithoutExtension(source);
            string destination = Path.Combine(StompboxClient.Instance.PluginPath, folder, Path.GetFileName(source));

            if (!extensions.Contains(Path.GetExtension(source).ToLowerInvariant()))
            {
                ShowError("\"" + Path.GetFileName(source) + "\" is not a " + string.Join(", ", extensions) + " file.");

                return;
            }

            // The list shows names without extensions: "x.nam" and "x.json" would be the same entry
            if (File.Exists(destination) || (parameter.EnumValues ?? []).Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                ShowError("There is already a file named \"" + name + "\" in " + folder + ".");

                return;
            }

            try
            {
                File.Copy(source, destination);
            }
            catch (Exception ex)
            {
                ShowError("Could not import \"" + Path.GetFileName(source) + "\": " + ex.Message);

                return;
            }

            StompboxClient.Instance.RescanFiles(folder);

            // This parameter's plugin may not be one the client's factory holds
            parameter.UpdateEnumValues();

            int index = Array.IndexOf(parameter.EnumValues ?? [], name);

            if (index >= 0)
                parameter.Value = index;
        }

        static void ShowError(string message)
        {
            Layout.Current.ShowContinuePopup(new TextBlock(message) { Margin = new LayoutPadding(9) });
        }

        static void OpenFolder(string folder)
        {
            if (OperatingSystem.IsWindows())
            {
                System.Diagnostics.Process.Start("explorer.exe", folder);

                return;
            }

            if (IsWsl())
            {
                // Windows Explorer, started in the folder: WSL hands it the folder as a \\wsl.localhost path
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", ".")
                {
                    WorkingDirectory = folder
                });

                return;
            }

            try
            {
                System.Diagnostics.Process.Start("xdg-open", folder);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // No xdg-utils: GLib's opener, there on GNOME and most GTK desktops
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("gio") { ArgumentList = { "open", folder } });
            }
        }

        // WSL has no file manager of its own, but runs Windows programs
        static bool IsWsl()
        {
            return OperatingSystem.IsLinux() && (Environment.GetEnvironmentVariable("WSL_DISTRO_NAME") != null || File.Exists("/proc/sys/fs/binfmt_misc/WSLInterop"));
        }
    }

    /// <summary>The power lamps' color (their images are gray, tinted with it).</summary>
    public static class PowerLamp
    {
        public static UIColor Color = new UIColor(76, 214, 68);
    }

    /// <summary>An output level as a lamp: lit as brightly as the level.</summary>
    public class PowerLevel : Dock
    {
        ImageElement onElement;

        public PowerLevel()
        {
            Children.Add(new ImageElement("PowerOff") { Color = PowerLamp.Color });
            Children.Add(onElement = new ImageElement("PowerOn"));

            SetLevel(0);
        }

        public void SetLevel(float level)
        {
            UIColor color = PowerLamp.Color;

            color.A = (byte)(255 * MathUtil.Saturate(level));

            onElement.Color = color;
        }
    }

    /// <summary>
    /// A plugin's menu button: just its "..." image, no frame, in the plugin's foreground color (dark on light plugins,
    /// light on dark ones). Faint until the mouse is over it.
    /// </summary>
    public class PluginMenuButton : Button
    {
        // How strongly the dots show (of 255) without and with the mouse over them
        const byte IdleAlpha = 200;
        const byte HoverAlpha = 255;

        ImageElement image;
        UIColor color;

        public PluginMenuButton(UIColor color)
        {
            this.color = color;

            image = new ImageElement("MoreButton");

            PressedElement = image;
            UnpressedElement = image;

            UpdateColor();
        }

        public override void HandleMouseOverChanged(bool isOver, in System.Numerics.Vector2 lastPosition, in System.Numerics.Vector2 position)
        {
            UpdateColor();
        }

        // A changed color is redrawn
        void UpdateColor()
        {
            UIColor shown = color;

            shown.A = IsMouseOver ? HoverAlpha : IdleAlpha;

            image.Color = shown;
        }
    }

    /// <summary>
    /// A level meter: segments lit from the bottom up to the level (logarithmic), green, then orange from
    /// <see cref="WarnLevel"/> and red when clipping, held for a moment.
    /// </summary>
    /// <summary>
    /// A level meter: the meter image (segments in a thin black border; its size is the meter's), lit from the bottom up
    /// to the level, over darker unlit segments and the gaps' gray.
    /// </summary>
    public class AudioLevelDisplay : Dock
    {
        // The gaps (20% lightness), the unlit segments a little lighter, and the lit ones a softer green than pure
        static readonly UIColor GapColor = new UIColor(51, 51, 51);
        static readonly UIColor UnlitColor = new UIColor(77, 77, 77);
        static readonly UIColor LevelColor = new UIColor(70, 200, 70);

        public double WarnLevel { get; set; }

        ImageElement activeLevelImage;
        double lastValue = 0;
        float lastHeight = 0;
        double clip = 0;

        /// <summary>
        /// The meter at its image's width, as high as layout makes it (stretched: it asks for no height of its own), the
        /// image scaled to that.
        /// </summary>
        public AudioLevelDisplay()
        {
            WarnLevel = 0.8f;
            HorizontalAlignment = EHorizontalAlignment.Left;
            VerticalAlignment = EVerticalAlignment.Stretch;

            // The gaps (transparent in the image)
            BackgroundColor = GapColor;

            Children.Add(new ImageElement("LevelDisplay")
            {
                VerticalAlignment = EVerticalAlignment.Stretch,
                Color = UnlitColor,
            });

            activeLevelImage = new ImageElement("LevelDisplay")
            {
                VerticalAlignment = EVerticalAlignment.Bottom,
                Color = LevelColor,
            };
            activeLevelImage.Visible = false;
            Children.Add(activeLevelImage);
        }

        protected override void GetContentSize(out float width, out float height)
        {
            base.GetContentSize(out width, out _);

            height = 0;
        }

        public void SetValue(double value)
        {
            if (value < 0.01)
                value = 0;

            if (clip > 0)
            {
                clip -= 0.1;

                if (clip <= 0)
                    activeLevelImage.Color = LevelColor;
            }

            if (value >= 1.0)
            {
                clip = 1;
                activeLevelImage.Color = UIColor.Red;
            }
            else if (value >= WarnLevel)
            {
                clip = 1;
                activeLevelImage.Color = UIColor.Orange;
            }

            // Sized again for a new value, or a new height from layout
            if ((value != lastValue) || (ContentBounds.Height != lastHeight))
            {
                lastValue = value;
                lastHeight = ContentBounds.Height;

                double logLevel = Math.Min(Math.Log10((value * 9.0) + 1.0), 1.0);

                // In the image's pixels (its sheet's density)
                int imageHeight = activeLevelImage.Image.Height;
                int height = Math.Min((int)(imageHeight * logLevel), imageHeight);

                activeLevelImage.SourceRectangle = new Rectangle(0, imageHeight - height, activeLevelImage.Image.Width, height);

                // That part of the meter's height (the image is scaled to it)
                activeLevelImage.DesiredHeight = ContentBounds.Height * height / imageHeight;
                activeLevelImage.Visible = (logLevel > 0);

                UpdateContentLayout();
            }
        }
    }
}
