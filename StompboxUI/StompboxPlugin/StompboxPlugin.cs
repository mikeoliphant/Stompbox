using System;
using AudioPlugSharp;
using AudioPlugSharpUILayout;
using UILayout;

namespace Stompbox
{
    public unsafe class StompboxPlugin : AudioPluginUILayout
    {
        public StompboxAPI.APIClient StompboxClient { get; private set; }

        // Transpose, in semitones: a host parameter (also set by its MIDI controller) that goes to the engine as that same
        // controller, so a preset's MIDI map (MapController) decides what it moves: a pitch shifter's shift, -12 to 12.
        const int TransposeController = 20;
        const double TransposeMin = -12;
        const double TransposeMax = 12;

        FloatAudioIOPort monoInput;
        FloatAudioIOPort monoOutput;
        StompboxLayout layout;
        AudioPluginParameter transposeParameter;
        int sentTranspose = int.MinValue;
        bool wasPresetLoading;

        public StompboxPlugin()
        {
            Company = "Nostatic Software";
            Website = "nostatic.org";
            Contact = "contact@nostatic.org";
            PluginName = "stompbox";
            PluginCategory = "Fx";
            // <Version> in Directory.Build.props (or the one CI builds with)
            PluginVersion = typeof(StompboxPlugin).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

            LegacyPluginID = 0x43D53D93648B49CA;

            // For Transpose's MIDI controller
            HasMidiInput = true;

            EditorWidth = 1100;
            EditorHeight = 623;

            SaveStateData = new StompboxSaveState { EditorWidth = EditorWidth, EditorHeight = EditorHeight };

            //Logger.ImmediateMode = true;
            //Logger.WriteToStdErr = true;
        }

        public override void Initialize()
        {
            base.Initialize();

            Debug("Initialize");

            InputPorts = new AudioIOPort[] { monoInput = new FloatAudioIOPort("Mono Input", EAudioChannelConfiguration.Mono) };
            OutputPorts = new AudioIOPort[] { monoOutput = new FloatAudioIOPort("Mono Output", EAudioChannelConfiguration.Mono) };

            // Continuous, rounded where it's used: a controller's value then lands on the semitone a sender aiming at
            // -12 to 12 linearly means (as ChartPlayer's tuning shift does)
            transposeParameter = new AudioPluginParameter
            {
                ID = "transpose",
                Name = "Transpose",
                MinValue = TransposeMin,
                MaxValue = TransposeMax,
                DefaultValue = 0,
                ValueFormat = "{0:0}st"
            };

            AddParameter(transposeParameter);
            AddMidiControllerMapping(transposeParameter, TransposeController);

            StompboxAPI.APIClient.DebugAction = Debug;

            StompboxClient = new StompboxAPI.APIClient();

            Debug("Engine: " + StompboxAPI.StompboxLibrary.LoadedLibrary);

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

        protected override GpuLayout CreateEditorLayout()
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

        // The program, with the editor's size (AudioPluginBase's state)
        public override byte[] SaveState()
        {
            try
            {
                ((StompboxSaveState)SaveStateData).Program = StompboxClient.GetProgramState();
            }
            catch (Exception ex)
            {
                Logger.Log("Save state failed with: " + ex.ToString());

                return null;
            }

            return base.SaveState();
        }

        string[] lineSeparator = new string[] { "\r", "\n" };

        public override void RestoreState(byte[] stateData)
        {
            if (stateData == null) return;

            // Before 0.3 the state was the program's text alone
            if (!IsXml(stateData))
            {
                RunProgram(System.Text.Encoding.UTF8.GetString(stateData));

                return;
            }

            base.RestoreState(stateData);

            RunProgram((SaveStateData as StompboxSaveState)?.Program ?? "");
        }

        static bool IsXml(byte[] data)
        {
            int start = ((data.Length >= 3) && (data[0] == 0xEF) && (data[1] == 0xBB) && (data[2] == 0xBF)) ? 3 : 0;

            return (data.Length > start) && (data[start] == '<');
        }

        void RunProgram(string programString)
        {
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

        // Sends Transpose to the engine as its controller when it changes, and again once a preset has loaded (the preset
        // brings its own value for what the controller moves). Never while a preset loads: its MIDI map is being replaced.
        void UpdateTranspose()
        {
            bool presetLoading = StompboxClient.IsPresetLoading;

            if (!presetLoading)
            {
                int semitones = (int)Math.Round(transposeParameter.ProcessValue);

                if ((semitones != sentTranspose) || wasPresetLoading)
                {
                    int value = (int)Math.Round((semitones - TransposeMin) * 127 / (TransposeMax - TransposeMin));

                    // Mapped in the preset: the engine changed a parameter itself, which the interface only shows once it's
                    // built again (as after a preset change)
                    if (StompboxClient.HandleMidiCommand(0xB0, TransposeController, value))
                        StompboxClient.NeedUIReload = true;

                    sentTranspose = semitones;
                }
            }

            wasPresetLoading = presetLoading;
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
            // The host's events: Transpose's changes
            Host.ProcessAllEvents();

            UpdateTranspose();

            StompboxClient.Process(((float**)monoInput.GetAudioBufferPtrs())[0], ((float**)monoOutput.GetAudioBufferPtrs())[0], monoInput.CurrentBufferSize);
        }
    }

    /// <summary>Stompbox's saved state: AudioPlugSharp's (the editor's size) with the program's text.</summary>
    public class StompboxSaveState : AudioPluginSaveState
    {
        public string Program { get; set; }
    }
}
