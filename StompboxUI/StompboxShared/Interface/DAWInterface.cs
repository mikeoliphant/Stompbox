using System;
using System.Collections.Generic;
using System.Linq;
using UILayout;

namespace Stompbox
{
    public class DAWInterface : InterfaceBase
    {
        PluginChainDisplay inputChainDisplay;
        PluginChainDisplay fxLoopDisplay;
        PluginChainDisplay outputChainDisplay;

        HorizontalStack topUIStack;
        VerticalStack programStack;
        HorizontalStack ampStack;
        DropDown<int> presetDropDown;
        TextToggleButton midiToggleButton;
        StringBuilderTextBlock dspLoadText;
        UIElementWrapper tunerWrapper;
        UIElementWrapper audioFilePlayerWrapper;

        public DAWInterface()
        {
            Padding = new LayoutPadding(4);
            BackgroundColor = Layout.Current.Theme.Background;

            VerticalStack vStack = new VerticalStack
            {
                ChildSpacing = 4,
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = EVerticalAlignment.Stretch
            };
            Children.Add(vStack);

            topUIStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Stretch };
            vStack.Children.Add(topUIStack);

            // As high as the row: the logo and the preset controls at their own sizes, the spare height shared evenly
            // above, between and below them (three empty stretched spacers take equal shares)
            programStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch };

            programStack.Children.Add(new Dock());

            programStack.Children.Add(new StompboxLogoButton(shadowed: true)
            {
                HorizontalAlignment = EHorizontalAlignment.Center
            });

            programStack.Children.Add(new Dock());

            VerticalStack controlsStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, ChildSpacing = 4 };
            programStack.Children.Add(controlsStack);

            programStack.Children.Add(new Dock());

            presetDropDown = new DropDown<int>
            {
                NoSelectionText = "-- No Preset --",
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                Margin = new LayoutPadding(4, 0)
            };

            presetDropDown.SelectAction = delegate
            {
                StompboxClient.Instance.CurrentPresetIndex = presetDropDown.SelectedIndex;
            };

            controlsStack.Children.Add(presetDropDown);

            HorizontalStack programHStack2 = new HorizontalStack() { ChildSpacing = 4, HorizontalAlignment = EHorizontalAlignment.Center };
            controlsStack.Children.Add(programHStack2);

            programHStack2.Children.Add(new TextButton("Save")
            {
                ClickAction = delegate
                {
                    if (presetDropDown.SelectedIndex == -1)
                        DoSavePresetAs();
                    else
                        StompboxClient.Instance.SaveCurrentPreset();
                }
            });
            programHStack2.Children.Add(new TextButton("Save As")
            {
                ClickAction = delegate
                {
                    DoSavePresetAs();
                }
            });
            programHStack2.Children.Add(new TextButton("Delete")
            {
                ClickAction = delegate
                {
                    if (presetDropDown.SelectedIndex != -1)
                    {
                        Layout.Current.ShowConfirmationPopup("Are you sure you want to\ndelete this preset?",
                            delegate
                            {
                                StompboxClient.Instance.DeleteCurrentPreset();
                            });
                    }
                }
            });

            HorizontalStack programHStack3 = new HorizontalStack() { ChildSpacing = 4, HorizontalAlignment = EHorizontalAlignment.Center };
            controlsStack.Children.Add(programHStack3);

            programHStack3.Children.Add(new TextButton("Save Settings")
            {
                ClickAction = delegate
                {
                    StompboxClient.Instance.SendCommand("SaveSettings");
                }
            });

            midiToggleButton = new TextToggleButton("Midi On", "Midi Off")
            {
                PressAction = ToggleMidi
            };

            midiToggleButton.SetPressed(true);

            programHStack3.Children.Add(midiToggleButton);

            ampStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center };

            // The tuner and the file player in a column, as wide as the wider of the two, set apart from the chains' column.
            // Both columns' rows are a plugin high, so they line up.
            const float ChainGap = 12;

            HorizontalStack chainsStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, ChildSpacing = ChainGap };
            vStack.Children.Add(chainsStack);

            VerticalStack sideStack = new VerticalStack { VerticalAlignment = EVerticalAlignment.Top, ChildSpacing = vStack.ChildSpacing };
            chainsStack.Children.Add(sideStack);

            sideStack.Children.Add(tunerWrapper = new UIElementWrapper { HorizontalAlignment = EHorizontalAlignment.Stretch });
            sideStack.Children.Add(audioFilePlayerWrapper = new UIElementWrapper { HorizontalAlignment = EHorizontalAlignment.Stretch });

            VerticalStack chainRows = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Top, ChildSpacing = vStack.ChildSpacing };
            chainsStack.Children.Add(chainRows);

            chainRows.Children.Add(inputChainDisplay = new PluginChainDisplay("Input", miniMode: false, PluginPicker) { HorizontalAlignment = EHorizontalAlignment.Left });

            HorizontalStack loopOutputStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Left, ChildSpacing = 22 };
            chainRows.Children.Add(loopOutputStack);

            loopOutputStack.Children.Add(fxLoopDisplay = new PluginChainDisplay("FxLoop", miniMode: false, PluginPicker) { HorizontalAlignment = EHorizontalAlignment.Left });
            loopOutputStack.Children.Add(outputChainDisplay = new PluginChainDisplay("Output", miniMode: false, PluginPicker) { HorizontalAlignment = EHorizontalAlignment.Left });

            if (StompboxClient.Instance.InClientMode)
            {
                dspLoadText = new StringBuilderTextBlock("---")
                {
                    HorizontalAlignment = EHorizontalAlignment.Left,
                    VerticalAlignment = EVerticalAlignment.Bottom,
                    TextColor = Layout.Current.Theme.MutedText,
                    TextFont = Layout.Current.Theme.SmallFont
                };
                Children.Add(dspLoadText);

                Children.Add(new ExtraOptionsButton(EStompboxInterfaceType.DAW)
                {
                    HorizontalAlignment = EHorizontalAlignment.Right,
                    VerticalAlignment = EVerticalAlignment.Bottom,
                });
            }
        }

        protected override void UpdateStatus()
        {
            if (StompboxClient.Instance.InClientMode)
            {
                UpdateDSPLoad(dspLoadText, StompboxClient.Instance.MaxDSPLoad, StompboxClient.Instance.MinDSPLoad);
            }
        }

        void ToggleMidi()
        {
            StompboxClient.Instance.SendCommand("MidiLock" + (midiToggleButton.IsPressed ? "On" : "Off"));
        }

        protected override void UpdateUI()
        {
            ampStack.Children.Clear();

            AddAmpPlugin("Amp");
            AddAmpPlugin("Tonestack");
            AddAmpPlugin("Cabinet");

            topUIStack.Children.Clear();

            topUIStack.Children.Add(programStack);

            topUIStack.Children.Add(new GainPluginInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Input")));

            topUIStack.Children.Add(ampStack);

            topUIStack.Children.Add(new GainPluginInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Master")));

            // Stretched to the column's width (the wider of the two)
            tunerWrapper.Child = new TunerInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Tuner")) { HorizontalAlignment = EHorizontalAlignment.Stretch };
            audioFilePlayerWrapper.Child = new AudioFilePlayerInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("AudioFilePlayer")) { HorizontalAlignment = EHorizontalAlignment.Stretch };

            inputChainDisplay.SetChain(StompboxClient.Instance.GetChain("Input"));
            fxLoopDisplay.SetChain(StompboxClient.Instance.GetChain("FxLoop"));
            outputChainDisplay.SetChain(StompboxClient.Instance.GetChain("Output"));

            SetPresets(presetDropDown);

            UpdateContentLayout();
        }

        void AddAmpPlugin(string slotName)
        {
            IAudioPlugin plugin = StompboxClient.Instance.PluginFactory.CreatePlugin(StompboxClient.Instance.GetSlotPlugin(slotName));

            if (plugin == null)
                return;

            ampStack.Children.Add(new PluginInterface(plugin, slotName)
            {
                VerticalAlignment = EVerticalAlignment.Stretch,
                PluginPicker = PluginPicker,
                HighlightOnHover = true
            });
        }
    }
}
