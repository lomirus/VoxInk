global using VoxInk.Localization;
using System.Globalization;

namespace VoxInk.Localization;

internal enum LanguageChoice { System, English, SimplifiedChinese }

internal static class DisplayLanguage
{
    private static readonly string[] Tags = ["system", "en", "zh-Hans"];
    private static string Config => Path.Combine(Assets.Root, "language.txt");
    public static LanguageChoice Choice { get; private set; }
    public static string Tag => Strings.Culture.Name;

    internal static CultureInfo Resolve(LanguageChoice choice, CultureInfo system)
    {
        var chinese = choice == LanguageChoice.SimplifiedChinese ||
            (choice == LanguageChoice.System && system.TwoLetterISOLanguageName == "zh");
        return CultureInfo.GetCultureInfo(chinese ? "zh-Hans" : "en");
    }

    internal static LanguageChoice Read(string path)
    {
        try
        {
            var index = Array.IndexOf(Tags, File.ReadAllText(path).Trim());
            return index < 0 ? LanguageChoice.System : (LanguageChoice)index;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return LanguageChoice.System;
        }
    }

    public static void Initialize(bool preview)
    {
        var choice = Read(Config);
        if (preview)
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("--en")) choice = LanguageChoice.English;
            if (args.Contains("--zh")) choice = LanguageChoice.SimplifiedChinese;
        }
        Apply(choice);
    }

    public static void Apply(LanguageChoice choice)
    {
        Choice = choice;
        Strings.Culture = Resolve(choice, CultureInfo.CurrentUICulture);
    }

    internal static void Save(LanguageChoice choice, string? path = null)
    {
        path ??= Config;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", Tags[(int)choice]);
        File.Move(path + ".tmp", path, true);
    }
}
