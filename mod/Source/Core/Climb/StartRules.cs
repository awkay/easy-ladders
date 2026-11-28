using System.Collections.Generic;
using EasyLadders.Core.Settings;

namespace EasyLadders.Core.Climb
{
	/// <summary>
	/// One direction of one ladder (one game OffMeshLink + LadderActivatorFPP), in the same space as the camera.
	/// </summary>
	public struct LadderCandidate
	{
		/// <summary>Stable id of the ladder activator (game side: its instance id).</summary>
		public int Id;

		/// <summary>The link's start point: where the climber stands when the climb begins.</summary>
		public Vec3 Start;

		/// <summary>The link's end point: where the climber gets off.</summary>
		public Vec3 End;

		/// <summary>The link's forward direction: the way the climber faces, toward the rungs (both directions of a ladder).</summary>
		public Vec3 Facing;

		/// <summary>This direction goes up (its start is at the foot).</summary>
		public bool LeadsUp;

		/// <summary>Someone (usually a crewman) is on this ladder, in either direction.</summary>
		public bool Occupied;

		/// <summary>False right after the player got off this ladder, until they walk away (see <see cref="ArmingTracker"/>).</summary>
		public bool Armed;
	}

	/// <summary>The local player's situation this frame, in the camera's space.</summary>
	public struct PlayerState
	{
		/// <summary>Camera (eye) position.</summary>
		public Vec3 Eye;

		/// <summary>Camera forward: where the player is looking.</summary>
		public Vec3 Gaze;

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
		ClassicKeysDownLadder,
		WrongLevel,
		TooFar,
		LookUpOrAhead,
		LookDown,
		NotLookedAt,
		Disarmed,
		Occupied,
	}

	/// <summary>How a candidate looks from the player.</summary>
	public struct LadderSight
	{
		/// <summary>Metres from the eye to the link start, horizontally.</summary>
		public float Reach;

		/// <summary>Metres the link start is above (+) or below (-) the player's feet (eye minus <see cref="StartRules.EyeHeight"/>).</summary>
		public float StartAboveFeet;

		/// <summary>Degrees between the gaze and the nearest point of the ladder's aim segment.</summary>
		public float GazeAngle;

		/// <summary>Degrees the gaze is above (+) or below (-) the horizontal.</summary>
		public float GazePitch;
	}

	/// <summary>
	/// Picks the ladder the player means. The primary start is "look at the ladder and press the interact key";
	/// walking into a ladder (opt-in) uses the same selection.
	///
	/// Selection, per candidate (one per ladder direction):
	/// 1. Level: the link start must be within <see cref="LevelTolerance"/> of the player's feet.
	/// 2. Reach: the link start must be within the reach (interact distance, or walk-into distance) horizontally.
	/// 3. Direction gate: looking down by at least DownGazePitch degrees selects only ladders that go down;
	///    anything higher (level or up) selects only ladders that go up. At a junction (top of one ladder = foot of
	///    the next) both start points are within half a metre, so position alone cannot tell them apart; this is
	///    what does.
	/// 4. Aim: the angle between the gaze and the ladder itself must be at most MaxGazeAngle. The ladder is its
	///    link segment moved <see cref="FaceOffset"/> toward the rungs (the climber faces the rungs, so the link's
	///    forward points at them), minus the part next to the start: the first <see cref="UpClearance"/> metres
	///    of a ladder going up (its foot is where a ladder going down begins) and the first
	///    <see cref="DownClearance"/> metres of a ladder going down.
	/// The best candidate is the smallest aim angle; the game's own action check can still refuse it, so the
	/// game side tries them in order.
	/// </summary>
	public static class StartRules
	{
		/// <summary>Forward input at or above this counts as "holding forward" (the game uses the same threshold).</summary>
		public const float ForwardThreshold = 0.5f;

		/// <summary>Metres from the eye down to the feet (first-person camera height).</summary>
		public const float EyeHeight = 1.6f;

		/// <summary>Metres: a link start within this height of the feet is on the player's deck.</summary>
		public const float LevelTolerance = 1.2f;

		/// <summary>Metres from the climber's line to the rungs, along the link's forward direction.</summary>
		public const float FaceOffset = 0.35f;

		/// <summary>Metres of a ladder going up, above its foot, that do not count as "the ladder" for aiming.</summary>
		public const float UpClearance = 1.0f;

		/// <summary>Metres of a ladder going down, below its top, that do not count as "the ladder" for aiming.</summary>
		public const float DownClearance = 0.3f;

		/// <summary>Points sampled along the aim segment.</summary>
		public const int AimSamples = 24;

		/// <summary>Metres beyond the walk-into distance a player must move away before a ladder they just left re-arms.</summary>
		public const float RearmMargin = 0.35f;

		public static LadderSight Look(PlayerState p, LadderCandidate c)
		{
			Vec3 a;
			Vec3 b;
			AimSegment(c, out a, out b);
			var sight = new LadderSight
			{
				Reach = (c.Start - p.Eye).HorizontalLength,
				StartAboveFeet = c.Start.Y - (p.Eye.Y - EyeHeight),
				GazePitch = p.Gaze.PitchDegrees,
				GazeAngle = 180f,
			};
			for (int i = 0; i <= AimSamples; i++)
			{
				Vec3 point = a + (b - a) * (i / (float)AimSamples);
				float angle = Vec3.AngleDegrees(p.Gaze, point - p.Eye);
				if (angle < sight.GazeAngle)
					sight.GazeAngle = angle;
			}
			return sight;
		}

		/// <summary>The part of the ladder the player looks at to pick it (see the class comment).</summary>
		public static void AimSegment(LadderCandidate c, out Vec3 from, out Vec3 to)
		{
			Vec3 offset = c.Facing.HorizontalNormalized * FaceOffset;
			float rise = c.End.Y - c.Start.Y;
			float clearance = c.LeadsUp ? UpClearance : DownClearance;
			float t = 0f;
			float absRise = rise < 0f ? -rise : rise;
			if (absRise > 1e-3f)
				t = clearance / absRise;
			if (t > 0.9f)
				t = 0.9f;
			from = c.Start + (c.End - c.Start) * t + offset;
			to = c.End + offset;
		}

		/// <summary>The interact key: the ladder you look at, any distance up to InteractDistance, may queue behind a crewman.</summary>
		public static StartVerdict EvaluateInteract(LadderSettings s, PlayerState p, LadderCandidate c)
		{
			if (!s.Enabled || !s.InteractKeyEnabled)
				return StartVerdict.FeatureOff;
			if (p.InputBlocked)
				return StartVerdict.InputBlocked;
			if (p.Busy)
				return StartVerdict.Busy;
			return Aim(s, p, c, s.InteractDistance);
		}

		/// <summary>Walking into a ladder (opt-in): the same selection, a shorter reach, and nothing behind a crewman.</summary>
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
			StartVerdict v = Aim(s, p, c, s.AutoClimbDistance);
			if (v != StartVerdict.Start)
				return v;
			if (!c.Armed)
				return StartVerdict.Disarmed;
			if (c.Occupied)
				return StartVerdict.Occupied;
			return StartVerdict.Start;
		}

		private static StartVerdict Aim(LadderSettings s, PlayerState p, LadderCandidate c, float reach)
		{
			LadderSight sight = Look(p, c);
			if (sight.StartAboveFeet > LevelTolerance || sight.StartAboveFeet < -LevelTolerance)
				return StartVerdict.WrongLevel;
			if (sight.Reach > reach)
				return StartVerdict.TooFar;
			bool lookingDown = sight.GazePitch <= -s.DownGazePitch;
			if (c.LeadsUp && lookingDown)
				return StartVerdict.LookUpOrAhead;
			if (!c.LeadsUp && !lookingDown)
				return StartVerdict.LookDown;
			if (sight.GazeAngle > s.MaxGazeAngle)
				return StartVerdict.NotLookedAt;
			return StartVerdict.Start;
		}

		/// <summary>Indexes of the candidates that may start, best first: smallest aim angle, then nearest.</summary>
		public static List<int> Rank(LadderSettings s, PlayerState p, IList<LadderCandidate> candidates, bool interactKey)
		{
			var result = new List<int>();
			var angles = new float[candidates.Count];
			var reaches = new float[candidates.Count];
			for (int i = 0; i < candidates.Count; i++)
			{
				StartVerdict v = interactKey ? EvaluateInteract(s, p, candidates[i]) : EvaluateAuto(s, p, candidates[i]);
				if (v != StartVerdict.Start)
					continue;
				LadderSight sight = Look(p, candidates[i]);
				angles[i] = sight.GazeAngle;
				reaches[i] = sight.Reach;
				result.Add(i);
			}
			result.Sort((a, b) =>
			{
				int byAngle = angles[a].CompareTo(angles[b]);
				if (byAngle != 0)
					return byAngle;
				int byReach = reaches[a].CompareTo(reaches[b]);
				return byReach != 0 ? byReach : a.CompareTo(b);
			});
			return result;
		}

		/// <summary>
		/// Index of the candidate the gaze is closest to among those on the player's deck, within
		/// <paramref name="reach"/>, going the way the gaze points (up/ahead or down); -1 if none. For diagnostics:
		/// it does not apply the angle limit or the player-state gates.
		/// </summary>
		public static int BestLookedAt(LadderSettings s, PlayerState p, IList<LadderCandidate> candidates, float reach)
		{
			int best = -1;
			float bestAngle = float.MaxValue;
			bool lookingDown = p.Gaze.PitchDegrees <= -s.DownGazePitch;
			for (int i = 0; i < candidates.Count; i++)
			{
				LadderSight sight = Look(p, candidates[i]);
				if (sight.StartAboveFeet > LevelTolerance || sight.StartAboveFeet < -LevelTolerance || sight.Reach > reach)
					continue;
				if (candidates[i].LeadsUp == lookingDown)
					continue;
				if (sight.GazeAngle < bestAngle)
				{
					bestAngle = sight.GazeAngle;
					best = i;
				}
			}
			return best;
		}

		/// <summary>Distance beyond which a disarmed ladder re-arms.</summary>
		public static float RearmDistance(LadderSettings s)
		{
			return s.AutoClimbDistance + RearmMargin;
		}
	}
}
