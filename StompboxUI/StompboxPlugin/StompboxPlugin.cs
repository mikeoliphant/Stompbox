using System;
using AudioPlugSharp;
using AudioPlugSharpUILayout;
using UILayout;

namespace Stompbox
{
    public unsafe class StompboxPlugin : AudioPluginUILayout
    {
        public StompboxAPI.APIClient StompboxClient { get; private set; }

        FloatAudioIOPort monoInput;
        FloatAudioIOPort monoOutput;
        StompboxLayout layout;

        public StompboxPlugin()
        {
            Company = "Nostatic Software";
            Website = "nostatic.org";
            Contact = "contact@nostatic.org";
            PluginName = "stompbox";
            PluginCategory = "Fx";
            // The project's <Version> (or the one CI builds with)
            PluginVersion = typeof(StompboxPlugin).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

            PluginID = 0x43D53D93648B49CA;

            EditorWidth = 1100;
            EditorHeight = 623;

            //Logger.ImmediateMode = true;
            //Logger.WriteToStdErr = true;
        }

        public override void Initialize()
        {
            base.Initialize();

            Debug("Initialize");

            InputPorts = new AudioIOPort[] { monoInput = new FloatAudioIOPort("Mono Input", EAudioChannelConfiguration.Mono) };
            OutputPorts = new AudioIOPort[] { monoOutput = new FloatAudioIOPort("Mono Output", EAudioChannelConfiguration.Mono) };

            StompboxAPI.APIClient.DebugAction = Debug;

            StompboxClient = new StompboxAPI.APIClient();

            StompboxClient.MidiCallback = SendMidiCommand;

            StompboxClient.SendCommand("SetGlobalChain MasterChain MasterIn Chain Input Slot Amp Slot Tonestack Chain FxLoop Slot Cabinet Chain Output MasterChain MasterOut");

            StompboxClient.UpdateProgram();

            StompboxClient.SendCommand("SetChain MasterIn Tuner Input");
            StompboxClient.SendCommand("SetChain MasterOut AudioFilePlayer Master");

            StompboxClient.SetDefaultSlotPlugin("Amp", "NAM");
            StompboxClient.SetDefaultSlotPlugin("Tonestack", "EQ-7");
            StompboxClient.SetDefaultSlotPlugin("Cabinet", "Cabinet");
        }

        public override void Stop()
        {
            base.Stop();

            GC.Collect();
        }

        public void Debug(String debugStr)
        {
            Logger.Log(debugStr);
        }

        public virtual void UpdateUI()
        {
            StompboxClient.UpdateUI();
        }

        protected override MonoGameLayout CreateEditorLayout()
        {
            layout = new StompboxLayout();

            return layout;
        }

        protected override UIElement CreateEditorUI()
        {
            // StompboxLayout builds its interface when it gets its host (SetHost); it fills in on the first frame
            StompboxClient.NeedUIReload = true;

            return layout.RootUIElement;
        }

        protected override void EditorClosing()
        {
            layout = null;
        }

        public override void SetMaxAudioBufferSize(uint maxSamples, EAudioBitsPerSample bitsPerSample)
        {
            base.SetMaxAudioBufferSize(maxSamples, bitsPerSample);

            StompboxClient.SetMaxAudioBufferSize(maxSamples);
        }

        public override void InitializeProcessing()
        {
            base.InitializeProcessing();

            Logger.Log("Sample rate is: " + Host.SampleRate);

            StompboxClient.Init((float)Host.SampleRate);
        }

        public override byte[] SaveState()
        {
            byte[] data = null;

            try
            {
                data = System.Text.Encoding.ASCII.GetBytes(StompboxClient.GetProgramState());
            }
            catch (Exception ex)
            {
                Logger.Log("Save state failed with: " + ex.ToString());
            }

            return data;
        }

        string[] lineSeparator = new string[] { "\r", "\n" };

        public override void RestoreState(byte[] stateData)
        {
            String programString = System.Text.Encoding.ASCII.GetString(stateData);

            string[] commands = programString.Split(lineSeparator, 0);

            foreach (string command in commands)
            {
                if (!string.IsNullOrWhiteSpace(command))
                {
                    StompboxClient.SendCommand(command);
                }
            }

            UpdateUI();
        }

        void SendMidiCommand(int midiCommand, int midiData1, int midiData2)
        {
            Logger.Log("Send midi: " + midiCommand + " " + midiData1 + " " + midiData2);

            switch (midiCommand)
            {
                case 0x80:
                    Host.SendNoteOff(1, midiData1, (float)midiData2 / 127.0f, 0);
                    break;
                case 0x90:
                    Host.SendNoteOn(1, midiData1, (float)midiData2 / 127.0f, 0);
                    break;
            }
        }

        public override void Process()
        {
            StompboxClient.Process(((float**)monoInput.GetAudioBufferPtrs())[0], ((float**)monoOutput.GetAudioBufferPtrs())[0], monoInput.CurrentBufferSize);
        }
    }
}
