using System.Text.RegularExpressions;

namespace VoxInk;

internal static class ProductFormatter
{
    const string Left = @"(?<![A-Za-z0-9_./\\])";
    const string Right = @"(?<!\s)(?![A-Za-z0-9_/\\]|\.[A-Za-z0-9_])";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly Dictionary<string, string> Parts = new(StringComparer.OrdinalIgnoreCase);
    static readonly Regex Part = new(@"[A-Za-z]+[0-9]*[A-Za-z]*");
    static readonly Regex Spaces = new(" +");
    static readonly List<(Regex Pattern, string Replacement)> Names = [], Models = [], Identifiers = [];
    static readonly List<(Regex Pattern, string Replacement)> Units = [];
    internal static readonly string VersionPattern;

    static ProductFormatter()
    {
        using var reader = new StreamReader(typeof(ProductFormatter).Assembly
            .GetManifestResourceStream("VoxInk.ProductRules.txt")!);
        var versions = new List<string>();
        string section = "";
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith('[')) { section = line; continue; }
            if (section == "[Parts]")
            {
                foreach (string part in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    Parts.Add(part, part);
                continue;
            }
            var fields = line.Split(" => ", 2);
            if (fields.Length != 2) throw new InvalidDataException(line);
            if (section == "[Units]")
            {
                Units.Add((new Regex(fields[0]), fields[1]));
                continue;
            }
            var rules = section switch
            {
                "[Names]" => Names,
                "[Models]" or "[Versions]" => Models,
                "[Identifiers]" => Identifiers,
                _ => throw new InvalidDataException(section)
            };
            if (section == "[Versions]") versions.Add(fields[0]);
            rules.Add((new Regex(Left + "(?:" + fields[0] + ")" + Right, Options), fields[1]));
        }
        VersionPattern = Left + "(?:" + string.Join('|', versions) + ")" + Right;
    }

    internal static string Format(string text, bool typography, bool numbers)
    {
        if (numbers) text = Apply(text, Identifiers);
        text = Apply(text, Models);
        if (!typography) return text;
        text = Apply(text, Names);
        foreach (var (pattern, replacement) in Units)
            text = pattern.Replace(text, replacement);
        return text;
    }

    static string Apply(string text, List<(Regex Pattern, string Replacement)> rules)
    {
        foreach (var (pattern, replacement) in rules)
            text = pattern.Replace(text, m =>
            {
                var formatted = Spaces.Replace(m.Result(replacement).Trim(), " ");
                return Part.Replace(formatted, p => Parts.GetValueOrDefault(p.Value, p.Value));
            });
        return text;
    }
}
