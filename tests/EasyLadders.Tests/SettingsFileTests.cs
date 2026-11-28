using System.Linq;
using EasyLadders.Core.Settings;
using Xunit;

namespace EasyLadders.Tests
{
    public class SettingsFileTests
    {
        [Fact]
        public void DefaultsMatchTheDocumentedValues()
        {
            var s = new LadderSettings();
            Assert.True(s.Enabled);
            Assert.True(s.AutoClimb);
            Assert.Equal(0.6f, s.AutoClimbDistance);
            Assert.Equal(35f, s.AutoClimbAngle);
            Assert.True(s.InteractKeyEnabled);
            Assert.Equal("X", s.InteractKey);
            Assert.Equal(1.5f, s.InteractDistance);
            Assert.True(s.InputDrivenClimbing);
            Assert.False(s.ClassicKeys);
            Assert.Equal(0.5f, s.RetriggerDelay);
            Assert.False(s.DebugLog);
        }

        [Fact]
        public void RenderedDefaultsParseBackCleanly()
        {
            var result = SettingsFile.Parse(SettingsFile.Render(new LadderSettings()));
            Assert.Empty(result.Warnings);
            Assert.Empty(result.MissingKeys);
            AssertSame(new LadderSettings(), result.Settings);
        }

        [Fact]
        public void RenderedNonDefaultsRoundTrip()
        {
            var s = new LadderSettings
            {
                Enabled = false,
                AutoClimb = false,
                AutoClimbDistance = 0.8f,
                AutoClimbAngle = 50f,
                InteractKeyEnabled = false,
                InteractKey = "Mouse3",
                InteractDistance = 2.25f,
                InputDrivenClimbing = false,
                ClassicKeys = true,
                RetriggerDelay = 1.5f,
                DebugLog = true,
            };
            var result = SettingsFile.Parse(SettingsFile.Render(s));
            Assert.Empty(result.Warnings);
            AssertSame(s, result.Settings);
        }

        [Fact]
        public void RenderCommentsEveryKeyWithItsDefault()
        {
            string text = SettingsFile.Render(new LadderSettings());
            foreach (string key in SettingsFile.Keys)
                Assert.Contains("\n" + key + ": ", text);
            Assert.Contains("(default 0.6)", text);
            Assert.Contains("Range 0.2 to 1.5", text);
            Assert.Contains("InteractKey: X", text);
            Assert.All(text.Split('\n').Where(l => l.Length > 0), l => Assert.True(l.StartsWith("#") || l.Contains(": ")));
        }

        [Fact]
        public void EmptyTextGivesDefaultsAndListsEveryKeyAsMissing()
        {
            var result = SettingsFile.Parse("");
            Assert.Empty(result.Warnings);
            Assert.Equal(SettingsFile.Keys.ToList(), result.MissingKeys);
            AssertSame(new LadderSettings(), result.Settings);
        }

        [Fact]
        public void NullTextGivesDefaults()
        {
            AssertSame(new LadderSettings(), SettingsFile.Parse(null).Settings);
        }

        [Fact]
        public void KeysAreCaseInsensitiveAndEqualsWorks()
        {
            var result = SettingsFile.Parse("autoclimb = false\nINTERACTDISTANCE=2\r\n");
            Assert.Empty(result.Warnings);
            Assert.False(result.Settings.AutoClimb);
            Assert.Equal(2f, result.Settings.InteractDistance);
        }

        [Theory]
        [InlineData("classic_keys: true")]
        [InlineData("ClassicKeys: true")]
        [InlineData("CLASSIC-KEYS = yes")]
        public void ClassicKeysAcceptsSnakeCase(string line)
        {
            var result = SettingsFile.Parse(line);
            Assert.Empty(result.Warnings);
            Assert.True(result.Settings.ClassicKeys);
        }

        [Fact]
        public void CommentsAndBlankLinesAreIgnored()
        {
            var result = SettingsFile.Parse("# heading\n\n   \nAutoClimbAngle: 40 # trailing comment\n");
            Assert.Empty(result.Warnings);
            Assert.Equal(40f, result.Settings.AutoClimbAngle);
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("Yes", true)]
        [InlineData("on", true)]
        [InlineData("1", true)]
        [InlineData("FALSE", false)]
        [InlineData("no", false)]
        [InlineData("Off", false)]
        [InlineData("0", false)]
        public void BoolSpellings(string raw, bool expected)
        {
            var result = SettingsFile.Parse("DebugLog: " + raw);
            Assert.Empty(result.Warnings);
            Assert.Equal(expected, result.Settings.DebugLog);
        }

        [Fact]
        public void BadBoolKeepsTheDefaultWithAWarning()
        {
            var result = SettingsFile.Parse("AutoClimb: maybe");
            Assert.True(result.Settings.AutoClimb);
            Assert.Single(result.Warnings);
            Assert.Contains("AutoClimb", result.Warnings[0]);
        }

        [Fact]
        public void CommaDecimalSeparatorIsAccepted()
        {
            var result = SettingsFile.Parse("AutoClimbDistance: 0,75");
            Assert.Empty(result.Warnings);
            Assert.Equal(0.75f, result.Settings.AutoClimbDistance);
        }

        [Fact]
        public void BadNumberKeepsTheDefaultWithAWarning()
        {
            var result = SettingsFile.Parse("InteractDistance: far");
            Assert.Equal(1.5f, result.Settings.InteractDistance);
            Assert.Single(result.Warnings);
        }

        [Theory]
        [InlineData("AutoClimbDistance", "0.05", 0.2f)]
        [InlineData("AutoClimbDistance", "9", 1.5f)]
        [InlineData("AutoClimbAngle", "0", 5f)]
        [InlineData("AutoClimbAngle", "180", 90f)]
        [InlineData("InteractDistance", "0.1", 0.5f)]
        [InlineData("InteractDistance", "10", 3f)]
        [InlineData("RetriggerDelay", "-1", 0f)]
        [InlineData("RetriggerDelay", "60", 5f)]
        public void OutOfRangeNumbersAreClampedWithAWarning(string key, string raw, float expected)
        {
            var result = SettingsFile.Parse(key + ": " + raw);
            Assert.Single(result.Warnings);
            Assert.Contains(key, result.Warnings[0]);
            Assert.Equal(expected, Get(result.Settings, key));
        }

        [Theory]
        [InlineData("AutoClimbDistance", "0.2")]
        [InlineData("AutoClimbDistance", "1.5")]
        [InlineData("RetriggerDelay", "0")]
        public void RangeBoundsAreInclusive(string key, string raw)
        {
            Assert.Empty(SettingsFile.Parse(key + ": " + raw).Warnings);
        }

        [Fact]
        public void NaNAndInfinityAreRejected()
        {
            Assert.Single(SettingsFile.Parse("AutoClimbAngle: NaN").Warnings);
            Assert.Single(SettingsFile.Parse("AutoClimbAngle: Infinity").Warnings);
            Assert.Equal(35f, SettingsFile.Parse("AutoClimbAngle: NaN").Settings.AutoClimbAngle);
        }

        [Theory]
        [InlineData("T", "T")]
        [InlineData("mouse3", "mouse3")]
        [InlineData("None", "None")]
        [InlineData("Alpha1", "Alpha1")]
        public void InteractKeyTakesKeyCodeLikeNames(string raw, string expected)
        {
            var result = SettingsFile.Parse("InteractKey: " + raw);
            Assert.Empty(result.Warnings);
            Assert.Equal(expected, result.Settings.InteractKey);
        }

        [Theory]
        [InlineData("Left Shift")]
        [InlineData("")]
        [InlineData("E!")]
        public void InteractKeyRejectsNonNames(string raw)
        {
            var result = SettingsFile.Parse("InteractKey: " + raw);
            Assert.Single(result.Warnings);
            Assert.Equal("X", result.Settings.InteractKey);
        }

        [Fact]
        public void UnknownKeysWarnAndAreIgnored()
        {
            var result = SettingsFile.Parse("WarpSpeed: 9\nAutoClimb: false");
            Assert.Single(result.Warnings);
            Assert.Contains("WarpSpeed", result.Warnings[0]);
            Assert.False(result.Settings.AutoClimb);
        }

        [Fact]
        public void LinesWithoutSeparatorWarn()
        {
            var result = SettingsFile.Parse("just some text");
            Assert.Single(result.Warnings);
            Assert.Contains("line 1", result.Warnings[0]);
        }

        [Fact]
        public void DuplicateKeysWarnAndTheLastWins()
        {
            var result = SettingsFile.Parse("AutoClimbAngle: 20\nAutoClimbAngle: 30");
            Assert.Single(result.Warnings);
            Assert.Equal(30f, result.Settings.AutoClimbAngle);
        }

        [Fact]
        public void MissingKeysAreListedAndDefaulted()
        {
            var result = SettingsFile.Parse("Enabled: true\nAutoClimb: true");
            Assert.DoesNotContain("Enabled", result.MissingKeys);
            Assert.Contains("InteractKey", result.MissingKeys);
            Assert.Equal(SettingsFile.Keys.Count() - 2, result.MissingKeys.Count);
        }

        [Fact]
        public void CloneIsIndependent()
        {
            var a = new LadderSettings();
            var b = a.Clone();
            b.AutoClimbAngle = 10f;
            Assert.Equal(35f, a.AutoClimbAngle);
        }

        private static float Get(LadderSettings s, string key)
        {
            switch (key)
            {
                case "AutoClimbDistance": return s.AutoClimbDistance;
                case "AutoClimbAngle": return s.AutoClimbAngle;
                case "InteractDistance": return s.InteractDistance;
                case "RetriggerDelay": return s.RetriggerDelay;
                default: throw new System.ArgumentException(key);
            }
        }

        private static void AssertSame(LadderSettings expected, LadderSettings actual)
        {
            Assert.Equal(expected.Enabled, actual.Enabled);
            Assert.Equal(expected.AutoClimb, actual.AutoClimb);
            Assert.Equal(expected.AutoClimbDistance, actual.AutoClimbDistance);
            Assert.Equal(expected.AutoClimbAngle, actual.AutoClimbAngle);
            Assert.Equal(expected.InteractKeyEnabled, actual.InteractKeyEnabled);
            Assert.Equal(expected.InteractKey, actual.InteractKey);
            Assert.Equal(expected.InteractDistance, actual.InteractDistance);
            Assert.Equal(expected.InputDrivenClimbing, actual.InputDrivenClimbing);
            Assert.Equal(expected.ClassicKeys, actual.ClassicKeys);
            Assert.Equal(expected.RetriggerDelay, actual.RetriggerDelay);
            Assert.Equal(expected.DebugLog, actual.DebugLog);
        }
    }
}
