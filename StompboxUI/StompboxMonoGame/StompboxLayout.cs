using System;
using UILayout;
using StompboxAPI;

namespace Stompbox
{
    public class StompboxLayout : MonoGameLayout
    {
        public static StompboxLayout Instance { get; private set; }

        bool clientConnected = true;
        RemoteSettings remoteSettings;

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

            StompboxTheme.ApplyImages(this);

            Host.InactiveSleepTime = TimeSpan.Zero;

            InputManager.AddMapping("StompMode", new KeyMapping(InputKey.D1));
            InputManager.AddMapping("Stomp1", new KeyMapping(InputKey.D2));
            InputManager.AddMapping("Stomp2", new KeyMapping(InputKey.D3));
            InputManager.AddMapping("Stomp3", new KeyMapping(InputKey.D4));

            InterfaceBase.SetInterfaceType(InterfaceBase.InterfaceType);
        }

        /// <summary>Connects to the saved server (the default one at first).</summary>
        public void Connect()
        {
            clientConnected = false;

            remoteSettings ??= RemoteSettings.Load(StompboxClient.Instance);

            Connect(remoteSettings.ServerName, remoteSettings.Port);
        }

        void Connect(string serverName, int port)
        {
            StompboxClient.Instance.Connect(serverName, port, delegate (bool connected)
            {
                if (connected)
                {
                    clientConnected = true;

                    // Saved once it works, so a mistyped server isn't kept
                    remoteSettings.ServerName = serverName;
                    remoteSettings.Port = port;

                    remoteSettings.Save(StompboxClient.Instance);
                }
                else
                {
                    ShowConnectDialog(serverName, port.ToString(), "Couldn't connect to " + serverName + ":" + port + "\n" + StompboxClient.Instance.ConnectError);
                }
            });
        }

        /// <summary>
        /// The error, then the server and port to try. No Cancel (Escape does nothing): the remote can't work
        /// without a connection.
        /// </summary>
        void ShowConnectDialog(string serverName, string port, string error)
        {
            VerticalStack stack = new VerticalStack
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                ChildSpacing = 6
            };

            // In orange, a line each, cut short to the dialog's width (the server box sets it); the whole line is the tooltip
            foreach (string errorLine in error.Split('\n'))
            {
                stack.Children.Add(new FittedTextBlock
                {
                    Text = errorLine,
                    TextColor = UIColor.Orange,
                    HorizontalAlignment = EHorizontalAlignment.Stretch,
                    RequestTextWidth = false
                });
            }

            stack.Children.Add(new TextBlock("Server:"));

            // A text box has no width of its own
            TextBox serverBox = new TextBox(256)
            {
                HorizontalAlignment = EHorizontalAlignment.Stretch,
                DesiredWidth = 300,
                Prompt = "Server"
            };
            serverBox.SetText(serverName);
            stack.Children.Add(serverBox);

            stack.Children.Add(new TextBlock("Port:"));

            TextBox portBox = new TextBox(5) { HorizontalAlignment = EHorizontalAlignment.Stretch, Prompt = "Port" };
            portBox.SetText(port);
            stack.Children.Add(portBox);

            InputDialog dialog = null;

            Action connect = delegate
            {
                dialog.Exit();

                string newServerName = serverBox.GetText().Trim();
                string newPort = portBox.GetText().Trim();

                if (newServerName == "")
                {
                    ShowConnectDialog(newServerName, newPort, "Enter a server name or address.");

                    return;
                }

                if (!int.TryParse(newPort, out int portNumber) || (portNumber < 1) || (portNumber > 65535))
                {
                    ShowConnectDialog(newServerName, newPort, "The port must be a number from 1 to 65535.");

                    return;
                }

                Connect(newServerName, portNumber);
            };

            dialog = new InputDialog(stack, new DialogInput { Text = "Connect", Action = connect, IsPrimary = true });

            // Enter in either box (which has the focus, so the dialog leaves Enter to it)
            serverBox.EnterAction = connect;
            portBox.EnterAction = connect;

            ShowPopup(dialog, closeOnOutsideClick: false, dimBehind: true);

            serverBox.Focus();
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