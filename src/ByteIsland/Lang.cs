using System;
using System.Globalization;

namespace ByteIsland;

/// <summary>Bahasa tampilan Byte: Indonesia atau Inggris.</summary>
public static class L
{
    private static readonly CultureInfo IdCulture = Safe("id-ID");
    private static readonly CultureInfo EnCulture = Safe("en-US");

    /// <summary>True kalau tampilan memakai bahasa Inggris.</summary>
    public static bool En => Resolve(Settings.Current.Language) == "en";

    /// <summary>Teks sesuai bahasa yang dipilih.</summary>
    public static string T(string id, string en) => Services.Hotkey.Fix(En ? en : id);

    /// <summary>Budaya untuk angka, tanggal, dan nama hari.</summary>
    public static CultureInfo Culture => En ? EnCulture : IdCulture;

    /// <summary>"auto" mengikuti bahasa Windows: Indonesia atau Melayu jadi Indonesia, selain itu Inggris.</summary>
    public static string Resolve(string? setting)
    {
        if (setting == "id" || setting == "en") return setting;
        var two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return two is "id" or "ms" ? "id" : "en";
    }

    /// <summary>Pemisah jam: 14.05 untuk Indonesia, 14:05 untuk Inggris.</summary>
    public static string Hm(DateTime t) => En ? t.ToString("HH:mm", EnCulture) : t.ToString("HH.mm", IdCulture);

    private static CultureInfo Safe(string name)
    {
        try { return CultureInfo.GetCultureInfo(name); }
        catch { return CultureInfo.InvariantCulture; }
    }
}
