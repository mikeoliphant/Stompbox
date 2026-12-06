namespace StompboxSymDsp;

/// <summary>
/// Stompbox's hints in SymDsp metadata (ParamOptions.Meta, [DspMeta]), read by stompbox-stomps/SymDspStomp.h.
/// Use these rather than strings, so a key the adapter doesn't know can't slip in.
/// </summary>
public static class StompboxMeta
{
    /// <summary>A parameter's control, one of <see cref="StompboxParameterType"/>.</summary>
    public const string ParameterType = "stompbox.parameterType";

    /// <summary>The plugin's colors, as "#rrggbb".</summary>
    public const string BackgroundColor = "stompbox.backgroundColor";
    public const string ForegroundColor = "stompbox.foregroundColor";
}

/// <summary>Values for <see cref="StompboxMeta.ParameterType"/> (Stompbox's PARAMETER_TYPE_*).</summary>
public static class StompboxParameterType
{
    public const string Knob = "knob";
    public const string VSlider = "vslider";

    /// <summary>A meter (output parameter) shown on a power scale.</summary>
    public const string Power = "power";
}
