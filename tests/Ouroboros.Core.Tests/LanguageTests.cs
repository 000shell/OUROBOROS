using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ouroboros.Core.Tweaks;
using Xunit;

namespace Ouroboros.Core.Tests;

/// <summary>Spanish, French and Russian live in Assets/lang; a text that is missing there would show up in English.</summary>
public class LanguageTests
{
    private static string App([CallerFilePath] string me = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(me)!, "..", "..", "src", "Ouroboros.App"));

    private static Dictionary<string, string> Read(string code, string part)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(App(), "Assets", "lang", code + ".json")));
        return doc.RootElement.GetProperty(part).EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
    }

    private static string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{\d[^}]*\}").Select(m => m.Value).Order());

    [Theory]
    [InlineData("es"), InlineData("fr"), InlineData("ru")]
    public void EveryTextHasATranslationWithTheSameValues(string code)
    {
        foreach (var part in new[] { "texts", "patterns" })
        {
            var mine = Read(code, part);
            Assert.Equal(Read("es", part).Keys.Order(), mine.Keys.Order());
            Assert.All(mine, p => Assert.False(string.IsNullOrWhiteSpace(p.Value), p.Key));
            Assert.All(mine, p => Assert.True(Holes(p.Key) == Holes(p.Value), p.Key));
        }
    }

    /// <summary>The program finds the values by position, and a pattern without a value stopped it from starting.</summary>
    [Theory, InlineData("es"), InlineData("fr"), InlineData("ru")]
    public void PatternsHaveTheirValuesInOrder(string code) => Assert.All(Read(code, "patterns").Keys, k =>
    {
        var holes = Regex.Matches(k, @"\{(\d)").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(holes);
        Assert.Equal(Enumerable.Range(0, holes.Count).Select(i => i.ToString()), holes);
    });

    [Fact]
    public void EveryTweakIsTranslated()
    {
        var known = Read("es", "texts");
        bool Has(string s) => known.ContainsKey(s) || Regex.Split(s.Trim(), @"(?<=[.!?])\s+(?=[A-Z•""'(])").All(known.ContainsKey);
        var missing = TweakRepository.LoadBuiltIn().Where(t => !t.Retired)
            .SelectMany(t => new[] { t.Name, t.Summary, t.Drawbacks, t.Lab, t.AntiCheatNote }).OfType<string>().Where(s => s.Length > 0 && !Has(s)).Distinct();
        Assert.Empty(missing);
    }

    [Fact]
    public void EveryTextWrittenInThePagesIsTranslated()
    {
        var known = Read("es", "texts");
        var used = Directory.EnumerateFiles(App(), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(@"\obj\") && !f.Contains(@"\bin\"))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"L\.S\(""((?:[^""\\]|\\.)*)"",").Select(m => Regex.Unescape(m.Groups[1].Value))).Distinct().ToList();
        Assert.True(used.Count > 150);
        Assert.DoesNotContain(used, k => k is not ("EN" or "PT") && !known.ContainsKey(k));   // the two letters drawn on the keyboard
    }
}
