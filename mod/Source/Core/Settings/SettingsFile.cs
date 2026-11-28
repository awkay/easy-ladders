using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace EasyLadders.Core.Settings
{
	/// <summary>Result of parsing a settings file: the settings to use plus anything worth telling the player.</summary>
	public sealed class SettingsParseResult
	{
		public LadderSettings Settings;

		/// <summary>Unknown keys, unreadable values and clamped values, one line each.</summary>
		public readonly List<string> Warnings = new List<string>();

		/// <summary>Known keys the file does not set (their defaults are used).</summary>
		public readonly List<string> MissingKeys = new List<string>();

		/// <summary>Keys from older versions that are no longer used (ignored without a warning).</summary>
		public readonly List<string> RetiredKeys = new List<string>();

		/// <summary>The file's SettingsVersion; 1 when the key is missing (files written by 0.1.0).</summary>
		public int Version = 1;
	}

	/// <summary>
	/// The plain-text settings file: one "Key: value" per line, '#' starts a comment, keys are case-insensitive,
	/// "Key = value" is accepted too. Bad or out-of-range values never fail the load: they fall back to the
	/// default or are clamped, with a warning.
	/// </summary>
	public static class SettingsFile
	{
		private delegate bool Apply(LadderSettings target, string raw, SettingsParseResult result, string key);

		private delegate string Show(LadderSettings source);

		private sealed class Entry
		{
			public string Key;
			public string Comment;
			public Apply Parse;
			public Show Render;
		}

		private static readonly List<Entry> Entries = new List<Entry>
		{
			BoolEntry("Enabled", "Master switch. false = the game behaves exactly as without the mod.",
				s => s.Enabled, (s, v) => s.Enabled = v),
			BoolEntry("InteractKeyEnabled", "Look at a ladder and press the interact key to climb it. Look up (or ahead) for a ladder going up, down for one going down.",
				s => s.InteractKeyEnabled, (s, v) => s.InteractKeyEnabled = v),
			new Entry
			{
				Key = "InteractKey",
				Comment = "Unity KeyCode name, e.g. X, T, Mouse3, F (None = no key). Default X: E is the game's own Select key.",
				Parse = ParseKey,
				Render = s => s.InteractKey,
			},
			FloatEntry("InteractDistance", "Metres from you to the ladder's start point (foot or top) within which the interact key works.",
				LadderSettings.MinInteractDistance, LadderSettings.MaxInteractDistance, s => s.InteractDistance, (s, v) => s.InteractDistance = v),
			FloatEntry("MaxGazeAngle", "Degrees: how far off the ladder your view may point and still pick it.",
				LadderSettings.MinMaxGazeAngle, LadderSettings.MaxMaxGazeAngle, s => s.MaxGazeAngle, (s, v) => s.MaxGazeAngle = v),
			FloatEntry("DownGazePitch", "Degrees below the horizontal from which your view picks ladders going down; less than that picks ladders going up.",
				LadderSettings.MinDownGazePitch, LadderSettings.MaxDownGazePitch, s => s.DownGazePitch, (s, v) => s.DownGazePitch = v),
			BoolEntry("InputDrivenClimbing", "On a ladder, forward climbs on and back climbs back, wherever the camera looks; no key = stop.",
				s => s.InputDrivenClimbing, (s, v) => s.InputDrivenClimbing = v),
			BoolEntry("ClassicKeys", "true: the game's mapping on a ladder, forward = up and back = down. false: forward continues the way you got on (down a ladder you started at the top), back returns.",
				s => s.ClassicKeys, (s, v) => s.ClassicKeys = v),
			BoolEntry("AutoClimb", "Opt-in: walking into a ladder you look at (holding forward) also starts the climb. With ClassicKeys only ladders going up start this way.",
				s => s.AutoClimb, (s, v) => s.AutoClimb = v),
			FloatEntry("AutoClimbDistance", "Metres from the ladder's start point at which walking into it starts the climb.",
				LadderSettings.MinAutoClimbDistance, LadderSettings.MaxAutoClimbDistance, s => s.AutoClimbDistance, (s, v) => s.AutoClimbDistance = v),
			FloatEntry("RetriggerDelay", "Seconds after getting off a ladder before walking into a ladder starts another climb.",
				LadderSettings.MinRetriggerDelay, LadderSettings.MaxRetriggerDelay, s => s.RetriggerDelay, (s, v) => s.RetriggerDelay = v),
			BoolEntry("DebugLog", "Extra lines in output_log.txt for tuning (ladder positions, why a ladder did not start).",
				s => s.DebugLog, (s, v) => s.DebugLog = v),
		};

		/// <summary>Keys an older version wrote that this version ignores.</summary>
		private static readonly string[] Retired = { "AutoClimbAngle", "ForwardAlwaysClimbsUp" };

		private const string VersionKey = "SettingsVersion";

		/// <summary>Names of every key the file understands, in file order.</summary>
		public static IEnumerable<string> Keys
		{
			get
			{
				foreach (Entry e in Entries)
					yield return e.Key;
			}
		}

		public static SettingsParseResult Parse(string text)
		{
			var result = new SettingsParseResult { Settings = new LadderSettings() };
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			string[] lines = (text ?? string.Empty).Split('\n');
			for (int i = 0; i < lines.Length; i++)
			{
				string line = StripComment(lines[i]).Trim();
				if (line.Length == 0)
					continue;
				int sep = SeparatorIndex(line);
				if (sep <= 0)
				{
					result.Warnings.Add("line " + (i + 1) + ": expected \"Key: value\", got \"" + line + "\"");
					continue;
				}
				string key = line.Substring(0, sep).Trim();
				string value = line.Substring(sep + 1).Trim();
				if (Same(key, VersionKey))
				{
					int version;
					if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out version) && version >= 1)
						result.Version = version;
					else
						result.Warnings.Add("line " + (i + 1) + ": " + VersionKey + " \"" + value + "\" is not a version number");
					continue;
				}
				if (IsRetired(key))
				{
					result.RetiredKeys.Add(key);
					continue;
				}
				Entry entry = Find(key);
				if (entry == null)
				{
					result.Warnings.Add("line " + (i + 1) + ": unknown setting \"" + key + "\" ignored");
					continue;
				}
				if (!seen.Add(entry.Key))
					result.Warnings.Add("line " + (i + 1) + ": " + entry.Key + " is set more than once; the last value wins");
				entry.Parse(result.Settings, value, result, entry.Key);
			}
			foreach (Entry e in Entries)
				if (!seen.Contains(e.Key))
					result.MissingKeys.Add(e.Key);
			return result;
		}

		/// <summary>The full file for these settings, with a comment above every key.</summary>
		public static string Render(LadderSettings settings)
		{
			var sb = new StringBuilder();
			sb.Append("# Easy Ladders settings. Lines starting with # are comments.\n");
			sb.Append("# Edit and save while the game runs: changes are picked up within a few seconds.\n");
			sb.Append("# Delete this file to get the defaults back.\n");
			sb.Append("\n# File layout version; the mod updates older files itself. Do not edit.\n");
			sb.Append(VersionKey).Append(": ").Append(LadderSettings.CurrentVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
			foreach (Entry e in Entries)
			{
				sb.Append('\n');
				sb.Append("# ").Append(e.Comment).Append('\n');
				sb.Append(e.Key).Append(": ").Append(e.Render(settings)).Append('\n');
			}
			return sb.ToString();
		}

		/// <summary>Parses "true/false/yes/no/on/off/1/0", case-insensitive.</summary>
		public static bool TryParseBool(string raw, out bool value)
		{
			switch ((raw ?? string.Empty).Trim().ToLowerInvariant())
			{
				case "true":
				case "yes":
				case "on":
				case "1":
					value = true;
					return true;
				case "false":
				case "no":
				case "off":
				case "0":
					value = false;
					return true;
				default:
					value = false;
					return false;
			}
		}

		/// <summary>Parses a number with '.' or (when there is no '.') ',' as the decimal separator.</summary>
		public static bool TryParseFloat(string raw, out float value)
		{
			string s = (raw ?? string.Empty).Trim();
			if (s.IndexOf('.') < 0)
				s = s.Replace(',', '.');
			return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
		}

		private static Entry BoolEntry(string key, string comment, Func<LadderSettings, bool> get, Action<LadderSettings, bool> set)
		{
			return new Entry
			{
				Key = key,
				Comment = comment + " (default " + (get(new LadderSettings()) ? "true" : "false") + ")",
				Parse = (s, raw, result, k) =>
				{
					bool v;
					if (!TryParseBool(raw, out v))
					{
						result.Warnings.Add(k + ": \"" + raw + "\" is not true/false; using " + (get(s) ? "true" : "false"));
						return false;
					}
					set(s, v);
					return true;
				},
				Render = s => get(s) ? "true" : "false",
			};
		}

		private static Entry FloatEntry(string key, string comment, float min, float max, Func<LadderSettings, float> get, Action<LadderSettings, float> set)
		{
			return new Entry
			{
				Key = key,
				Comment = comment + " Range " + Format(min) + " to " + Format(max) + " (default " + Format(get(new LadderSettings())) + ")",
				Parse = (s, raw, result, k) =>
				{
					float v;
					if (!TryParseFloat(raw, out v))
					{
						result.Warnings.Add(k + ": \"" + raw + "\" is not a number; using " + Format(get(s)));
						return false;
					}
					if (v < min || v > max)
					{
						float clamped = v < min ? min : max;
						result.Warnings.Add(k + ": " + Format(v) + " is outside " + Format(min) + " to " + Format(max) + "; using " + Format(clamped));
						v = clamped;
					}
					set(s, v);
					return true;
				},
				Render = s => Format(get(s)),
			};
		}

		private static bool ParseKey(LadderSettings s, string raw, SettingsParseResult result, string key)
		{
			string v = (raw ?? string.Empty).Trim();
			if (v.Length == 0 || !IsIdentifier(v))
			{
				result.Warnings.Add(key + ": \"" + raw + "\" is not a key name; using " + s.InteractKey);
				return false;
			}
			s.InteractKey = v;
			return true;
		}

		private static bool IsIdentifier(string s)
		{
			for (int i = 0; i < s.Length; i++)
				if (!char.IsLetterOrDigit(s[i]))
					return false;
			return true;
		}

		/// <summary>Keys match ignoring case, '_' and '-', so "classic_keys" and "ClassicKeys" are the same key.</summary>
		private static Entry Find(string key)
		{
			foreach (Entry e in Entries)
				if (Same(e.Key, key))
					return e;
			return null;
		}

		private static bool IsRetired(string key)
		{
			foreach (string r in Retired)
				if (Same(r, key))
					return true;
			return false;
		}

		private static bool Same(string a, string b)
		{
			return string.Equals(Normalize(a), Normalize(b), StringComparison.OrdinalIgnoreCase);
		}

		private static string Normalize(string key)
		{
			return key.Replace("_", string.Empty).Replace("-", string.Empty);
		}

		private static int SeparatorIndex(string line)
		{
			int colon = line.IndexOf(':');
			int equals = line.IndexOf('=');
			if (colon < 0)
				return equals;
			if (equals < 0)
				return colon;
			return Math.Min(colon, equals);
		}

		private static string StripComment(string line)
		{
			int hash = line.IndexOf('#');
			return hash >= 0 ? line.Substring(0, hash) : line;
		}

		private static string Format(float v)
		{
			return v.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}
}
