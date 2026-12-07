using MonsterRush.Application;
using NUnit.Framework;

namespace MonsterRush.Tests.EditMode
{
    public class PlayerNamesTests
    {
        [TestCase("  Ivan  ", "Ivan")]
        [TestCase("<b>Hi</b>", "bHi/b")]
        [TestCase("12345678901234567890", "1234567890123456")]
        [TestCase("Охотник 12", "Охотник 12")]
        public void Clean_NormalisesNames(string input, string expected) => Assert.AreEqual(expected, PlayerNames.Clean(input));

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("<>")]
        public void Clean_RejectsEmptyNames(string input) => Assert.IsNull(PlayerNames.Clean(input));

        [Test]
        public void Generate_IsLocalisedAndWithinLimits()
        {
            Loc.SetSilently(Language.English);
            string en = PlayerNames.Generate(4821 - 1000);
            Assert.AreEqual("Hunter 4821", en);
            Loc.SetSilently(Language.Russian);
            Assert.AreEqual("Охотник 4821", PlayerNames.Generate(4821 - 1000));
            Assert.LessOrEqual(PlayerNames.Generate(8999).Length, PlayerNames.MaxLength);
            Loc.SetSilently(Language.English);
        }
    }
}
