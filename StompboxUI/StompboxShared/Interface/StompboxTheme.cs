using UILayout;

namespace Stompbox
{
    /// <summary>
    /// Stompbox's colors on top of UILayout's default theme: a lighter background and outlines, a darker fill inside
    /// frames, a gray accent (hover and open borders, the chosen item) and a gray accent fill (slider fills) that stay in
    /// the background next to the plugins' own colors. Applied by each layout as it's made, before any element reads the theme.
    /// </summary>
    public static class StompboxTheme
    {
        public static void Apply(UITheme theme)
        {
            // UILayout's (28, 30, 35), 20% lighter four times
            theme.Background = new UIColor(59, 62, 72);

            // Inside frames (buttons, drop-downs, text boxes, popups): UILayout's (42, 46, 54), 20% darker
            theme.Surface = new UIColor(34, 37, 43);

            // Frame outlines: UILayout's (74, 80, 90), 20% lighter twice
            theme.Border = new UIColor(107, 115, 130);

            // Gray, between the border and the text, instead of UILayout's blue
            theme.Accent = new UIColor(200, 200, 200);

            // Slider fills: a mid gray, apart from the dark unfilled track and from light plugin colors
            theme.AccentFill = new UIColor(120, 120, 120);
        }

        /// <summary>
        /// Stompbox's images in place of UILayout's: its dials (UILayout's <see cref="Knob"/>, with no highlight) and its
        /// power lamps (<see cref="ToggleSwitch"/>, with a ring on hover). Called once the layout's images have loaded, as
        /// loading them sets the theme's images.
        /// </summary>
        public static void ApplyImages(Layout layout)
        {
            UITheme theme = layout.Theme;

            theme.KnobShadow = layout.GetImage("DialShadow");
            theme.KnobBody = layout.GetImage("DialBody");
            theme.KnobHighlight = null;
            theme.KnobRing = layout.GetImage("DialRing");
            theme.KnobPointer = layout.GetImage("DialPointer");

            theme.ToggleSwitchOn = layout.GetImage("PowerOn");
            theme.ToggleSwitchOff = layout.GetImage("PowerOff");
            theme.ToggleSwitchRing = layout.GetImage("LampRing");
        }
    }
}
