using System.Linq;
using EasyLadders.Core.Settings;
using Xunit;

namespace EasyLadders.Tests
{
    public class SettingsMigrationTests
    {
        /// <summary>Exactly what 0.1.0 wrote on first run (every key at its 0.1.0 default, no SettingsVersion).</summary>
        private const string Version010Defaults =
            "# Easy Ladders settings. Lines starting with # are comments.\n" +
            "Enabled: true\n" +
            "AutoClimb: true\n" +
            "AutoClimbDistance: 0.6\n" +
            "AutoClimbAngle: 35\n" +
            "InteractKeyEnabled: true\n" +
            "InteractKey: X\n" +
            "InteractDistance: 1.5\n" +
            "InputDrivenClimbing: true\n" +
            "ClassicKeys: false\n" +
            "RetriggerDelay: 0.5\n" +
            "DebugLog: false\n";

        [Fact]
        public void AVersion010FileGetsTheNewDefaultsForAutoClimbAndClassicKeys()
        {
            var parsed = SettingsFile.Parse(Version010Defaults);
            var outcome = SettingsMigration.Apply(parsed);
            Assert.True(outcome.Rewrite);
            Assert.False(parsed.Settings.AutoClimb);
            Assert.True(parsed.Settings.ClassicKeys);
            Assert.Empty(parsed.Warnings);
            Assert.Contains(outcome.Notes, n => n.StartsWith("AutoClimb true -> false"));
            Assert.Contains(outcome.Notes, n => n.StartsWith("ClassicKeys false -> true"));
            Assert.Contains(outcome.Notes, n => n.StartsWith("AutoClimbAngle"));
        }

        [Fact]
        public void AVersion010FileKeepsEverythingElse()
        {
            string custom = Version010Defaults.Replace("InteractKey: X", "InteractKey: T").Replace("DebugLog: false", "DebugLog: true")
                .Replace("AutoClimbDistance: 0.6", "AutoClimbDistance: 0.9");
            var parsed = SettingsFile.Parse(custom);
            SettingsMigration.Apply(parsed);
            Assert.Equal("T", parsed.Settings.InteractKey);
            Assert.True(parsed.Settings.DebugLog);
            Assert.Equal(0.9f, parsed.Settings.AutoClimbDistance);
        }

        [Fact]
        public void TheRewrittenFileIsCurrentAndMigratesNoMore()
        {
            var parsed = SettingsFile.Parse(Version010Defaults);
            SettingsMigration.Apply(parsed);
            var reread = SettingsFile.Parse(SettingsFile.Render(parsed.Settings));
            var again = SettingsMigration.Apply(reread);
            Assert.False(again.Rewrite);
            Assert.Empty(again.Notes);
            Assert.Equal(2, reread.Version);
            Assert.DoesNotContain("AutoClimbAngle", SettingsFile.Render(parsed.Settings));
        }

        [Fact]
        public void ACurrentFileKeepsDeliberateChoices()
        {
            var parsed = SettingsFile.Parse("SettingsVersion: 2\nAutoClimb: true\nClassicKeys: false");
            var outcome = SettingsMigration.Apply(parsed);
            Assert.False(outcome.Rewrite);
            Assert.True(parsed.Settings.AutoClimb);
            Assert.False(parsed.Settings.ClassicKeys);
        }

        [Fact]
        public void ANewerFileIsReadAsIsWithANote()
        {
            var parsed = SettingsFile.Parse("SettingsVersion: 7\nAutoClimb: true");
            var outcome = SettingsMigration.Apply(parsed);
            Assert.False(outcome.Rewrite);
            Assert.True(parsed.Settings.AutoClimb);
            Assert.Single(outcome.Notes);
        }

        [Fact]
        public void AnEmptyFileIsVersionOneAndIsRewrittenWithDefaults()
        {
            var parsed = SettingsFile.Parse("");
            var outcome = SettingsMigration.Apply(parsed);
            Assert.True(outcome.Rewrite);
            Assert.Empty(outcome.Notes);
            Assert.Equal(SettingsFile.Keys.ToList(), parsed.MissingKeys);
        }
    }
}
