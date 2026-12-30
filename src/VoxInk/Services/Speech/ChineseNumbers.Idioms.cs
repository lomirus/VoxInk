using System.Text;

namespace VoxInk;

internal static partial class ChineseNumbers
{
    static readonly Dictionary<string, string> Idioms = LoadIdioms();

    static Dictionary<string, string> LoadIdioms()
    {
        var words = new Dictionary<string, string>(StringComparer.Ordinal);
        LoadExpressions(words, "VoxInk.NumericIdioms.txt");
        LoadExpressions(words, "VoxInk.NumericPhrases.txt");
        return words;
    }

    static void LoadExpressions(Dictionary<string, string> words, string resource)
    {
        using var reader = new StreamReader(typeof(ChineseNumbers).Assembly
            .GetManifestResourceStream(resource)!);
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#')) continue;
            foreach (var word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                words[word] = word;
                // ASR may render 两 as 2, as in 一举2得.
                words.TryAdd(word.Replace('两', '二').Replace('兩', '二'), word);
            }
        }
    }

    static bool IsHan(char c) => c is >= '\u4e00' and <= '\u9fff';
    static bool IsSpace(char c) => c is ' ' or '\u3000';

    // Keep idioms out of the clock, quantity and math parsers, including 一点一滴.
    public static string Convert(string text)
    {
        StringBuilder? result = null;
        int start = 0;
        Span<char> key = stackalloc char[4];
        var words = Idioms.GetAlternateLookup<ReadOnlySpan<char>>();
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsDigit(text[i]) && i > 0 &&
                (char.IsAsciiLetter(text[i - 1]) || text[i - 1] is '.' or '．' or '_' || char.IsDigit(text[i - 1])))
                continue;
            int end = i;
            if (!ReadIdiom(text, ref end, key) || !words.TryGetValue(key, out var word)) continue;

            result ??= new StringBuilder(text.Length);
            int left = i;
            while (left > start && IsSpace(text[left - 1])) left--;
            if (left == 0 || !IsHan(text[left - 1])) left = i;
            if (left > start) result.Append(ConvertNumbers(text[start..left]));
            result.Append(word);
            int right = end;
            while (right < text.Length && IsSpace(text[right])) right++;
            start = right < text.Length && IsHan(text[right]) ? right : end;
            i = start - 1;
        }
        if (result is null) return ConvertNumbers(text);
        if (start < text.Length) result.Append(ConvertNumbers(text[start..]));
        return result.ToString();
    }

    static bool ReadIdiom(string text, ref int pos, Span<char> key)
    {
        for (int j = 0; j < key.Length; j++)
        {
            if (j > 0)
                while (pos < text.Length && IsSpace(text[pos])) pos++;
            if (pos == text.Length) return false;
            char c = text[pos++];
            if (IsHan(c)) { key[j] = c; continue; }
            if (!char.IsDigit(c)) return false;
            // Consume the whole token so 13 cannot match 三 and 3.5 cannot match 五.
            int value = (int)char.GetNumericValue(c);
            while (pos < text.Length && char.IsDigit(text[pos]))
            {
                if (value == 0 || value > 1000) return false;
                value = value * 10 + (int)char.GetNumericValue(text[pos++]);
            }
            key[j] = value switch
            {
                < 10 => Digits[value], 10 => '十', 100 => '百', 1000 => '千', 10000 => '万', _ => '\0'
            };
            if (key[j] == '\0') return false;
        }
        return !char.IsDigit(text[pos - 1]) || pos == text.Length ||
            !(char.IsAsciiLetter(text[pos]) || text[pos] == '_' ||
              (text[pos] is '.' or '．' && pos + 1 < text.Length && char.IsDigit(text[pos + 1])));
    }
}
