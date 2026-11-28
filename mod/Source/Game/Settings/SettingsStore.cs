using System;
using System.IO;
using EasyLadders.Core.Common;
using EasyLadders.Core.Settings;
using EasyLadders.Game.Infrastructure;
using UnityEngine;

namespace EasyLadders.Game.Settings
{
	/// <summary>
	/// Owns the settings file &lt;persistentDataPath&gt;/EasyLadders.cfg: creates it with the defaults on first run,
	/// reads it at load, and re-reads it when it changes (polled every few seconds while playing in first person).
	/// Any IO problem leaves the defaults (or the last good settings) in force.
	/// </summary>
	public static class SettingsStore
	{
		private const float PollSeconds = 2f;

		private static LadderSettings current = new LadderSettings();
		private static KeyCode interactKey = KeyCode.X;
		private static DateTime lastWriteUtc = DateTime.MinValue;
		private static float nextPoll;
		private static string path;

		public static LadderSettings Current
		{
			get { return current; }
		}

		/// <summary>The parsed interact key; KeyCode.None when disabled or unparseable.</summary>
		public static KeyCode InteractKey
		{
			get { return interactKey; }
		}

		public static string FilePath
		{
			get
			{
				if (path == null)
					path = Path.Combine(Application.persistentDataPath, ModInfo.SettingsFileName);
				return path;
			}
		}

		/// <summary>At mod load: read the file, or create it with the defaults.</summary>
		public static void LoadOrCreate()
		{
			try
			{
				if (!File.Exists(FilePath))
				{
					File.WriteAllText(FilePath, SettingsFile.Render(new LadderSettings()));
					ModLog.Info("created settings file with the defaults: " + FilePath);
				}
			}
			catch (Exception e)
			{
				ModLog.Error("could not create " + FilePath + "; using the defaults", e);
			}
			Reload(true);
		}

		/// <summary>Called every frame from gameplay code; re-reads the file when its timestamp changed.</summary>
		public static void Poll()
		{
			float now = Time.unscaledTime;
			if (now < nextPoll)
				return;
			nextPoll = now + PollSeconds;
			Reload(false);
		}

		private static void Reload(bool force)
		{
			try
			{
				if (!File.Exists(FilePath))
					return;
				DateTime stamp = File.GetLastWriteTimeUtc(FilePath);
				if (!force && stamp == lastWriteUtc)
					return;
				lastWriteUtc = stamp;
				string text = File.ReadAllText(FilePath);
				SettingsParseResult parsed = SettingsFile.Parse(text);
				SettingsMigration.Outcome migration = SettingsMigration.Apply(parsed);
				foreach (string note in migration.Notes)
					ModLog.Info("settings: " + note);
				if (migration.Rewrite)
					Upgrade(text, parsed.Settings);
				Apply(parsed, force);
			}
			catch (Exception e)
			{
				ModLog.ErrorOnce("settings-read", "could not read " + FilePath + "; keeping the current settings", e);
			}
		}

		/// <summary>Writes the migrated settings in the current layout, keeping the old file as a .bak next to it.</summary>
		private static void Upgrade(string oldText, LadderSettings migrated)
		{
			try
			{
				string backup = FilePath + ".v1.bak";
				if (!File.Exists(backup))
					File.WriteAllText(backup, oldText);
				File.WriteAllText(FilePath, SettingsFile.Render(migrated));
				lastWriteUtc = File.GetLastWriteTimeUtc(FilePath);
				ModLog.Info("settings: updated " + FilePath + " to version " + LadderSettings.CurrentVersion + " (old file kept as " + backup + ")");
			}
			catch (Exception e)
			{
				ModLog.ErrorOnce("settings-upgrade", "could not update " + FilePath + "; using the updated values for this session only", e);
			}
		}

		private static void Apply(SettingsParseResult result, bool atLoad)
		{
			foreach (string w in result.Warnings)
				ModLog.Warn("settings: " + w);
			LadderSettings s = result.Settings;
			interactKey = ResolveKey(s);
			current = s;
			ModLog.DebugEnabled = s.DebugLog;
			ModLog.Info((atLoad ? "settings: " : "settings changed: ") + Describe(s));
			if (result.MissingKeys.Count != 0)
				ModLog.Info("settings: not in the file, using defaults: " + string.Join(", ", result.MissingKeys.ToArray()));
		}

		private static KeyCode ResolveKey(LadderSettings s)
		{
			if (!s.InteractKeyEnabled)
				return KeyCode.None;
			try
			{
				KeyCode key = (KeyCode)Enum.Parse(typeof(KeyCode), s.InteractKey, true);
				if (Enum.IsDefined(typeof(KeyCode), key))
					return key;
			}
			catch (ArgumentException)
			{
			}
			ModLog.Warn("settings: InteractKey \"" + s.InteractKey + "\" is not a Unity KeyCode name; using " + LadderSettings.DefaultInteractKey);
			return KeyCode.X;
		}

		private static string Describe(LadderSettings s)
		{
			return "Enabled=" + s.Enabled
				+ ", InteractKey=" + (s.InteractKeyEnabled ? interactKey.ToString() : "off") + " (" + s.InteractDistance + " m)"
				+ ", MaxGazeAngle=" + s.MaxGazeAngle + " deg, DownGazePitch=" + s.DownGazePitch + " deg"
				+ ", AutoClimb=" + s.AutoClimb + " (" + s.AutoClimbDistance + " m)"
				+ ", InputDrivenClimbing=" + s.InputDrivenClimbing
				+ ", ClassicKeys=" + s.ClassicKeys
				+ ", RetriggerDelay=" + s.RetriggerDelay + " s"
				+ ", DebugLog=" + s.DebugLog;
		}
	}
}
