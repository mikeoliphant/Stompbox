using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;
using UILayout;
using StompboxAPI;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Stompbox
{
    [Activity(
        Label = "@string/app_name",
        MainLauncher = true,
        Icon = "@mipmap/ic_launcher",
        AlwaysRetainTaskState = true,
        LaunchMode = LaunchMode.SingleInstance,
        ScreenOrientation = ScreenOrientation.FullUser,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize
    )]

    public class StompboxActivity : AndroidGameActivity
    {
        // The width the mobile interface is laid out for, in layout units
        const float MobileInterfaceWidth = 480;

        public static StompboxActivity Instance { get; private set; }

        View view;
        RemoteClient guitarClient;
        MonoGameHost GameHost;

        protected override void OnCreate(Bundle bundle)
        {
            base.OnCreate(bundle);

            Instance = this;

            //StompboxLayout.DAWMode = false;

            guitarClient = new RemoteClient();

            InterfaceBase.InterfaceType = EStompboxInterfaceType.Mobile;

            StompboxLayout layout = new StompboxLayout();

            // The mobile interface is laid out for a screen MobileInterfaceWidth units across (the remote's mobile
            // window): smaller on a screen whose short side is narrower at its density (a phone), as it is otherwise
            Android.Util.DisplayMetrics metrics = Resources.DisplayMetrics;

            float shortSide = Math.Min(metrics.WidthPixels, metrics.HeightPixels) / metrics.Density;

            layout.Scale = Math.Min(1, shortSide / MobileInterfaceWidth);

            GameHost = new MonoGameHost(0, 0, fullscreen: true);

            GameHost.IsMouseVisible = true;

            view = GameHost.Services.GetService(typeof(View)) as View;
            view.KeepScreenOn = true;

            SetContentView(view);

            GameHost.StartGame(layout);
        }
    }
}
