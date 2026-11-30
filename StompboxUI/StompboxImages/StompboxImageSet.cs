using ImageSheetProcessor;

namespace StompboxImages
{
    /// <summary>
    /// Stompbox's images, added to UILayout's (the controls are UILayout's default theme). All SVGs: the labels and the
    /// logo are Inter Bold as outlines.
    /// </summary>
    public class StompboxImageSet : ImageSet
    {
        // The dial's three layers (drawn 56 units in their SVGs)
        const float DialSize = 42;

        public override void AddImages(ImageSetBuilder images)
        {
            // Shaded in gray or black, tinted as they are
            images.AddSvg("PowerOff");
            images.AddSvg("PowerOn");
            images.AddSvg("DialShadow", DialSize);
            images.AddNinePatch("PluginBackground");

            // White, so they tint
            images.ForceWhite = true;

            images.AddSvg("StompboxLogo");

            images.AddSvg("InputChain");
            images.AddSvg("OutputChain");
            images.AddSvg("FxLoopChain");

            images.AddSvg("DialBody", DialSize);
            images.AddSvg("DialPointer", DialSize);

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
