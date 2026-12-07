using System.Text.RegularExpressions;
using MonsterRush.Application;
using NUnit.Framework;

namespace MonsterRush.Tests.EditMode
{
    public class LocalizationTests
    {
        [Test]
        public void EveryKey_HasBothLanguages()
        {
            foreach (var pair in Strings.Table)
            {
                Assert.AreEqual(2, pair.Value.Length, pair.Key);
                Assert.IsNotEmpty(pair.Value[0], pair.Key + " (en)");
                Assert.IsNotEmpty(pair.Value[1], pair.Key + " (ru)");
            }
        }

        [Test]
        public void Translations_UseTheSamePlaceholders()
        {
            foreach (var pair in Strings.Table)
            {
                Assert.AreEqual(Placeholders(pair.Value[0]), Placeholders(pair.Value[1]), pair.Key);
            }
        }

        [Test]
        public void RussianTranslations_ContainCyrillic()
        {
            foreach (var pair in Strings.Table)
            {
                if (pair.Key == "common.ok")
                {
                    continue;
                }

                Assert.IsTrue(Regex.IsMatch(pair.Value[1], "[Ѐ-ӿ]"), pair.Key);
            }
        }

        [Test]
        public void MissingKey_ReturnsTheKey()
        {
            Assert.AreEqual("no.such.key", Loc.T("no.such.key"));
        }

        [TestCase("ru", Language.Russian)]
        [TestCase("uz", Language.Russian)]
        [TestCase("kk", Language.Russian)]
        [TestCase("en", Language.English)]
        [TestCase("de", Language.English)]
        [TestCase("", Language.English)]
        [TestCase(null, Language.English)]
        public void DetectDefault_PicksRussianForCis(string code, Language expected)
        {
            Assert.AreEqual(expected, Loc.DetectDefault(code));
        }

        [Test]
        public void Set_RaisesChangedOnce_AndSwitchesText()
        {
            Language previous = Loc.Current;
            int calls = 0;
            void Handler() => calls++;
            Loc.Changed += Handler;
            try
            {
                Loc.Set(Language.English);
                Loc.Set(Language.Russian);
                Loc.Set(Language.Russian);
                Assert.AreEqual(1, calls);
                Assert.AreEqual("НАСТРОЙКИ", Loc.T("menu.settings"));
                Loc.Set(Language.English);
                Assert.AreEqual("SETTINGS", Loc.T("menu.settings"));
            }
            finally
            {
                Loc.Changed -= Handler;
                Loc.SetSilently(previous);
            }
        }

        private static string Placeholders(string text)
        {
            var matches = Regex.Matches(text, @"\{\d+\}");
            var list = new System.Collections.Generic.List<string>();
            foreach (Match match in matches)
            {
                list.Add(match.Value);
            }

            list.Sort();
            return string.Join(",", list);
        }
    }
}
