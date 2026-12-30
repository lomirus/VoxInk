using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace VoxInk;

[TestClass]
public sealed class LocalizationTests
{
    [TestMethod]
    public void LanguageFallbackAndOverrides()
    {
        var chinese = CultureInfo.GetCultureInfo("zh-CN");
        var other = CultureInfo.GetCultureInfo("fr-FR");
        Assert.AreEqual("zh-Hans", DisplayLanguage.Resolve(LanguageChoice.System, chinese).Name);
        Assert.AreEqual("en", DisplayLanguage.Resolve(LanguageChoice.System, other).Name);
        Assert.AreEqual("en", DisplayLanguage.Resolve(LanguageChoice.English, chinese).Name);
        Assert.AreEqual("zh-Hans", DisplayLanguage.Resolve(LanguageChoice.SimplifiedChinese, other).Name);
    }

    [TestMethod]
    public void PreferenceRoundTrip()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "language.txt");
            Assert.AreEqual(LanguageChoice.System, DisplayLanguage.Read(path));
            foreach (var choice in Enum.GetValues<LanguageChoice>())
            {
                DisplayLanguage.Save(choice, path);
                Assert.AreEqual(choice, DisplayLanguage.Read(path));
            }
            File.WriteAllText(path, "unknown");
            Assert.AreEqual(LanguageChoice.System, DisplayLanguage.Read(path));
        }
        finally { directory.Delete(true); }
    }

    [TestMethod]
    public void BothLanguagesHaveMatchingKeysAndPlaceholders()
    {
        static Dictionary<string, string> Read(CultureInfo culture) =>
            Strings.ResourceManager.GetResourceSet(culture, true, false)!
                .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
        static string[] Arguments(string text) =>
            Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Order().ToArray();

        var english = Read(CultureInfo.InvariantCulture);
        var chinese = Read(CultureInfo.GetCultureInfo("zh-Hans"));
        CollectionAssert.AreEquivalent(english.Keys.ToArray(), chinese.Keys.ToArray());
        foreach (var (key, value) in english)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(chinese[key]), key);
            CollectionAssert.AreEqual(Arguments(value), Arguments(chinese[key]), key);
        }
    }
}
