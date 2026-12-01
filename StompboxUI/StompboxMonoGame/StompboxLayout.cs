using System;
using UILayout;
using StompboxAPI;

namespace Stompbox
{
    public class StompboxLayout : MonoGameLayout
    {
        public static StompboxLayout Instance { get; private set; }

        bool clientConnected = true;

        public StompboxLayout()
        {
            Instance = this;

            // The combined sheets (UILayout's and Stompbox's images), built into the plugin or app this is compiled into
            ImageAssembly = typeof(StompboxLayout).Assembly;

            StompboxTheme.Apply(Theme);
        }

        public override void SetHost(MonoGameHost host)
        {
            base.SetHost(host);

            Host.InactiveSleepTime = TimeSpan.Zero;

            InputManager.AddMapping("StompMode", new KeyMapping(InputKey.D1));
            InputManager.AddMapping("Stomp1", new KeyMapping(InputKey.D2));
            InputManager.AddMapping("Stomp2", new KeyMapping(InputKey.D3));
            InputManager.AddMapping("Stomp3", new KeyMapping(InputKey.D4));

            InterfaceBase.SetInterfaceType(InterfaceBase.InterfaceType);
        }

        public void Connect()
        {
            clientConnected = false;

            string serverName = "raspberrypi";

            StompboxClient.Instance.Connect(serverName, 24639, ConnectCallback);
        }

        void ConnectCallback(bool connected)
        {
            if (!connected)
            {
                Layout.Current.ShowTextInputPopup("Enter server:", "raspberrypi", delegate (string serverName)
                {
                    try
                    {
                        StompboxClient.Instance.Connect(serverName, 24639, ConnectCallback);
                    }
                    catch { }
                });
            }
            else
            {
                clientConnected = true;
            }
        }

        public override void Update(float secondsElapsed)
        {
            base.Update(secondsElapsed);

            (RootUIElement as InterfaceBase)?.UpdateInterface();

            if (StompboxClient.Instance.InClientMode)
            {
                if (clientConnected && !StompboxClient.Instance.Connected)
                {
                    Connect();
                }
            }

            if (InputManager.WasClicked("StompMode", this))
            {
                StompboxClient.Instance.SendCommand("HandleMidi " + (0xb0).ToString() + " 32 127");
            }
            else if (InputManager.WasClicked("Stomp1", this))
            {
                StompboxClient.Instance.SendCommand("HandleMidi " + (0xb0).ToString() + " 33 127");
            }
            else if (InputManager.WasClicked("Stomp2", this))
            {
                StompboxClient.Instance.SendCommand("HandleMidi " + (0xb0).ToString() + " 34 127");
            }
            else if (InputManager.WasClicked("Stomp3", this))
            {
                StompboxClient.Instance.SendCommand("HandleMidi " + (0xb0).ToString() + " 35 127");
            }
        }
    }
}