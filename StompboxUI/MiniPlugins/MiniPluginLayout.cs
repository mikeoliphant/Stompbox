using System;
using UILayout;
using Stompbox;

namespace MiniPlugins
{
    public class MiniPluginLayout : MonoGameLayout
    {
        public static MiniPluginLayout Instance { get; private set; }

        public MiniPluginLayout()
        {
            Instance = this;

            // The combined sheets (UILayout's and Stompbox's images), built into this DLL
            ImageAssembly = typeof(MiniPluginLayout).Assembly;

            StompboxTheme.Apply(Theme);
        }

        public override void SetHost(MonoGameHost host)
        {
            base.SetHost(host);

            StompboxTheme.ApplyImages(this);

            Host.InactiveSleepTime = TimeSpan.Zero;

            RootUIElement = new MiniPluginInterface();
        }

        public override void Update(float secondsElapsed)
        {
            base.Update(secondsElapsed);

            // The value popups fade after a change
            PluginInterfaceBase.UpdateValuePopups();
        }
    }
}
