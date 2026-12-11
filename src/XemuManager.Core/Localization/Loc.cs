using System.Reflection;
using System.Text.Json;

namespace XemuManager.Core.Localization;

/// <summary>A language the app can show.</summary>
public record Language(string Code, string Name, bool IsRightToLeft, IReadOnlyDictionary<string, string> Texts);

/// <summary>
/// All text the user sees. Each language is one file in Localization/Languages;
/// adding a file there is all it takes to add a language.
/// </summary>
public static class Loc
{
    private const string Default = "en";

    public static IReadOnlyList<Language> Languages { get; } = Load();

    private static readonly Language English = Languages.First(l => l.Code == Default);

    public static Language Current { get; private set; } = English;

    /// <summary>
    /// Switches the language. "pt-PT" gets "pt-BR" if that's the closest there is;
    /// an unknown code means English.
    /// </summary>
    public static void Use(string code) =>
        Current = Languages.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
                  ?? Languages.FirstOrDefault(l => Primary(l.Code).Equals(Primary(code), StringComparison.OrdinalIgnoreCase))
                  ?? English;

    private static string Primary(string code) => code.Split('-')[0];

    /// <returns>The text in the current language, or in English if it isn't translated yet.</returns>
    public static string T(string key)
    {
        var text = Current.Texts.GetValueOrDefault(key) ?? English.Texts.GetValueOrDefault(key) ?? key;

        // The invisible "right-to-left mark" keeps a sentence that starts with an English
        // word, such as xemu, from being laid out left-to-right
        return Current.IsRightToLeft ? "\u200F" + text : text;
    }

    /// <summary>The same, for a text with {0}, {1} placeholders.</summary>
    public static string T(string key, params object?[] values) => string.Format(T(key), values);

    private static List<Language> Load()
    {
        const string folder = ".Localization.Languages.";
        var assembly = Assembly.GetExecutingAssembly();
        var languages = new List<Language>();

        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.Contains(folder)))
        {
            var code = Path.GetFileNameWithoutExtension(name[(name.IndexOf(folder, StringComparison.Ordinal) + folder.Length)..]);
            using var stream = assembly.GetManifestResourceStream(name)!;
            var texts = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;

            languages.Add(new Language(code, texts.GetValueOrDefault("_language") ?? code,
                texts.GetValueOrDefault("_rightToLeft") == "true", texts));
        }

        // English first, the rest by name
        return languages.OrderBy(l => l.Code != Default).ThenBy(l => l.Name).ToList();
    }
}
