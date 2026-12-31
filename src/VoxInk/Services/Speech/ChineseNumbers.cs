using System.Globalization;
using System.Text.RegularExpressions;

namespace VoxInk;

internal static partial class ChineseNumbers
{
    // Protect whole expressions, not the digit sequences within them.
    static readonly Regex Fixed = new(
        @"([一二两兩三四五六七八九零十百千万萬亿億]{0,16}[十百千万萬亿億][几幾](?!乎|率|何)[十百千万萬亿億]*|" +
        @"[几幾][十百千万萬亿億]+|" +
        @"前[两兩]天|" +
        @"(?<![0-9０-９零〇幺一二两兩三四五六七八九十百千万萬亿億点點])(?:一[两兩]|[两兩]三|三四|四五|五六|六七|七八|八九)(?=[个個天年次本件位人只张張岁歲米斤家小時时分秒])|" +
        @"三[·・]?八(?:[国國][际際])?(?:[妇婦]女[节節]|[线線]|[节節])|七[·・]?七事[变變]|" +
        @"九[·・]?一八事[变變]|五四(?:青年[节節]|[运運][动動])|六一(?:儿童|兒童)?[节節]|" +
        @"(?:星期|周|週|礼拜|禮拜)[一二三四五六日天]|五一(?:劳动节|勞動節|假期)|" +
        @"第[ \u3000]*[三3３][ \u3000]*方(?![程案向法式])|" +
        @"(?<![一二三四五六七八九十百千])[万萬]一|" +
        @"三[国國]|三[亚亞]|四[川季]|五[官金]|[两兩]岸|[两兩]者|一[时時]半[会會]|" +
        @"一[点點][点點]|十一[国國][庆慶][节節]?|五一[节節]|八一建[军軍][节節]|" +
        @"幺蛾子|幺[儿兒妹弟女叔舅]|老幺|十分(?=[好高重要美有清感喜满滿非认認困])|百分之|[千萬万]分之)");

    const string Digits = "零一二三四五六七八九";
    static readonly Regex ApproximateTens = new(
        @"(?<![A-Za-z0-9０-９.．:])(?<tens>[1-9１-９])[0０][ \u3000]*(?=[几幾](?!乎|率|何))");
    const string SpokenDigit = "[0-9０-９零〇幺一二三四五六七八九]";
    static readonly Regex DigitRun = new(SpokenDigit + @"(?:[ \u3000]*" + SpokenDigit + ")+");
    // ASR may already have emitted digits on either side of a spoken decimal point.
    // Replace only the separator so that precision and trailing zeros survive.
    static readonly Regex DecimalPoint = new(
        @"(?<=[0-9０-９])[ \u3000]*[点點][ \u3000]*(?=[0-9０-９])(?![0-9０-９]+[ \u3000]*分)");
    const string Integer = "[零〇一二两兩三四五六七八九十百千万萬亿億]+";
    static readonly Regex Number = new(
        @"(?<value>" + Integer +
        @"(?:[点點]" + Integer + @")*)(?<suffix> +[A-Z](?![A-Za-z]))?");
    // Only interpret 加 as a calling prefix at a phrase boundary or after a phone label.
    static readonly Regex MobilePrefix = new(
        @"(?<lead>(?:^|[，。！？：；、,;:「“（(]|(?:电话|電話|手机|手機|号码|號碼|拨打|撥打)是?)[ \u3000]*)" +
        @"(?:加号|加號|加|\+|＋)[ \u3000]*(?<number>[8８八][ \u3000]*[6６六][ \u3000]*[1１一幺]" +
        @"[ \u3000]*[3-9３-９三四五六七八九](?:[ \u3000]*" + SpokenDigit + @"){9})(?!" + SpokenDigit + ")");

    static string ConvertNumbers(string text)
    {
        text = ClockTime.Replace(text, m => FormatTime(text, m));
        text = MobilePrefix.Replace(text, m => m.Groups["lead"].Value + "+" + ReadDigits(m.Groups["number"].Value));
        text = ApproximateTens.Replace(text, m =>
        {
            int tens = (int)char.GetNumericValue(m.Groups["tens"].Value[0]);
            return tens == 1 ? "十" : Digits[tens] + "十";
        });
        text = Regex.Replace(text, @"(?<=[十百千万萬亿億])[ \u3000]+(?=[几幾](?!乎|率|何))", "");
        text = Regex.Replace(text, @"(?<=[\u4e00-\u9fff])[ \u3000]+(?=[二三四五六七八九]?十[几幾](?!乎|率|何))", "");
        var segments = Fixed.Split(text);
        // ASR may already have turned the numeral in a fixed phrase into a digit.
        for (int i = 1; i < segments.Length; i += 2)
            segments[i] = Regex.Replace(segments[i], @"[ \u3000]|[0-9０-９]", m =>
                char.IsDigit(m.Value[0]) ? Digits[(int)char.GetNumericValue(m.Value[0])].ToString() : "");
        for (int i = 0; i < segments.Length; i += 2)
        {
            // ASR may split one identifier across Arabic digits and spoken digits.
            string original = segments[i];
            string segment = DigitRun.Replace(original, m => JoinDigits(original, m));
            segment = Number.Replace(segment, m => Render(segment, m));
            segment = DecimalPoint.Replace(segment, ".");
            segments[i] = SpokenMath.Format(segment);
        }
        return string.Concat(segments);
    }

    static string JoinDigits(string text, Match match)
    {
        string run = match.Value;
        // Leave ordinary quantities and already formatted Arabic numbers alone.
        if (!run.Contains('幺'))
        {
            const string units = "十百千万萬亿億点點";
            int end = match.Index + match.Length;
            if ((match.Index > 0 && units.Contains(text[match.Index - 1])) ||
                (end < text.Length && units.Contains(text[end]))) return run;
            if (!char.IsDigit(run[0]) || !char.IsDigit(run[^1]) ||
                !run.Any(c => Digits.Contains(c) || c == '〇')) return run;
        }
        return ReadDigits(run);
    }

    static string ReadDigits(string run) =>
        string.Concat(run.Where(c => !char.IsWhiteSpace(c)).Select(c => c switch
        {
            '幺' => '1',
            '〇' => '0',
            >= '０' and <= '９' => (char)('0' + c - '０'),
            >= '0' and <= '9' => c,
            _ => (char)('0' + Digits.IndexOf(c))
        }));

    static string Render(string text, Match match)
    {
        string raw = match.Groups["value"].Value;
        int end = match.Index + match.Length;
        char next = end < text.Length ? text[end] : '\0';
        // Avoid converting ordinary words such as 一起 and 一直.
        if (raw.Length == 1 && raw[0] is '一' or '两' or '兩' && match.Length == 1 &&
            text.Length > 1 && !"个個只条條棵台张張本件块塊元岁歲年月日天时時分秒次米斤辆輛杯份套支枚颗顆位名家层層页頁".Contains(next)
            && !Regex.IsMatch(text[end..], @"^(?:小[时時]|公里|公斤)")
            && !(match.Index > 0 && text[match.Index - 1] == '第'))
            return match.Value;

        var parts = raw.Replace('〇', '零').Replace('两', '二').Replace('兩', '二')
            .Replace('萬', '万').Replace('億', '亿').Split('点', '點');
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            if (part.All(c => Digits.Contains(c)))
                parts[i] = string.Concat(part.Select(c => (char)('0' + Digits.IndexOf(c))));
            else if (TryQuantity(part, out long value))
                parts[i] = value.ToString(CultureInfo.InvariantCulture);
            else return match.Value;
        }
        string separator = parts.Length == 2 && next == '分' ? (raw.Contains('點') ? "點" : "点") : ".";
        return string.Join(separator, parts) + match.Groups["suffix"].Value.TrimStart();
    }

    // Accumulate groups below 10,000, then apply the 万 and 亿 multipliers.
    static bool TryQuantity(string text, out long value)
    {
        value = 0;
        int group = 0, digit = 0, previous = 10000;
        bool usedWan = false, usedYi = false;
        foreach (char c in text)
        {
            int d = Digits.IndexOf(c);
            if (d >= 0)
            {
                if (digit != 0) return false;
                digit = d;
                continue;
            }
            if (c is '亿' or '万')
            {
                if (group + digit == 0 || (c == '亿' ? usedYi : usedWan)) return false;
                if (c == '亿')
                {
                    value = (value + group + digit) * 100000000;
                    usedYi = true;
                    usedWan = false;
                }
                else
                {
                    value += (group + digit) * 10000L;
                    usedWan = true;
                }
                group = digit = 0;
                previous = 10000;
                continue;
            }
            int unit = c switch { '十' => 10, '百' => 100, _ => 1000 };
            if (unit >= previous || (digit == 0 && (unit != 10 || group != 0))) return false;
            group += Math.Max(1, digit) * unit;
            digit = 0;
            previous = unit;
        }
        // A final digit directly after a unit implies the next lower place (两千五 vs 两千零五).
        if (digit != 0 && text.Length >= 2)
            digit *= text[^2] switch
            {
                '百' => 10,
                '千' => 100,
                '万' => 1_000,
                '亿' => 10_000_000,
                _ => 1
            };
        value += group + digit;
        return true;
    }
}
