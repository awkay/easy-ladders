using System.Collections.Generic;
using EasyLadders.Game.Infrastructure;
using UBOAT.Game.Core.Input;
using UnityEngine;

namespace EasyLadders.Game.Settings
{
	/// <summary>
	/// Warns once (per key choice) when the interact key is also bound to one of the game's own inputs, using the
	/// player's current bindings. Runs on the first first-person frame, when the game's input assets are loaded.
	/// </summary>
	public static class KeyConflicts
	{
		private static KeyCode checkedKey = KeyCode.None;

		public static void CheckOnce(KeyCode key)
		{
			if (key == KeyCode.None || key == checkedKey)
				return;
			checkedKey = key;
			var clashes = new List<string>();
			InputAxis[] inputs = Resources.FindObjectsOfTypeAll<InputAxis>();
			for (int i = 0; i < inputs.Length; i++)
			{
				InputAxis input = inputs[i];
				if (input && (Contains(input.PositiveKeys, key) || Contains(input.NegativeKeys, key)))
					clashes.Add(input.Name);
			}
			if (clashes.Count == 0)
				ModLog.Info("interact key " + key + " is not bound to any game input.");
			else
				ModLog.Warn("interact key " + key + " is also bound to the game's " + string.Join(", ", clashes.ToArray())
					+ "; pressing it does both. Choose another InteractKey in " + SettingsStore.FilePath + " if that gets in the way.");
		}

		private static bool Contains(KeyCode[] keys, KeyCode key)
		{
			if (keys == null)
				return false;
			for (int i = 0; i < keys.Length; i++)
				if (keys[i] == key)
					return true;
			return false;
		}
	}
}
