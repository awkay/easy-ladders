using System.Collections.Generic;
using EasyLadders.Core.Settings;

namespace EasyLadders.Core.Climb
{
	/// <summary>One ladder start point as seen from the player, in the player's own frame.</summary>
	public struct LadderCandidate
	{
		/// <summary>Stable id of the ladder activator (game side: its instance id).</summary>
		public int Id;

		/// <summary>Metres between the player's feet and the ladder's start point, horizontally.</summary>
		public float HorizontalDistance;

		/// <summary>Metres the start point is above (+) or below (-) the player's feet.</summary>
		public float VerticalOffset;

		/// <summary>Degrees between where the player faces and the start point (0 = straight ahead).</summary>
		public float FacingAngle;

		/// <summary>Someone (usually a crewman) is on this ladder, in either direction.</summary>
		public bool Occupied;

		/// <summary>False right after the player got off this ladder, until they walk away (see <see cref="ArmingTracker"/>).</summary>
		public bool Armed;

		/// <summary>This direction of the ladder goes up (its start point is at the bottom).</summary>
		public bool LeadsUp;
	}

	/// <summary>The local player's situation this frame.</summary>
	public struct PlayerState
	{
		/// <summary>Forward/back movement input, -1..1 (keyboard: -1, 0 or 1).</summary>
		public float ForwardInput;

		/// <summary>Input is not for the character right now: UI shown, text being typed, time compression, cursor visible.</summary>
		public bool InputBlocked;

		/// <summary>Already doing something: an action, an off-mesh link, an animation that moves the body, a pending start.</summary>
		public bool Busy;

		/// <summary>Seconds since the player was last on any off-mesh link (ladder or hatch).</summary>
		public float SecondsSinceLastLink;
	}

	public enum StartVerdict
	{
		Start,
		FeatureOff,
		InputBlocked,
		Busy,
		NoForwardInput,
		CoolingDown,
		WrongLevel,
		TooFar,
		NotFacing,
		Disarmed,
		Occupied,
		ClassicKeysDownLadder,
	}

	/// <summary>Decides whether a ladder climb should start, for walking into a ladder and for the interact key.</summary>
	public static class StartRules
	{
		/// <summary>Forward input at or above this counts as "holding forward" (the game uses the same threshold).</summary>
		public const float ForwardThreshold = 0.5f;

		/// <summary>
		/// Metres: the start point counts as being on the ladder's level when it is within this height of the feet.
		/// The game's own action check (LadderUseActionFPP.GetState) still applies on top.
		/// </summary>
		public const float LevelTolerance = 1.2f;

		/// <summary>Metres: this close, the direction to the start point is meaningless, so any facing counts.</summary>
		public const float CloseRange = 0.15f;

		/// <summary>Metres beyond the walk-into distance a player must move away before a ladder they just left re-arms.</summary>
		public const float RearmMargin = 0.35f;

		public static StartVerdict EvaluateAuto(LadderSettings s, PlayerState p, LadderCandidate c)
		{
			if (!s.Enabled || !s.AutoClimb)
				return StartVerdict.FeatureOff;
			// With classic keys S means down, so walking forward (W) into the top of a ladder must not start a
			// descent: the climb would immediately be driven back up. Those start with the interact key.
			if (s.ClassicKeys && !c.LeadsUp)
				return StartVerdict.ClassicKeysDownLadder;
			if (p.InputBlocked)
				return StartVerdict.InputBlocked;
			if (p.Busy)
				return StartVerdict.Busy;
			if (p.ForwardInput < ForwardThreshold)
				return StartVerdict.NoForwardInput;
			if (p.SecondsSinceLastLink < s.RetriggerDelay)
				return StartVerdict.CoolingDown;
			if (!OnLevel(c))
				return StartVerdict.WrongLevel;
			if (c.HorizontalDistance > s.AutoClimbDistance)
				return StartVerdict.TooFar;
			if (c.HorizontalDistance > CloseRange && c.FacingAngle > s.AutoClimbAngle)
				return StartVerdict.NotFacing;
			if (!c.Armed)
				return StartVerdict.Disarmed;
			if (c.Occupied)
				return StartVerdict.Occupied;
			return StartVerdict.Start;
		}

		/// <summary>The interact key: any facing, a longer reach, and it may queue behind a crewman already on the ladder.</summary>
		public static StartVerdict EvaluateInteract(LadderSettings s, PlayerState p, LadderCandidate c)
		{
			if (!s.Enabled || !s.InteractKeyEnabled)
				return StartVerdict.FeatureOff;
			if (p.InputBlocked)
				return StartVerdict.InputBlocked;
			if (p.Busy)
				return StartVerdict.Busy;
			if (!OnLevel(c))
				return StartVerdict.WrongLevel;
			if (c.HorizontalDistance > s.InteractDistance)
				return StartVerdict.TooFar;
			return StartVerdict.Start;
		}

		/// <summary>
		/// Indexes of the candidates that may start, best first (nearest; then the most directly faced). The game side
		/// tries them in order, because the game's own action check can still refuse one (wrong conning-tower variant,
		/// locked hatch).
		/// </summary>
		public static List<int> Rank(LadderSettings s, PlayerState p, IList<LadderCandidate> candidates, bool interactKey)
		{
			var result = new List<int>();
			for (int i = 0; i < candidates.Count; i++)
			{
				StartVerdict v = interactKey ? EvaluateInteract(s, p, candidates[i]) : EvaluateAuto(s, p, candidates[i]);
				if (v == StartVerdict.Start)
					result.Add(i);
			}
			result.Sort((a, b) =>
			{
				int byDistance = candidates[a].HorizontalDistance.CompareTo(candidates[b].HorizontalDistance);
				if (byDistance != 0)
					return byDistance;
				int byAngle = candidates[a].FacingAngle.CompareTo(candidates[b].FacingAngle);
				return byAngle != 0 ? byAngle : a.CompareTo(b);
			});
			return result;
		}

		/// <summary>Index of the nearest candidate (for diagnostics), or -1.</summary>
		public static int Nearest(IList<LadderCandidate> candidates)
		{
			int best = -1;
			for (int i = 0; i < candidates.Count; i++)
				if (OnLevel(candidates[i]) && (best < 0 || candidates[i].HorizontalDistance < candidates[best].HorizontalDistance))
					best = i;
			return best;
		}

		/// <summary>Distance beyond which a disarmed ladder re-arms.</summary>
		public static float RearmDistance(LadderSettings s)
		{
			return s.AutoClimbDistance + RearmMargin;
		}

		private static bool OnLevel(LadderCandidate c)
		{
			return c.VerticalOffset <= LevelTolerance && c.VerticalOffset >= -LevelTolerance;
		}
	}
}
