using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;

namespace Ouroboros.App.Infrastructure;

/// <summary>One language of Assets/lang. "patterns" are texts that the engine builds with values: {0} stands for a value.</summary>
public sealed class LangFile
{
    public Dictionary<string, string> Texts { get; }
    private readonly List<(string Start, Regex Whole, string Template)> _patterns = [];

    private LangFile(JsonElement root)
    {
        Texts = root.GetProperty("texts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);
        foreach (var p in root.GetProperty("patterns").EnumerateObject())
        {
            var hole = p.Name.IndexOf("{", StringComparison.Ordinal);
            var regex = "^" + string.Join("(.+?)", Phrase.Hole().Split(p.Name).Select(Regex.Escape)) + "$";
            _patterns.Add((p.Name[..hole], new Regex(regex, RegexOptions.CultureInvariant), p.Value.GetString()!));
        }
    }

    public static LangFile Load(string code)
    {
        using var s = Application.GetResourceStream(new Uri($"pack://application:,,,/OUROBOROS;component/Assets/lang/{code}.json")).Stream;
        using var doc = JsonDocument.Parse(s);
        return new(doc.RootElement);
    }

    /// <summary>The translation of a text built with values, whose own words are translated too; null if it is none of them.</summary>
    public string? Match(string s)
    {
        foreach (var (start, whole, template) in _patterns)
        {
            if (!s.StartsWith(start, StringComparison.Ordinal)) continue;
            var m = whole.Match(s);
            if (m.Success) return Phrase.Hole().Replace(template, h => L.T(m.Groups[h.Value[1] - '0' + 1].Value));
        }
        return null;
    }
}
