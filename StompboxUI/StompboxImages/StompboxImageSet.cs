using System.Drawing;
using System.Text;
using ImageSheetProcessor;
using SkiaSharp;

namespace StompboxImages
{
    /// <summary>
    /// Stompbox's images, added to UILayout's (the controls are UILayout's default theme). All SVGs. The logo and the
    /// chain labels are Segoe UI Black as outlines, made once with the image processor's "text-svg" (each SVG's comment
    /// has its text and size), each with a black shadow made from its outline ("...Shadow").
    /// </summary>
    public class StompboxImageSet : ImageSet
    {
        // The dial's layers (drawn 56 units in their SVGs)
        const float DialSize = 42;

        // The logo and chain labels, smaller as the editor got smaller (740 to 623 high)
        const float LabelScale = 623.0f / 740.0f;

        // The logo and the chain labels, at their SVGs' own sizes, scaled
        static readonly string[] Labels = { "StompboxLogo", "InputChain", "OutputChain", "FxLoopChain" };

        public override void AddImages(ImageSetBuilder images)
        {
            // Shaded in gray or black, tinted as they are
            images.AddSvg("PowerOff");
            images.AddSvg("PowerOn");
            images.AddSvg("DialShadow", DialSize);
            images.AddNinePatch("PluginBackground");

            // White bars between black edges (tinting leaves the black)
            images.AddSvg("LevelDisplay");

            // White, so they tint
            images.ForceWhite = true;

            // The labels, with their shadows (black)
            foreach (string label in Labels)
            {
                SizeF size = LabelSize(images, label);

                images.AddSvg(label, size);
                images.AddSvgShadow(label, size);
            }

            // A plugin's highlight, a ring on its box's edge (the same nine-patch geometry as PluginBackground)
            images.AddNinePatch("PluginHighlight");

            images.AddSvg("DialBody", DialSize);
            images.AddSvg("DialPointer", DialSize);
            images.AddSvg("DialRing", DialSize);

            // A power lamp's highlight ring (the lamps' size)
            images.AddSvg("LampRing");

            // A plugin's menu button, without a frame
            images.AddSvg("MoreButton", 24);

            // Material icon (open a folder)
            images.AddSvg("FileOpen", 24);

            images.AddSvg("Play");
            images.AddSvg("Stop");
            images.AddSvg("Restart");
            images.AddSvg("Record");
        }

        // A label's SVG size, scaled
        static SizeF LabelSize(ImageSetBuilder images, string name)
        {
            SKSize size = TextOutlines.SvgSize(Encoding.UTF8.GetString(images.ReadSource(name + ".svg")), name + ".svg");

            return new SizeF(size.Width * LabelScale, size.Height * LabelScale);
        }
    }
}
