using System;
using System.Collections.Generic;
using EasyLadders.Core.Common;

namespace EasyLadders.Game.Infrastructure
{
	/// <summary>Log lines in output_log.txt, every one prefixed with "[Easy Ladders] ".</summary>
	public static class ModLog
	{
		private static readonly HashSet<string> onceKeys = new HashSet<string>();

		/// <summary>Set from the settings file (DebugLog).</summary>
		public static bool DebugEnabled;

		public static void Info(string message)
		{
			UnityEngine.Debug.Log(ModInfo.LogPrefix + message);
		}

		public static void Debug(string message)
		{
			if (DebugEnabled)
				UnityEngine.Debug.Log(ModInfo.LogPrefix + "[debug] " + message);
		}

		public static void Warn(string message)
		{
			UnityEngine.Debug.LogWarning(ModInfo.LogPrefix + message);
		}

		public static void Error(string message, Exception e)
		{
			UnityEngine.Debug.LogError(ModInfo.LogPrefix + message + (e != null ? ": " + e : string.Empty));
		}

		/// <summary>Logs an error once per key per session (for per-frame code paths).</summary>
		public static void ErrorOnce(string key, string message, Exception e)
		{
			if (onceKeys.Add(key))
				Error(message, e);
		}
	}
}
