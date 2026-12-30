using System.Text.RegularExpressions;

namespace VoxInk;

internal static class DictationText
{
    const string Han = @"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]";
    const string Western = @"[A-Za-z0-9\uE000]";
    const string Punctuation = "[，。！？；：、（）【】《》「」『』“”‘’…—]";
    const string Units = @"(?:[kKMGTPE]?i?B|[kKMGT]?bps|[kKMGT]?B/s|[kMGT]?Hz|" +
        @"[mµμnck]?m[²³]?|[mkµμ]?g|[nmµμ]?s|min|h|[mk]?L|ml|km/h|m/s|" +
        @"[mkM]?W(?:h)?|[mk]?V|[mµμ]?A(?:h)?|dB|fps|px|dpi|°[CF]|℃|℉)";
    static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["github"] = "GitHub", ["gitlab"] = "GitLab", ["iphone"] = "iPhone",
        ["ipad"] = "iPad", ["macbook"] = "MacBook", ["javascript"] = "JavaScript",
        ["typescript"] = "TypeScript", ["chatgpt"] = "ChatGPT", ["openai"] = "OpenAI",
        ["voxink"] = "VoxInk", ["youtube"] = "YouTube", ["linkedin"] = "LinkedIn"
    };

    // Mask literal spans before changing punctuation or casing. Include the sentinel
    // itself so that user input cannot interfere with restoration.
    static readonly Regex Literal = new(
        @"\uE000|`[^`\r\n]+`|\[[^\]\r\n]+\]\([^\s)]+\)|" +
        @"(?:https?://|www\.)[!-~]+(?<![.,;:!?])|[A-Za-z]:\\[!-~]+|" +
        @"(?<![A-Za-z0-9._%+-])[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}|" +
        @"(?<![A-Za-z0-9_.])[A-Za-z_][A-Za-z0-9_-]*(?:\.[A-Za-z0-9_-]+)+(?:/[!-~]*[A-Za-z0-9/])?|" +
        @"(?<![A-Za-z0-9_])[A-Za-z_][A-Za-z0-9_]*\([A-Za-z0-9_, ]*\)|C\+\+|C#|\.NET(?![A-Za-z0-9_])",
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
        string s = Literal.Replace(line, m => { saved.Enqueue(m.Value); return "\uE000"; });
        if (convertNumbers) s = ChineseNumbers.Convert(s);
        if (typography) s = ApplyTypography(s);
        return Regex.Replace(s, "\uE000", _ => saved.Dequeue());
    }

    static string ApplyTypography(string s)
    {
        s = Regex.Replace(s, "[０-９]", m => ((char)(m.Value[0] - '０' + '0')).ToString());
        s = Regex.Replace(s, @"(?<=\d)．(?=\d)", ".");
        s = Regex.Replace(s, @"(?<=[0-9])[ \u3000]*兆[ \u3000]*B(?![A-Za-z0-9_])", " MB");
        s = Regex.Replace(s, @"(?<=\d)[ \u3000]*[％%°‰]", m => m.Value[^1] == '％' ? "%" : m.Value[^1].ToString());
        s = Regex.Replace(s, @"(?<![A-Za-z0-9_])([0-9]+(?:\.[0-9]+)?) *(" + Units + @")(?![A-Za-z0-9_])", "$1 $2");
        if (Regex.IsMatch(s, Han))
        {
            s = Regex.Replace(s, @"[A-Za-z0-9_]+", m => Names.GetValueOrDefault(m.Value, m.Value));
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
