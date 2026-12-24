using System;
using System.Globalization;
using System.IO;
using Avalonia;
using PGEQReader;
using PGEdit.Avalonia.Models;

namespace PGEdit.Avalonia;

internal static class Ui
{
    internal static readonly string[] Tags = { "zh-TW", "en", "it", "zh-CN", "ja" };
    private static readonly EquipmentText[] Catalogs = Array.ConvertAll(Tags, tag => new EquipmentText(tag));
    private static string SettingsPath => Path.Combine(
        Environment.GetEnvironmentVariable("PGEDIT_SETTINGS_DIR") ??
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PGEdit.Avalonia", "language.txt");

    public static EquipmentText Text { get; private set; } = Catalogs[0];
    public static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.GetCultureInfo(Text.Language), Text[key], args);

    // Include all translations so the current filter and selection survive a switch.
    public static bool Matches(UnitType type, string query) =>
        Array.Exists(Catalogs, c => c.TypeName((int)type).Contains(query, StringComparison.OrdinalIgnoreCase));

    public static void Initialize()
    {
        var culture = CultureInfo.CurrentUICulture;
        var tag = culture.TwoLetterISOLanguageName switch
        {
            "zh" when culture.Name is "zh-CN" or "zh-SG" ||
                      culture.Name.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase) => "zh-CN",
            "zh" => "zh-TW", "ja" => "ja", "it" => "it", _ => "en"
        };
        try
        {
            if (File.Exists(SettingsPath))
            {
                var saved = File.ReadAllText(SettingsPath).Trim();
                if (Array.IndexOf(Tags, saved) >= 0) tag = saved;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        Apply(Array.IndexOf(Tags, tag), false);
    }

    public static void Apply(int index, bool remember)
    {
        if ((uint)index >= Catalogs.Length) return;
        Text = Catalogs[index];
        if (Application.Current is { } app)
        {
            foreach (var key in Text.Keys) app.Resources["Ui." + key] = Text[key];
            foreach (var field in Text.Keys)
                if (StatBounds.Hint(field) is { } hint) app.Resources["Tip." + field] = hint;
        }
        if (!remember) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, Text.Language);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Read-only profile: the in-memory choice still works.
        }
    }
}
