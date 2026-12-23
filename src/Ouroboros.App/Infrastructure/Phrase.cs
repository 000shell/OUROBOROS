using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// An interface text that remembers how it was written: $"{n} changes applied" keeps the template
/// "{0} changes applied", which is what the language files are looked up by, apart from its values.
/// </summary>
[InterpolatedStringHandler]
public readonly partial struct Phrase
{
    private readonly StringBuilder _key;
    private readonly List<string> _values;

    public Phrase(int literalLength, int formattedCount) { _key = new(literalLength + formattedCount * 3); _values = new(formattedCount); }
    public static implicit operator Phrase(string s) { var p = new Phrase(s.Length, 0); p._key.Append(s); return p; }

    public void AppendLiteral(string s) => _key.Append(s);
    public void AppendFormatted<T>(T value) => Add(value, null);
    public void AppendFormatted<T>(T value, string? format) => Add(value, format);

    private void Add(object? value, string? format)
    {
        _key.Append('{').Append(_values.Count).Append(format is null ? "" : ":" + format).Append('}');
        _values.Add(value is IFormattable f ? f.ToString(format, L.Culture) : value?.ToString() ?? "");
    }

    public string Key => _key.ToString();

    /// <summary>Puts the values into a template, in the order the template asks for them.</summary>
    public string Fill(string template, Func<string, string>? each = null)
    {
        var values = _values;
        return values.Count == 0 ? template : Hole().Replace(template, m => each is null ? values[m.Value[1] - '0'] : each(values[m.Value[1] - '0']));
    }

    [GeneratedRegex(@"\{\d(?::[^}]*)?\}")]
    internal static partial Regex Hole();
}
