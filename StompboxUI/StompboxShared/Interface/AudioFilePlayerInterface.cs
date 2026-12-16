using System;
using UILayout;
using Stompbox;

namespace Stompbox
{
    public class AudioFilePlayerInterface : PluginInterface
    {
        // The engine's RecordState values
        const int RecordStateArmed = 1;
        const int RecordStateRecording = 2;

        // The record button while it isn't recording: a dark (unlit) red
        static readonly UIColor RecordOffColor = new UIColor(110, 35, 35);

        ImageButton recordButton;

        public AudioFilePlayerInterface(IAudioPlugin plugin)
            : base(plugin)
        {

        }

        protected override void AddControls(Dock dock)
        {
            VerticalStack vStack = new VerticalStack { HorizontalAlignment = EHorizontalAlignment.Stretch, VerticalAlignment = EVerticalAlignment.Stretch, ChildSpacing = 2 };
            dock.Children.Add(vStack);

            vStack.Children.Add(new TextBlock(Plugin.Name) { HorizontalAlignment = EHorizontalAlignment.Center, TextColor = foregroundColor });

            vStack.Children.Add(CreateFileControl(Plugin.Parameters[0]));

            // The file's level, and the recording's
            HorizontalStack levelStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center, ChildSpacing = 10 };
            vStack.Children.Add(levelStack);

            levelStack.Children.Add(CreateControl(Plugin.Parameters[1]));

            PluginParameter recordLevel = Plugin.GetParameter("RecLevel");

            // Not there when a remote is connected to an older engine
            if (recordLevel != null)
                levelStack.Children.Add(CreateControl(recordLevel));

            HorizontalStack controlStack = new HorizontalStack { HorizontalAlignment = EHorizontalAlignment.Center, ChildSpacing = 2 };
            vStack.Children.Add(controlStack);

            ImageToggleButton playButton = new ImageToggleButton("Stop", "Play")
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
            };

            playButton.PressAction = delegate
            {
                Plugin.Enabled = playButton.IsPressed;
                Plugin.GetParameter("Playing").Value = playButton.IsPressed ? 1 : 0;
            };

            playButton.SetPressed(Plugin.GetParameter("Playing").Value == 1);

            controlStack.Children.Add(playButton);

            controlStack.Children.Add(new ImageButton("Restart")
            {
                PressAction = delegate
                {
                    StompboxClient.Instance.SendCommand("SetParam " + Plugin.ID + " Position 0");
                }
            });

            // Arms recording (from the next loop around, for one pass), or cancels it
            recordButton = new ImageButton("Record")
            {
                ImageColor = RecordOffColor,
                PressAction = delegate
                {
                    StompboxClient.Instance.SendCommand("SendCommand " + Plugin.ID + " Record");
                }
            };

            controlStack.Children.Add(recordButton);
        }

        protected override void DrawContents()
        {
            UpdateRecordButton();

            base.DrawContents();
        }

        /// <summary>The record button from the engine's record state: dark while idle, blinking while armed, lit while recording.</summary>
        void UpdateRecordButton()
        {
            if (recordButton == null)
                return;

            PluginParameter playing = Plugin.GetParameter("Playing");
            PluginParameter recordState = Plugin.GetParameter("RecordState");

            int state = 0;

            // Only a playing file records (a stopped one's last state is stale)
            if ((playing != null) && (playing.Value == 1) && (recordState != null))
                state = (int)recordState.Value;

            bool lit = (state == RecordStateRecording) || ((state == RecordStateArmed) && (((Environment.TickCount64 / 250) % 2) == 0));

            recordButton.ImageColor = lit ? UIColor.Red : RecordOffColor;
        }
    }
}