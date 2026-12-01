using System;
using Stompbox;
using StompboxAPI;
using UILayout;

RemoteClient client = new();

InterfaceBase.InterfaceType = EStompboxInterfaceType.Mobile;

StompboxLayout layout = new StompboxLayout();

// The window's size in units (the display's scale is added)
int width = 1360;
int height = 740;

if (InterfaceBase.InterfaceType == EStompboxInterfaceType.Mobile)
{
    width = 480;
    height = 854;
}
else if (InterfaceBase.InterfaceType == EStompboxInterfaceType.Pedalboard)
{
    width = 320;
    height = 240;
}

using (LayoutWindow window = new LayoutWindow("stompbox", width, height, layout))
{
    window.Run();
}

client.Disconnect();
