using System.Text.RegularExpressions;

namespace VoxInk;

internal static class DictationText
{
    const string Han = @"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]";
    const string Western = @"[A-Za-z0-9\uE000]";
    const string Punctuation = "[，。！？；：、（）【】《》「」『』“”‘’…—]";

    // A pause alone is ambiguous. Require a familiar extension unless the speaker says "dot".
    const string Extensions =
        "txt md markdown rst csv tsv log pdf doc docx xls xlsx ppt pptx rtf " +
        "json jsonl xml yaml yml toml ini cfg conf env sql db sqlite " +
        "html htm css scss js jsx ts tsx vue py java cpp hpp cs csproj sln slnx xaml rs php rb sh bat cmd ps1 " +
        "jpg jpeg png gif webp svg ico bmp wav mp3 mp4 mov avi mkv zip rar tar gz 7z exe dll msi bin";
    static readonly string ExtensionPattern = string.Join('|', Extensions.Split(' ')
        .Select(ext => string.Join(@"[ \t]*", ext.ToCharArray())));
    static readonly string FilePattern =
        @"(?<![A-Za-z0-9_./\\-])(?<stem>read[ \t]+me|[A-Za-z_][A-Za-z0-9_-]*)" +
        @"[ \t]*(?:(?:[.。．][ \t]*)?(?<spoken>(?<![A-Za-z0-9_])dot[ \t]+|[点點])|[.。．])[ \t]*" +
        "(?<ext>" + ExtensionPattern + @"|(?(spoken)[A-Za-z][A-Za-z0-9]{1,15}|(?!)))" +
        @"(?![A-Za-z0-9_/\\-]|\.[A-Za-z0-9_])";

    // Mask literal spans before changing punctuation or casing. Include the sentinel
    // itself so that user input cannot interfere with restoration.
    static readonly Regex Literal = new(
        @"\uE000|`[^`\r\n]+`|\[[^\]\r\n]+\]\([^\s)]+\)|" +
        @"(?:https?://|www\.)[!-~]+(?<![.,;:!?])|[A-Za-z]:\\[!-~]+|" +
        @"(?<![A-Za-z0-9._%+-])[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}|" +
        @"(?<![A-Za-z0-9_])[A-Za-z_][A-Za-z0-9_]*\([A-Za-z0-9_, ]*\)|" +
        "(?<product>" + ProductFormatter.VersionPattern + ")|" +
        FilePattern + "|" +
        @"(?<![A-Za-z0-9_.])[A-Za-z_][A-Za-z0-9_-]*(?:\.[A-Za-z0-9_-]+)+(?:/[!-~]*[A-Za-z0-9/])?|" +
        @"C\+\+|C#|\.NET(?![A-Za-z0-9_])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string Format(string text, bool typography = true, bool convertNumbers = false)
    {
        if (!typography && !convertNumbers) return text;
        var parts = text.Split("```", StringSplitOptions.None);
        for (int i = 0; i < parts.Length; i += 2)
            parts[i] = Regex.Replace(parts[i], @"[^\r\n]+", m => FormatLine(m.Value, typography, convertNumbers));
        return string.Join("```", parts);
    }

    static string FormatLine(string line, bool typography, bool convertNumbers)
    {
        var saved = new Queue<string>();
        string s = Literal.Replace(line, m =>
        {
            if (m.Groups["product"].Success) return m.Value;
            string literal = m.Value;
            if (typography && m.Groups["stem"].Success)
                literal = FormatFileName(m);
            saved.Enqueue(literal);
            return "\uE000";
        });
        if (convertNumbers) s = ChineseNumbers.Convert(s);
        if (typography)
        {
            s = Regex.Replace(s, "[０-９]", m => ((char)(m.Value[0] - '０' + '0')).ToString());
            s = Regex.Replace(s, @"(?<=\d)．(?=\d)", ".");
        }
        s = ProductFormatter.Format(s, typography, convertNumbers);
        if (typography) s = ApplyTypography(s);
        return Regex.Replace(s, "\uE000", _ => saved.Dequeue());
    }

    static string FormatFileName(Match match)
    {
        string stem = match.Groups["stem"].Value;
        string extension = Regex.Replace(match.Groups["ext"].Value, @"[ \t]", "").ToLowerInvariant();
        string name = Regex.Replace(stem, @"[ \t]", "").ToUpperInvariant();
        if (name is "AGENTS" or "README" or "LICENSE" or "CHANGELOG" or "CONTRIBUTING")
            return $"{name}.{extension}";
        // Preserve case-sensitive filenames that were already written as a single token.
        return match.Value == stem + "." + match.Groups["ext"].Value && !match.Value.Any(char.IsWhiteSpace)
            ? match.Value : $"{stem}.{extension}";
    }

    static string ApplyTypography(string s)
    {
        s = Regex.Replace(s, @"(?<=\d)[ \u3000]*[％%°‰]", m => m.Value[^1] == '％' ? "%" : m.Value[^1].ToString());
        if (Regex.IsMatch(s, Han))
        {
            s = ChinesePunctuation(s);
            s = Regex.Replace(s, "(?<=" + Han + @")[ \u3000]*(?=" + Western + @"|[+-]\d)", " ");
            s = Regex.Replace(s, @"(?<=[A-Za-z0-9\uE000%°‰℃℉" + SpokenMath.Raised + @"])[ \u3000]*(?=" + Han + ")", " ");
            s = Regex.Replace(s, "(?<=" + SpokenMath.GroupedPower + ")(?=" + Han + ")", " ");
            s = Regex.Replace(s, @"豆瓣 FM(?![a-zA-Z0-9])", "豆瓣FM");
        }
        return s;
    }

    static string ChinesePunctuation(string s)
    {
        s = Regex.Replace(s, "\"([^\"\r\n]+)\"", "“$1”");
        s = Regex.Replace(s, @"[「“][A-Za-z][^」”]*[」”]", m =>
            Regex.IsMatch(m.Value, Han) ? m.Value : Regex.Replace(m.Value, "[，。！？；：] *", mark =>
                ",.!?;:"["，。！？；：".IndexOf(mark.Value[0])] +
                (mark.Index + mark.Length < m.Length - 1 ? " " : "")));
        s = Regex.Replace(s, @"(?<!\^)\(([^()]+)\)", "（$1）");
        // Preserve punctuation inside English sentences and numeric times or lists.
        s = Regex.Replace(s, @"[,;:!?]+|(?<!\.)\.(?!\.)", m =>
        {
            int left = m.Index - 1, right = m.Index + m.Length;
            while (left >= 0 && s[left] == ' ') left--;
            while (right < s.Length && s[right] == ' ') right++;
            if (left >= 0 && right < s.Length && char.IsAsciiLetterOrDigit(s[left]) &&
                (char.IsAsciiLetterOrDigit(s[right]) || s[right] is '”' or '」' or '’')) return m.Value;
            return m.Value.Replace(',', '，').Replace(';', '；').Replace(':', '：')
                .Replace('!', '！').Replace('?', '？').Replace('.', '。');
        });
        s = Regex.Replace(s, @"[ \u3000]*(" + Punctuation + @")[ \u3000]*", "$1");
        s = Regex.Replace(s, @"([，。；：、])\1+", "$1");
        return Regex.Replace(s, "[！？]{2,}", m => new string(m.Value.Distinct().ToArray()));
    }
}
