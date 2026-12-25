using System;
using System.Threading;
using UILayout;
using StompboxAPI;

namespace Stompbox
{
    public class StompboxLayout : GpuLayout
    {
        public static StompboxLayout Instance { get; private set; }

        bool clientConnected = true;
        RemoteSettings remoteSettings;

        // What came of connecting, from the client's thread, until Update takes it
        Action connectResult;

        public StompboxLayout()
        {
            Instance = this;

            // The combined sheets (UILayout's and Stompbox's images), built into the plugin or app this is compiled into
            ImageAssembly = typeof(StompboxLayout).Assembly;

            StompboxTheme.Apply(Theme);
        }

        public override void SetHost(GpuHost host)
        {
            base.SetHost(host);

            StompboxTheme.ApplyImages(this);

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
            // It doesn't wait for the connection, and calls back on another thread
            StompboxClient.Instance.Connect(serverName, port, connected =>
            {
                string error = StompboxClient.Instance.ConnectError;

                Volatile.Write(ref connectResult, () => ConnectFinished(serverName, port, connected, error));
            });
        }

        void ConnectFinished(string serverName, int port, bool connected, string error)
        {
            if (!connected)
            {
                ShowConnectDialog(serverName, port.ToString(), "Couldn't connect to " + serverName + ":" + port + "\n" + error);

                return;
            }

            clientConnected = true;

            // Saved once it works, so a mistyped server isn't kept
            remoteSettings.ServerName = serverName;
            remoteSettings.Port = port;

            remoteSettings.Save(StompboxClient.Instance);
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

            Interlocked.Exchange(ref connectResult, null)?.Invoke();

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