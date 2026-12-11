using System;
using UILayout;
using StompboxAPI;

namespace Stompbox
{
    public class StompboxLayout : SkiaLayout
    {
        public static StompboxLayout Instance { get; private set; }

        bool clientConnected = true;

        public StompboxLayout()
        {
            Instance = this;

            // The combined sheets (UILayout's and Stompbox's images), built into this app; loaded before the interface
            // is made, as its elements take the theme's images
            ImageAssembly = typeof(StompboxLayout).Assembly;

            StompboxTheme.Apply(Theme);

            LoadImages();

            StompboxTheme.ApplyImages(this);

            InterfaceBase.SetInterfaceType(InterfaceBase.InterfaceType);
        }

        public void Connect()
        {
            Console.WriteLine("Connecting to Stompbox");

            clientConnected = false;

            string serverName = "localhost";

            StompboxClient.Instance.Connect(serverName, 24639, ConnectCallback);
        }

        void ConnectCallback(bool connected)
        {
            if (!connected)
            {
                Console.WriteLine("Unable to connect to host");
            }
            else
            {
                Console.WriteLine("Connected");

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
        }
    }
}