using System.Text.RegularExpressions;

namespace VoxInk;

internal static class SpokenMath
{
    // 一 and 两 may have been preserved by the prose rules. Resolve them only
    // inside a complete expression, never by replacing them across a sentence.
    const string Scalar = @"(?:[0-9]+(?:\.[0-9]+)?|[一两兩])";
    const string Variable = @"[A-Za-z](?![A-Za-z0-9_])";
    const string Base = "(?:" + Scalar + "|" + Variable + @"|π)";
    const string PowerBase = "(?:" + Base + @"|圆周率|圓周率|派)";
    const string Plain = "0123456789+-abcdefghijklmnoprstuvwxyzABDEGHIJKLMNOPRTUVW";
    internal const string Raised = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻ᵃᵇᶜᵈᵉᶠᵍʰⁱʲᵏˡᵐⁿᵒᵖʳˢᵗᵘᵛʷˣʸᶻᴬᴮᴰᴱᴳᴴᴵᴶᴷᴸᴹᴺᴼᴾᴿᵀᵁⱽᵂ";
    internal const string GroupedPower = @"\^\([A-Za-z0-9π.+*/×÷-]+\)";
    const string Atom = PowerBase + "(?:" + GroupedPower + "|[" + Raised + "]*)";
    const string Sign = @"(?:正[负負]|[负負]|±)";
    const string Root = @"(?:根[号號]|平方根|立方根|√|∛)";
    const string Prefix = "(?:" + Sign + " *(?:" + Root + " *)?|" + Root + " *)";
    const string Operand = "(?:-|" + Prefix + ")?" + Atom + "(?:/" + Scalar + ")?";
    const string Operator = @"(?:不等[于於]|大[于於]等[于於]|小[于於]等[于於]|大[于於]|小[于於]|等[于於]|加上?|[减減]去?|乘以?|除以)";
    static readonly Regex Fraction = new(@"(?<![0-9.])(" + Scalar + ") *分之 *(" + Scalar + ")");
    static readonly Regex Expression = new(
        @"(?<![A-Za-z0-9_.])" + Operand + "(?: *" + Operator + " *(?:" + Operand + "|多少|几|幾))+");
    static readonly Regex Tokens = new(Operator + "|" + Sign + "|" + Root + "|" + Atom);
    static readonly Regex Unary = new(Prefix + Base + "[²³]?");
    // A pause between the sign and a spoken power can be transcribed as a comma.
    const string ExponentTerm = @"(?:[负負+-] *)?" + PowerBase;
    const string Exponent = ExponentTerm + @"(?: *(?:[+−/÷×*-]|加上?|[减減]去?|乘以?|除以) *" + ExponentTerm + ")*";
    static readonly Regex Power = new(
        @"(?<![A-Za-z0-9_.])(?:(?<sign>正[负負]|±) *[，,]? *)?(?<base>" + PowerBase +
        @") *(?:的 *(?<exponent>" + Exponent + @") *次方|(?:的 *)?(?<power>平方根|立方根|平方|立方)" +
        @"(?!根|米|千米|厘米|毫米|公里|公尺|英尺))");

    public static string Format(string text)
    {
        text = Fraction.Replace(text, m => Digit(m.Groups[2].Value) + "/" + Digit(m.Groups[1].Value));
        text = Power.Replace(text, RenderPower);
        text = Expression.Replace(text, m => Render(m.Value));
        return Unary.Replace(text, m => Render(m.Value));
    }

    static string RenderPower(Match match)
    {
        string sign = match.Groups["sign"].Success ? "±" : "";
        string basis = Render(match.Groups["base"].Value);
        return sign + (match.Groups["power"].Value switch
        {
            "平方根" => "√" + basis,
            "立方根" => "∛" + basis,
            "平方" => basis + "²",
            "立方" => basis + "³",
            _ => basis + Superscript(Render(match.Groups["exponent"].Value))
        });
    }

    static string Superscript(string exponent)
    {
        string compact = exponent.Replace(" ", "").Replace('−', '-');
        if (compact.AsSpan(1).IndexOfAny("+-*/×÷") >= 0) return "^(" + compact + ")";
        var result = new char[compact.Length];
        for (int i = 0; i < compact.Length; i++)
        {
            int index = Plain.IndexOf(compact[i]);
            if (index < 0) return compact.Length == 1 ? "^" + compact : "^(" + exponent + ")";
            result[i] = Raised[index];
        }
        return new string(result);
    }

    static string Digit(string value) => value switch
    {
        "一" => "1", "两" or "兩" => "2", _ => value
    };

    static string Render(string expression) =>
        Tokens.Replace(expression.Replace(" ", ""), m => m.Value.Replace('於', '于') switch
        {
            "加" or "加上" => " + ",
            "减" or "減" or "减去" or "減去" => " - ",
            "乘" or "乘以" => " × ",
            "除以" => " ÷ ",
            "等于" => " = ",
            "不等于" => " ≠ ",
            "大于" => " > ",
            "小于" => " < ",
            "大于等于" => " ≥ ",
            "小于等于" => " ≤ ",
            "负" or "負" => "-",
            "正负" or "正負" => "±",
            "根号" or "根號" or "平方根" => "√",
            "立方根" => "∛",
            "圆周率" or "圓周率" or "派" => "π",
            _ => Digit(m.Value)
        });
}
