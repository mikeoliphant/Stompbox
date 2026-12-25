using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
using StompboxAPI;
using UILayout;

namespace Stompbox
{
    [Activity(
        Label = "@string/app_name",
        MainLauncher = true,
        Icon = "@mipmap/ic_launcher",
        Theme = "@android:style/Theme.Material.NoActionBar",
        AlwaysRetainTaskState = true,
        LaunchMode = LaunchMode.SingleInstance,
        ScreenOrientation = ScreenOrientation.FullUser,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize |
            ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.UiMode
    )]

    public class StompboxActivity : Activity
    {
        // The width the mobile interface is laid out for, in layout units
        const float MobileInterfaceWidth = 480;

        public static StompboxActivity Instance { get; private set; }

        LayoutView view;
        RemoteClient guitarClient;

        protected override void OnCreate(Bundle bundle)
        {
            base.OnCreate(bundle);

            Instance = this;

            guitarClient = new RemoteClient();

            InterfaceBase.InterfaceType = EStompboxInterfaceType.Mobile;

            StompboxLayout layout = new StompboxLayout();

            // The mobile interface is laid out for a screen MobileInterfaceWidth units across (the remote's mobile
            // window): smaller on a screen whose short side is narrower at its density (a phone), as it is otherwise
            Android.Util.DisplayMetrics metrics = Resources.DisplayMetrics;

            float shortSide = Math.Min(metrics.WidthPixels, metrics.HeightPixels) / metrics.Density;

            layout.Scale = Math.Min(1, shortSide / MobileInterfaceWidth);

            view = new LayoutView(this, layout) { KeepScreenOn = true };

            view.SetFullscreen(true);

            SetContentView(view);
        }

        protected override void OnDestroy()
        {
            view?.Close();

            guitarClient?.Disconnect();

            base.OnDestroy();
        }
    }
}
