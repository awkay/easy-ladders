namespace EasyLadders.Core.Settings
{
	/// <summary>
	/// Every player-tunable value, with its default. Instances are immutable once parsed: the game side swaps
	/// the whole object when the settings file changes.
	/// </summary>
	public sealed class LadderSettings
	{
		public const float MinAutoClimbDistance = 0.2f;
		public const float MaxAutoClimbDistance = 1.5f;
		public const float MinMaxGazeAngle = 10f;
		public const float MaxMaxGazeAngle = 90f;
		public const float MinDownGazePitch = 10f;
		public const float MaxDownGazePitch = 80f;
		public const float MinInteractDistance = 0.5f;
		public const float MaxInteractDistance = 3f;
		public const float MinRetriggerDelay = 0f;
		public const float MaxRetriggerDelay = 5f;

		/// <summary>Version of the settings file layout this build writes (SettingsVersion key). 0.1.0 files have none.</summary>
		public const int CurrentVersion = 2;

		/// <summary>Default interact key. E is the game's "Select" key in first person, so it is taken.</summary>
		public const string DefaultInteractKey = "X";

		/// <summary>Master switch. Off = the game behaves exactly as without the mod.</summary>
		public bool Enabled = true;

		/// <summary>Walking into a ladder you look at (holding forward) starts the climb. Opt-in.</summary>
		public bool AutoClimb = false;

		/// <summary>Horizontal distance (metres) from the ladder's start point at which walking into it starts the climb.</summary>
		public float AutoClimbDistance = 0.6f;

		/// <summary>The interact key starts the ladder you are looking at.</summary>
		public bool InteractKeyEnabled = true;

		/// <summary>Unity KeyCode name of the interact key ("None" disables it).</summary>
		public string InteractKey = DefaultInteractKey;

		/// <summary>Horizontal reach (metres) of the interact key, from your eyes to the ladder's start point.</summary>
		public float InteractDistance = 1.5f;

		/// <summary>Degrees: how far off the ladder your view may point and still pick it.</summary>
		public float MaxGazeAngle = 45f;

		/// <summary>Degrees below the horizontal from which your view picks ladders going down (less: ladders going up).</summary>
		public float DownGazePitch = 30f;

		/// <summary>On a ladder, forward/back keys drive the climb regardless of where the camera looks.</summary>
		public bool InputDrivenClimbing = true;

		/// <summary>
		/// On (default): the game's own world mapping. Forward is always up, back is always down; walking into a
		/// ladder then only starts climbs that go up, and the way down starts with the interact key.
		/// Off: traversal-relative keys. Forward continues the way you entered the ladder (up from the bottom, down
		/// from the top), back returns toward where you started.
		/// </summary>
		public bool ClassicKeys = true;

		/// <summary>Seconds after getting off a ladder (or through a hatch) before walking into a ladder starts another climb.</summary>
		public float RetriggerDelay = 0.5f;

		/// <summary>Extra log lines for tuning (ladder positions, why a ladder did not start).</summary>
		public bool DebugLog = false;

		public LadderSettings Clone()
		{
			return (LadderSettings)MemberwiseClone();
		}
	}
}
