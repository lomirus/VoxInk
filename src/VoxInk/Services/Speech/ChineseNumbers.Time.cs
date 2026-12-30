using System.Globalization;
using System.Text.RegularExpressions;

namespace VoxInk;

internal static partial class ChineseNumbers
{
    const string ClockDigits = "0-9０-９零〇一二两兩三四五六七八九十";
    const string ClockPart = "[" + ClockDigits + "]{1,3}";
    static readonly Regex ClockTime = new(
        @"(?:(?<weekday>(?:星期|周|週|礼拜|禮拜)[一二三四五六日天])|(?<![" + ClockDigits + @".．:]))" +
        @"(?<hour>" + ClockPart + @") *[点點时時]" +
        @"(?: *(?<special>半|整|[钟鐘]整?|[一三13]刻)| *(?<minute>" + ClockPart + @")" +
        @"(?: *(?<unit>分)(?: *(?<second>" + ClockPart + @") *秒)?|(?! *[" + ClockDigits + @"点點]))" +
        @"|(?! *[" + ClockDigits + @"点點]))");
    static readonly Regex TimeContext = new(
        @"(?:凌晨|清晨|早上|早晨|上午|中午|下午|傍晚|晚上|夜里|夜裡|今晚|明早|今天|明天|昨天|每天|半夜|午夜|现在|現在|北京时间|北京時間) *$");

    static int ClockValue(string part)
    {
        part = part.Replace('两', '二').Replace('兩', '二');
        if (part.Contains('十'))
            return TryQuantity(part, out long n) ? (int)n : -1;
        return int.Parse(ReadDigits(part), CultureInfo.InvariantCulture);
    }

    static string FormatTime(string text, Match match)
    {
        int end = match.Index + match.Length;
        string rest = text[end..].TrimStart();
        string minuteText = match.Groups["minute"].Value;
        string special = match.Groups["special"].Value;
        bool hasUnit = match.Groups["unit"].Success;
        // Without a time cue, 二十七 means minutes but 二七 and 27 are decimals.
        if (!hasUnit && special.Length == 0 && !minuteText.Contains('十'))
        {
            bool context = match.Groups["weekday"].Success || TimeContext.IsMatch(text[..match.Index]) ||
                Regex.IsMatch(rest, @"^(?:开会|開會|出发|出發|起床|上班|下班|见面|見面|准时|準時)");
            bool wholeHour = minuteText.Length == 0 && (match.Index == 0 || context) &&
                (rest.Length == 0 || "。！？!?，,、；;".Contains(rest[0]));
            if (!context && !wholeHour) return match.Value;
        }
        if (hasUnit && Regex.IsMatch(rest, @"^(?:钟|鐘|之)")) return match.Value;
        int hour = ClockValue(match.Groups["hour"].Value);
        int minute = special switch
        {
            "半" => 30, "一刻" or "1刻" => 15, "三刻" or "3刻" => 45,
            _ => minuteText.Length == 0 ? 0 : ClockValue(minuteText)
        };
        bool withSeconds = match.Groups["second"].Success;
        int second = withSeconds ? ClockValue(match.Groups["second"].Value) : 0;
        if (hour is < 0 or > 23 || minute is < 0 or > 59 || second is < 0 or > 59)
            return match.Value;
        return match.Groups["weekday"].Value + FormattableString.Invariant($"{hour}:{minute:00}") +
            (withSeconds ? FormattableString.Invariant($":{second:00}") : "");
    }
}
