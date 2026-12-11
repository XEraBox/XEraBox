using System.Text.RegularExpressions;
using XemuManager.Core.Localization;

namespace XemuManager.Core.Tests;

/// <summary>Catches the mistakes that are easy to make in a translation file.</summary>
public class LocalizationTests
{
    private static Language English => Loc.Languages.First(l => l.Code == "en");

    public static TheoryData<string> Codes => new(Loc.Languages.Select(l => l.Code));

    [Fact]
    public void English_and_Persian_are_included()
    {
        Assert.Contains(Loc.Languages, l => l.Code == "en" && !l.IsRightToLeft);
        Assert.Contains(Loc.Languages, l => l.Code == "fa" && l.IsRightToLeft);
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Has_no_unknown_keys(string code)
    {
        var language = Loc.Languages.First(l => l.Code == code);

        Assert.Empty(language.Texts.Keys.Except(English.Texts.Keys));
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Keeps_the_placeholders(string code)
    {
        var language = Loc.Languages.First(l => l.Code == code);

        foreach (var (key, text) in language.Texts)
            Assert.True(Placeholders(text) == Placeholders(English.Texts[key]),
                $"{code}.json, \"{key}\": the {{0}} placeholders differ from en.json");
    }

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+(:[^}]*)?\}").Select(m => m.Value).Order());
}
