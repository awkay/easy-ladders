using System.Collections.Generic;

namespace EasyLadders.Core.Settings
{
	/// <summary>
	/// Brings a parsed settings file up to <see cref="LadderSettings.CurrentVersion"/>.
	///
	/// Version 1 (0.1.0, no SettingsVersion key) wrote every key with the 0.1.0 defaults, so its AutoClimb: true and
	/// ClassicKeys: false cannot be told apart from a deliberate choice. 0.2.0 changed both defaults (look-and-press
	/// is the main way to start, W/S are world up/down), so a version 1 file gets the new values for those two keys;
	/// every other value in it is kept. Keys 0.2.0 no longer uses (AutoClimbAngle) are dropped. The game side then
	/// rewrites the file, which records SettingsVersion 2, so this happens once.
	/// </summary>
	public static class SettingsMigration
	{
		public sealed class Outcome
		{
			/// <summary>The file should be rewritten (after keeping a backup of the old one).</summary>
			public bool Rewrite;

			public readonly List<string> Notes = new List<string>();
		}

		public static Outcome Apply(SettingsParseResult parsed)
		{
			var outcome = new Outcome();
			LadderSettings s = parsed.Settings;
			if (parsed.Version < 2)
			{
				var defaults = new LadderSettings();
				if (s.AutoClimb != defaults.AutoClimb)
					outcome.Notes.Add("AutoClimb " + Show(s.AutoClimb) + " -> " + Show(defaults.AutoClimb) + " (look at a ladder and press the interact key instead; set AutoClimb: true to walk in again)");
				if (s.ClassicKeys != defaults.ClassicKeys)
					outcome.Notes.Add("ClassicKeys " + Show(s.ClassicKeys) + " -> " + Show(defaults.ClassicKeys) + " (W climbs up, S climbs down)");
				s.AutoClimb = defaults.AutoClimb;
				s.ClassicKeys = defaults.ClassicKeys;
				foreach (string retired in parsed.RetiredKeys)
					outcome.Notes.Add(retired + " is no longer used and was removed");
				outcome.Rewrite = true;
			}
			else if (parsed.Version > LadderSettings.CurrentVersion)
			{
				outcome.Notes.Add("SettingsVersion " + parsed.Version + " is newer than this mod (" + LadderSettings.CurrentVersion + "); unknown keys are ignored");
			}
			else if (parsed.RetiredKeys.Count != 0)
			{
				foreach (string retired in parsed.RetiredKeys)
					outcome.Notes.Add(retired + " is no longer used; ignored");
			}
			return outcome;
		}

		private static string Show(bool v)
		{
			return v ? "true" : "false";
		}
	}
}
