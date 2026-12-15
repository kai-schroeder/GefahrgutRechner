using System.Globalization;

namespace GefahrgutRechner.Services;

public static class NumberDisplay
{
    // decimal unterstützt bis zu 28 Nachkommastellen.
    public const string Pattern = "0.############################";

    public static string Format(decimal value) =>
        value.ToString(Pattern, CultureInfo.GetCultureInfo("de-DE"));
}
