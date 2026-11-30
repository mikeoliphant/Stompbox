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

            programStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Center, ChildSpacing = 4 };

            programStack.Children.Add(new ImageElement("StompboxLogo")
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                VerticalAlignment = EVerticalAlignment.Center
            });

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

            programStack.Children.Add(presetDropDown);

            HorizontalStack programHStack2 = new HorizontalStack() { ChildSpacing = 4, HorizontalAlignment = EHorizontalAlignment.Center };
            programStack.Children.Add(programHStack2);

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
            programStack.Children.Add(programHStack3);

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

            HorizontalStack row2Stack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Stretch };
            vStack.Children.Add(row2Stack);

            row2Stack.Children.Add(tunerWrapper = new UIElementWrapper());

            row2Stack.Children.Add(inputChainDisplay = new PluginChainDisplay("Input", miniMode: false) { HorizontalAlignment = EHorizontalAlignment.Center });

            HorizontalStack row3Stack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Stretch };
            vStack.Children.Add(row3Stack);

            row3Stack.Children.Add(audioFilePlayerWrapper = new UIElementWrapper());

            HorizontalStack loopOutputStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center, ChildSpacing = 22 };
            row3Stack.Children.Add(loopOutputStack);

            loopOutputStack.Children.Add(fxLoopDisplay = new PluginChainDisplay("FxLoop", miniMode: false) { HorizontalAlignment = EHorizontalAlignment.Left });
            loopOutputStack.Children.Add(outputChainDisplay = new PluginChainDisplay("Output", miniMode: false) { HorizontalAlignment = EHorizontalAlignment.Left });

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

            tunerWrapper.Child = new TunerInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Tuner"));
            audioFilePlayerWrapper.Child = new AudioFilePlayerInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("AudioFilePlayer"));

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

            ampStack.Children.Add(new PluginInterface(plugin, slotName) { VerticalAlignment = EVerticalAlignment.Stretch });
        }
    }
}
