using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using ImageSheetProcessor;

namespace StompboxImages
{
    /// <summary>
    /// Stompbox's images, added to UILayout's (the controls are UILayout's default theme). All SVGs: the labels and the
    /// logo are Inter Bold as outlines, each with a black shadow generated from its outline ("...Shadow").
    /// </summary>
    public class StompboxImageSet : ImageSet
    {
        // The dial's layers (drawn 56 units in their SVGs)
        const float DialSize = 42;

        // The logo and chain labels, smaller as the editor got smaller (740 to 623 high)
        const float LabelScale = 623.0f / 740.0f;

        // A label's shadow (in the label SVG's units): its outline grown by this, then blurred, in a margin around the
        // label wide enough for the blur
        const float ShadowGrow = 1.5f;
        const float ShadowBlur = 2;
        const float ShadowMargin = 8;

        public override void AddImages(ImageSetBuilder images)
        {
            // Shaded in gray or black, tinted as they are
            images.AddSvg("PowerOff");
            images.AddSvg("PowerOn");
            images.AddSvg("DialShadow", DialSize);
            images.AddNinePatch("PluginBackground");

            // White bars between black edges (tinting leaves the black)
            images.AddSvg("LevelDisplay");

            // The labels' shadows, black
            AddLabelShadow(images, "StompboxLogo", 228, 46);
            AddLabelShadow(images, "InputChain", 32, 170);
            AddLabelShadow(images, "OutputChain", 32, 197);
            AddLabelShadow(images, "FxLoopChain", 31, 117);

            // White, so they tint
            images.ForceWhite = true;

            // Their SVGs' own sizes, scaled
            images.AddSvg("StompboxLogo", Scaled(228, 46));

            images.AddSvg("InputChain", Scaled(32, 170));
            images.AddSvg("OutputChain", Scaled(32, 197));
            images.AddSvg("FxLoopChain", Scaled(31, 117));

            images.AddSvg("DialBody", DialSize);
            images.AddSvg("DialPointer", DialSize);
            images.AddSvg("DialRing", DialSize);

            // A plugin's menu button, without a frame
            images.AddSvg("MoreButton", 24);

            // Material icon (open a folder)
            images.AddSvg("FileOpen", 24);

            images.AddSvg("Play");
            images.AddSvg("Stop");
            images.AddSvg("Restart");
            images.AddSvg("Record");
        }

        static SizeF Scaled(float width, float height)
        {
            return new SizeF(width * LabelScale, height * LabelScale);
        }

        // A label's shadow ("<name>Shadow"): the label's outline (white in its SVG) filled and stroked in black, so grown,
        // then blurred, with a margin all around. Drawn centered behind the label, it's the margin larger each way.
        static void AddLabelShadow(ImageSetBuilder images, string name, float width, float height)
        {
            string source = Encoding.UTF8.GetString(images.ReadSource(name + ".svg"));

            int bodyStart = source.IndexOf('>', source.IndexOf("<svg")) + 1;
            int bodyEnd = source.LastIndexOf("</svg>");

            string body = source.Substring(bodyStart, bodyEnd - bodyStart).Replace("fill=\"#ffffff\"",
                "fill=\"#000000\" stroke=\"#000000\" stroke-width=\"" + Number(2 * ShadowGrow) + "\" stroke-linejoin=\"round\"");

            float shadowWidth = width + (2 * ShadowMargin);
            float shadowHeight = height + (2 * ShadowMargin);

            string area = Number(-ShadowMargin) + " " + Number(-ShadowMargin) + " " + Number(shadowWidth) + " " + Number(shadowHeight);
            string region = "x=\"" + Number(-ShadowMargin) + "\" y=\"" + Number(-ShadowMargin) + "\" width=\"" +
                Number(shadowWidth) + "\" height=\"" + Number(shadowHeight) + "\"";

            string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"" + Number(shadowWidth) + "\" height=\"" +
                Number(shadowHeight) + "\" viewBox=\"" + area + "\"><defs><filter id=\"shadow\" filterUnits=\"userSpaceOnUse\" " +
                region + "><feGaussianBlur stdDeviation=\"" + Number(ShadowBlur) + "\"/></filter></defs><g filter=\"url(#shadow)\">" +
                body + "</g></svg>";

            byte[] data = Encoding.UTF8.GetBytes(svg);

            SizeF size = Scaled(shadowWidth, shadowHeight);

            images.AddGenerated(name + "Shadow", density =>
                ImageRendering.RenderSvg(new MemoryStream(data), size, density, name + "Shadow (from " + name + ".svg)"));
        }

        static string Number(float value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
