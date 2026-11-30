using ImageSheetProcessor;

namespace StompboxImages
{
    /// <summary>
    /// Stompbox's images, added to UILayout's (the controls are UILayout's default theme). All SVGs: the labels and the
    /// logo are Inter Bold as outlines.
    /// </summary>
    public class StompboxImageSet : ImageSet
    {
        public override void AddImages(ImageSetBuilder images)
        {
            // Shaded in gray or black, tinted as they are
            images.AddSvg("PowerOff");
            images.AddSvg("PowerOn");
            images.AddSvg("DialShadow");
            images.AddNinePatch("PluginBackground");

            // White, so they tint
            images.ForceWhite = true;

            images.AddSvg("StompboxLogo");

            images.AddSvg("InputChain");
            images.AddSvg("OutputChain");
            images.AddSvg("FxLoopChain");

            images.AddSvg("DialBody");
            images.AddSvg("DialPointer");

            images.AddSvg("LevelDisplay");

            images.AddSvg("MoreButton");

            // Material icon (open a folder)
            images.AddSvg("FileOpen", 24);

            images.AddSvg("Play");
            images.AddSvg("Stop");
            images.AddSvg("Restart");
            images.AddSvg("Record");
        }
    }
}
