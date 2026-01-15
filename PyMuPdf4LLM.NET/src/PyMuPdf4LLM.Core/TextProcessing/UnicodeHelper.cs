namespace PyMuPdf4LLM.TextProcessing;

/// <summary>
/// Unicode utilities for bullet detection and character operations.
/// </summary>
public static class UnicodeHelper
{
    /// <summary>
    /// Standard bullet characters.
    /// </summary>
    private static readonly HashSet<int> BulletRunes = new()
    {
        0x2022,  // • BULLET
        0x2023,  // TRIANGULAR BULLET
        0x2043,  // HYPHEN BULLET
        0x204C,  // BLACK LEFTWARDS BULLET
        0x204D,  // BLACK RIGHTWARDS BULLET
        0x2219,  // BULLET OPERATOR
        0x25AA,  // BLACK SMALL SQUARE
        0x25AB,  // WHITE SMALL SQUARE
        0x25B8,  // BLACK RIGHT-POINTING SMALL TRIANGLE
        0x25BA,  // BLACK RIGHT-POINTING POINTER
        0x25C6,  // BLACK DIAMOND
        0x25CB,  // WHITE CIRCLE
        0x25CF,  // BLACK CIRCLE
        0x25E6,  // WHITE BULLET
        0x2605,  // BLACK STAR
        0x2606,  // WHITE STAR
        0x2610,  // BALLOT BOX
        0x2611,  // BALLOT BOX WITH CHECK
        0x2612,  // BALLOT BOX WITH X
        0x2713,  // CHECK MARK
        0x2714,  // HEAVY CHECK MARK
        0x2717,  // BALLOT X
        0x2718,  // HEAVY BALLOT X
        0x25A0,  // BLACK SQUARE
        0x25A1,  // WHITE SQUARE
        0x25B6,  // BLACK RIGHT-POINTING TRIANGLE
        0x25B7,  // WHITE RIGHT-POINTING TRIANGLE
        0x25C0,  // BLACK LEFT-POINTING TRIANGLE
        0x25C1,  // WHITE LEFT-POINTING TRIANGLE
        0x27A4,  // BLACK RIGHTWARDS ARROWHEAD
        0x2192,  // RIGHTWARDS ARROW
        '-',     // HYPHEN-MINUS
        '*',     // ASTERISK
        0x2013,  // EN DASH
        0x2014,  // EM DASH
        0x25AA,  // BLACK SMALL SQUARE
        0x25FE,  // BLACK MEDIUM SMALL SQUARE
        0x25FC,  // BLACK MEDIUM SQUARE
        0x25FB,  // WHITE MEDIUM SQUARE
        0x25FD,  // WHITE MEDIUM SMALL SQUARE
        0x25B9,  // WHITE RIGHT-POINTING SMALL TRIANGLE
    };

    /// <summary>
    /// Private use bullets that should be normalized to standard bullet.
    /// </summary>
    private static readonly HashSet<int> PrivateUseBullets = new()
    {
        0xF0B7,  // Private use (common in some PDFs)
        0xF076,  // Private use
        0xF0B6,  // Private use
        0xF0A7,  // Private use
    };

    /// <summary>
    /// Normalizes private use bullet characters to standard bullet (U+2022).
    /// </summary>
    public static int NormalizePrivateListUnicode(int rune)
    {
        return PrivateUseBullets.Contains(rune) ? 0x2022 : rune;
    }

    /// <summary>
    /// Returns true if the rune is a bullet character.
    /// </summary>
    public static bool IsBulletRune(int rune)
    {
        int normalized = NormalizePrivateListUnicode(rune);
        return BulletRunes.Contains(normalized) || PrivateUseBullets.Contains(rune);
    }

    /// <summary>
    /// Gets the first code point from a string at the given index.
    /// Returns the rune and advances the index past it.
    /// </summary>
    public static int GetRune(string text, ref int index)
    {
        if (string.IsNullOrEmpty(text) || index >= text.Length)
            return 0;

        char c = text[index];
        if (char.IsHighSurrogate(c) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
        {
            int rune = char.ConvertToUtf32(c, text[index + 1]);
            index += 2;
            return rune;
        }

        index++;
        return c;
    }

    /// <summary>
    /// Gets the first code point from a string.
    /// </summary>
    public static int GetFirstRune(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        int index = 0;
        return GetRune(text, ref index);
    }

    /// <summary>
    /// Returns the number of UTF-16 code units needed for the rune.
    /// </summary>
    public static int RuneLength(int rune)
    {
        return rune > 0xFFFF ? 2 : 1;
    }

    /// <summary>
    /// Converts a rune to a string.
    /// </summary>
    public static string RuneToString(int rune)
    {
        if (rune <= 0xFFFF)
            return ((char)rune).ToString();
        return char.ConvertFromUtf32(rune);
    }
}
