using System;
using AudioPlugSharp;
using AudioPlugSharpUILayout;
using UILayout;

namespace MiniPlugins
{
    /// <summary>
    /// A plugin running a fixed chain of stompbox's effects (set up by a subclass's Initialize), with an editor showing
    /// them.
    /// </summary>
    public abstract unsafe class MiniPlugin : AudioPluginUILayout
    {
        public StompboxAPI.APIClient StompboxClient { get; private set; }

        FloatAudioIOPort monoInput;
        FloatAudioIOPort monoOutput;
        MiniPluginLayout layout;

        public MiniPlugin()
        {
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
        }

        public override void SetMaxAudioBufferSize(uint maxSamples, EAudioBitsPerSample bitsPerSample)
        {
            base.SetMaxAudioBufferSize(maxSamples, bitsPerSample);

            StompboxClient.SetMaxAudioBufferSize(maxSamples);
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
            layout = new MiniPluginLayout();

            return layout;
        }

        protected override UIElement CreateEditorUI()
        {
            // MiniPluginLayout builds its interface when it gets its host (SetHost)
            return layout.RootUIElement;
        }

        protected override void EditorClosing()
        {
            layout = null;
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
