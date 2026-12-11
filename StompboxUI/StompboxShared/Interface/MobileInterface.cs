using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UILayout;

namespace Stompbox
{
    public class MobileInterface : InterfaceBase
    {
        PluginChainDisplay inputChainDisplay;
        PluginChainDisplay fxLoopDisplay;
        PluginChainDisplay outputChainDisplay;

        Dock selectedPluginDock;
        PluginInterface currentSelectedPlugin;
        UIElementWrapper selectedPluginWrapper;

        HorizontalStack topUIStack;
        VerticalStack programStack;
        HorizontalStack ampStack;
        DropDown<int> presetDropDown;
        TextToggleButton midiToggleButton;
        StringBuilderTextBlock dspLoadText;

        public MobileInterface()
        {
            Padding = new LayoutPadding(2);
            BackgroundColor = Layout.Current.Theme.Background;

            VerticalStack vStack = new VerticalStack
            {
                ChildSpacing = 2,
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                VerticalAlignment = EVerticalAlignment.Stretch
            };
            Children.Add(vStack);

            topUIStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Stretch };
            vStack.Children.Add(topUIStack);

            programStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Center, ChildSpacing = 4 };

            programStack.Children.Add(new StompboxLogoButton(shadowed: false)
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                VerticalAlignment = EVerticalAlignment.Center,
            });

            presetDropDown = new DropDown<int>
            {
                NoSelectionText = "-- No Preset --",
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                Margin = new LayoutPadding(4, 0)
            };

            presetDropDown.SelectAction = delegate
            {
                if (presetDropDown.SelectedIndex != -1)
                {
                    StompboxClient.Instance.SendCommand("LoadPreset " + presetDropDown.Text);

                    StompboxClient.Instance.UpdateProgram();
                }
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
                        StompboxClient.Instance.SendCommand("SavePreset " + presetDropDown.Text);
                }
            });
            programHStack2.Children.Add(new TextButton("Save As")
            {
                ClickAction = DoSavePresetAs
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

            HorizontalStack buttonStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center, ChildSpacing = 4 };
            programStack.Children.Add(buttonStack);

            buttonStack.Children.Add(new TextButton("Tuner")
            {
                ClickAction = delegate
                {
                    SetSelectedPlugin(new TunerInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Tuner")));
                }
            });

            buttonStack.Children.Add(new TextButton("Player")
            {
                ClickAction = delegate
                {
                    SetSelectedPlugin(new AudioFilePlayerInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("AudioFilePlayer")));
                }
            });

            buttonStack.Children.Add(new TextButton("Recorder")
            {
                ClickAction = delegate
                {
                    SetSelectedPlugin(new AudioFileRecorderInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("AudioRecorder")));
                }
            });

            int plugHeight = 76;

            ampStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center, DesiredHeight = plugHeight };
            vStack.Children.Add(ampStack);

            vStack.Children.Add(inputChainDisplay = new PluginChainDisplay("Input", miniMode: true, PluginPicker)
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                Margin = new LayoutPadding(4, 0),
                PluginHeight = plugHeight,
                PluginClickAction = PluginClicked
            });

            vStack.Children.Add(fxLoopDisplay = new PluginChainDisplay("FxLoop", miniMode: true, PluginPicker)
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                Margin = new LayoutPadding(4, 0),
                PluginHeight = plugHeight,
                PluginClickAction = PluginClicked
            });

            vStack.Children.Add(outputChainDisplay = new PluginChainDisplay("Output", miniMode: true, PluginPicker)
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                Margin = new LayoutPadding(4, 0),
                PluginHeight = plugHeight,
                PluginClickAction = PluginClicked
            });

            // The selected plugin at the bottom of the room the chains leave, so the room is between them
            selectedPluginDock = new Dock { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch };
            vStack.Children.Add(selectedPluginDock);

            selectedPluginWrapper = new UIElementWrapper
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                VerticalAlignment = EVerticalAlignment.Bottom,
                Margin = new LayoutPadding(0, 0, 0, 32)
            };
            selectedPluginDock.Children.Add(selectedPluginWrapper);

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
            }

            Children.Add(new ExtraOptionsButton(EStompboxInterfaceType.Mobile)
            {
                HorizontalAlignment = EHorizontalAlignment.Right,
                VerticalAlignment = EVerticalAlignment.Bottom,
            });
        }

        void PluginClicked(PluginChainDisplay chainDisplay, PluginInterfaceBase plugin)
        {
            SetSelectedPlugin(plugin as MiniPluginInterface, chainDisplay);
        }

        void ToggleMidi()
        {
            StompboxClient.Instance.SendCommand("MidiLock" + (midiToggleButton.IsPressed ? "On" : "Off"));
        }

        protected override void UpdateStatus()
        {
            if (StompboxClient.Instance.InClientMode)
            {
                UpdateDSPLoad(dspLoadText, StompboxClient.Instance.MaxDSPLoad, StompboxClient.Instance.MinDSPLoad);
            }
        }

        protected override void UpdateUI()
        {
            ampStack.Children.Clear();

            AddAmpPlugin("Amp");
            AddAmpPlugin("Tonestack");
            AddAmpPlugin("Cabinet");

            topUIStack.Children.Clear();

            topUIStack.Children.Add(new GainPluginInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Input")));

            topUIStack.Children.Add(programStack);

            topUIStack.Children.Add(new GainPluginInterface(StompboxClient.Instance.PluginFactory.CreatePlugin("Master")));


            inputChainDisplay.SetChain(StompboxClient.Instance.GetChain("Input"));
            fxLoopDisplay.SetChain(StompboxClient.Instance.GetChain("FxLoop"));
            outputChainDisplay.SetChain(StompboxClient.Instance.GetChain("Output"));

            SetPresets(presetDropDown);

            if (currentSelectedPlugin != null)
            {
                if (!StompboxClient.Instance.AllActivePlugins.Where(p => (p.ID == currentSelectedPlugin.Plugin.ID)).Any())
                {
                    SetSelectedPlugin(null);
                }
            }

            UpdateContentLayout();
        }

        void AddAmpPlugin(string slotName)
        {
            IAudioPlugin plugin = StompboxClient.Instance.PluginFactory.CreatePlugin(StompboxClient.Instance.GetSlotPlugin(slotName));

            if (plugin == null)
                return;

            MiniPluginInterface miniPlug = new MiniPluginInterface(plugin) { HighlightOnHover = true };

            miniPlug.ClickAction = delegate { SetSelectedPlugin(miniPlug, slotName); };

            ampStack.Children.Add(miniPlug);
        }

        public void SetSelectedPlugin(MiniPluginInterface plugin, PluginChainDisplay chainDisplay)
        {
            if (plugin == null)
            {
                SetSelectedPlugin(null);
            }
            else
            {
                PluginInterface pluginInterface = new PluginInterface(plugin.Plugin, new UIColor(200, 200, 200), chainDisplay)
                {
                    MinWidth = 187,
                    MiniPlugin = plugin,
                    PluginPicker = PluginPicker
                };

                SetSelectedPlugin(pluginInterface);
            }

            UpdateContentLayout();
        }

        public void SetSelectedPlugin(MiniPluginInterface plugin, string slotName)
        {
            if (plugin == null)
            {
                SetSelectedPlugin(null);
            }
            else
            {
                PluginInterface pluginInterface = new PluginInterface(plugin.Plugin, slotName)
                {
                    MinWidth = 187,
                    MiniPlugin = plugin,
                    PluginPicker = PluginPicker
                };

                SetSelectedPlugin(pluginInterface);
            }

            UpdateContentLayout();
        }


        public void SetSelectedPlugin(PluginInterface pluginInterface)
        {
            if ((selectedPluginWrapper.Child as PluginInterface) != null)
            {
                (selectedPluginWrapper.Child as PluginInterface).Close();
            }

            if (pluginInterface is TunerInterface)
                pluginInterface.Plugin.Enabled = true;

            currentSelectedPlugin = pluginInterface;
            selectedPluginWrapper.Child = pluginInterface;

            UpdateContentLayout();
        }
    }
}
