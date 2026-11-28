namespace EasyLadders.Core.Common
{
	/// <summary>
	/// Mod identity. Everything under Source/Core is pure logic: no UnityEngine, game or Harmony types.
	/// ./verify compiles Core alone against the base class library, and the unit tests compile it on
	/// current .NET. Core must stay C# 7.0 because the game compiles it too.
	/// </summary>
	public static class ModInfo
	{
		public const string Name = "Easy Ladders";
		public const string Version = "0.1.0";

		/// <summary>Prefix of every log line the mod writes.</summary>
		public const string LogPrefix = "[Easy Ladders] ";

		/// <summary>Harmony instance id.</summary>
		public const string HarmonyId = "uboat.easy-ladders";

		/// <summary>Settings file name, created in the game's persistent data folder on first run.</summary>
		public const string SettingsFileName = "EasyLadders.cfg";

		public static string Describe()
		{
			return Name + " " + Version;
		}
	}
}
