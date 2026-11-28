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
		public const float MinAutoClimbAngle = 5f;
		public const float MaxAutoClimbAngle = 90f;
		public const float MinInteractDistance = 0.5f;
		public const float MaxInteractDistance = 3f;
		public const float MinRetriggerDelay = 0f;
		public const float MaxRetriggerDelay = 5f;

		/// <summary>Default interact key. E is the game's "Select" key in first person, so it is taken.</summary>
		public const string DefaultInteractKey = "X";

		/// <summary>Master switch. Off = the game behaves exactly as without the mod.</summary>
		public bool Enabled = true;

		/// <summary>Walking into a ladder (holding forward) starts the climb.</summary>
		public bool AutoClimb = true;

		/// <summary>Horizontal distance (metres) from the ladder's start point at which walking into it starts the climb.</summary>
		public float AutoClimbDistance = 0.6f;

		/// <summary>Maximum angle (degrees) between where the character faces and the ladder's start point.</summary>
		public float AutoClimbAngle = 35f;

		/// <summary>The interact key starts the nearest usable ladder.</summary>
		public bool InteractKeyEnabled = true;

		/// <summary>Unity KeyCode name of the interact key ("None" disables it).</summary>
		public string InteractKey = DefaultInteractKey;

		/// <summary>Horizontal reach (metres) of the interact key.</summary>
		public float InteractDistance = 1.5f;

		/// <summary>On a ladder, forward/back keys drive the climb regardless of where the camera looks.</summary>
		public bool InputDrivenClimbing = true;

		/// <summary>
		/// Off (default): traversal-relative keys. Forward continues the way you entered the ladder (up from the
		/// bottom, down from the top), back returns toward where you started.
		/// On: the game's own world mapping. Forward is always up, back is always down; walking into a ladder then
		/// only starts climbs that go up (from the bottom), and the way down starts with the interact key.
		/// </summary>
		public bool ClassicKeys = false;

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
