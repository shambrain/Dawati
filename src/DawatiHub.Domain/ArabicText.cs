using System.Globalization;
using System.Text;

namespace DawatiHub.Domain;

/// <summary>
/// Search-key normalisation. It is applied to a <em>derived</em> search key only;
/// stored display values are never normalised or transliterated.
/// </summary>
public static class ArabicText
{
    private static readonly char[] Diacritics =
    {
        '\u064B', '\u064C', '\u064D', '\u064E', '\u064F',
        '\u0650', '\u0651', '\u0652', '\u0653', '\u0654',
        '\u0655', '\u0656', '\u0657', '\u0658', '\u0659',
        '\u065A', '\u065B', '\u065C', '\u065D', '\u065E',
        '\u065F', '\u0670', '\u0640'
    };

    /// <summary>
    /// Builds a comparison key that folds common Arabic spelling variants and removes
    /// diacritics/tatweel. The original text is never changed by this method.
    /// </summary>
    public static string NormalizeForSearch(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(value.Length);
        var previousWasSpace = true;

        foreach (var raw in value)
        {
            if (Array.IndexOf(Diacritics, raw) >= 0)
            {
                continue;
            }

            var ch = raw switch
            {
                '\u0623' or '\u0625' or '\u0622' or '\u0671' => '\u0627', // أ إ آ ٱ -> ا
                '\u0649' => '\u064A',                                      // ى -> ي
                '\u0629' => '\u0647',                                      // ة -> ه
                '\u0624' => '\u0648',                                      // ؤ -> و
                '\u0626' => '\u064A',                                      // ئ -> ي
                _ => raw
            };

            if (char.IsWhiteSpace(ch))
            {
                if (!previousWasSpace)
                {
                    sb.Append(' ');
                    previousWasSpace = true;
                }

                continue;
            }

            sb.Append(char.ToLowerInvariant(ch));
            previousWasSpace = false;
        }

        return sb.ToString().Trim();
    }

    /// <summary>Formats a serial for display without a trailing <c>.0</c> when integral.</summary>
    public static string FormatSerial(double value)
        => Math.Abs(value - Math.Round(value)) < 0.0000001
            ? ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
            : value.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>
    /// First-strong-character direction, per Unicode Bidirectional Algorithm rules P2/P3.
    /// Used only to choose the presentation direction of a field or cell; the stored string is
    /// never reordered. Digits and punctuation are neutral, so a serial or a date keeps the
    /// direction of its container instead of flipping it.
    /// </summary>
    public static TextDirection DetectDirection(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return TextDirection.Neutral;
        }

        foreach (var ch in value)
        {
            // Only letters carry direction (UAX#9 classes L, R, AL). Digits, punctuation,
            // marks and spaces are weak/neutral, so "١٢٣", "2025-03-27" and "(122)" never
            // flip the direction of the field they appear in.
            if (!IsStrongLetter(ch))
            {
                continue;
            }

            return IsRightToLeft(ch) ? TextDirection.RightToLeft : TextDirection.LeftToRight;
        }

        return TextDirection.Neutral;
    }

    private static bool IsStrongLetter(char ch) =>
        CharUnicodeInfo.GetUnicodeCategory(ch) is
            UnicodeCategory.UppercaseLetter or
            UnicodeCategory.LowercaseLetter or
            UnicodeCategory.TitlecaseLetter or
            UnicodeCategory.ModifierLetter or
            UnicodeCategory.OtherLetter;

    private static bool IsRightToLeft(char ch) => ch switch
    {
        >= '\u0590' and <= '\u05FF' => true, // Hebrew
        >= '\u0600' and <= '\u06FF' => true, // Arabic (letters only reach here)
        >= '\u0700' and <= '\u074F' => true, // Syriac
        >= '\u0750' and <= '\u077F' => true, // Arabic Supplement
        >= '\u0780' and <= '\u07BF' => true, // Thaana
        >= '\u08A0' and <= '\u08FF' => true, // Arabic Extended-A
        >= '\uFB50' and <= '\uFDFF' => true, // Arabic Presentation Forms-A
        >= '\uFE70' and <= '\uFEFF' => true, // Arabic Presentation Forms-B
        _ => false
    };
}

public enum TextDirection
{
    Neutral,
    LeftToRight,
    RightToLeft
}
