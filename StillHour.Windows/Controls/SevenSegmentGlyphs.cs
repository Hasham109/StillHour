namespace StillHour.Windows.Controls;

[Flags]
public enum SevenSegmentMask : byte
{
    None = 0,
    A = 1 << 0, // Top horizontal
    B = 1 << 1, // Upper-right vertical
    C = 1 << 2, // Lower-right vertical
    D = 1 << 3, // Bottom horizontal
    E = 1 << 4, // Lower-left vertical
    F = 1 << 5, // Upper-left vertical
    G = 1 << 6, // Middle horizontal
    All = A | B | C | D | E | F | G
}

/// <summary>
/// Pure bitmask lookup and cell-metric helper for crisp 7-segment LED digits.
/// </summary>
public static class SevenSegmentGlyphs
{
    public const double DigitWidthRatio = 0.56;
    public const double ColonWidthRatio = 0.22;
    public const double SpaceWidthRatio = 0.28;
    public const double CharacterGapRatio = 0.125;

    public static SevenSegmentMask GetMask(char ch) => ch switch
    {
        '0' => SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.C | SevenSegmentMask.D | SevenSegmentMask.E | SevenSegmentMask.F,
        '1' => SevenSegmentMask.B | SevenSegmentMask.C,
        '2' => SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.G | SevenSegmentMask.E | SevenSegmentMask.D,
        '3' => SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.G | SevenSegmentMask.C | SevenSegmentMask.D,
        '4' => SevenSegmentMask.F | SevenSegmentMask.G | SevenSegmentMask.B | SevenSegmentMask.C,
        '5' => SevenSegmentMask.A | SevenSegmentMask.F | SevenSegmentMask.G | SevenSegmentMask.C | SevenSegmentMask.D,
        '6' => SevenSegmentMask.A | SevenSegmentMask.F | SevenSegmentMask.G | SevenSegmentMask.E | SevenSegmentMask.D | SevenSegmentMask.C,
        '7' => SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.C,
        '8' => SevenSegmentMask.All,
        '9' => SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.C | SevenSegmentMask.D | SevenSegmentMask.F | SevenSegmentMask.G,
        '-' => SevenSegmentMask.G,
        _ => SevenSegmentMask.None
    };

    public static bool IsDigitCell(char ch) => (ch >= '0' && ch <= '9') || ch == '-';

    public static double MeasureNormalizedWidth(string? text, double slantDegrees = 0.0)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0.0;
        }

        double total = 0.0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            total += c switch
            {
                ':' => ColonWidthRatio,
                ' ' => SpaceWidthRatio,
                _ => DigitWidthRatio
            };

            if (i < text.Length - 1)
            {
                total += CharacterGapRatio;
            }
        }

        if (Math.Abs(slantDegrees) > 0.01)
        {
            total += Math.Tan(Math.Abs(slantDegrees) * Math.PI / 180.0);
        }

        return total;
    }
}
