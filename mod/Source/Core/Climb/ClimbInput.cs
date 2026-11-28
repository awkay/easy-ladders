namespace EasyLadders.Core.Climb
{
	/// <summary>
	/// Turns the forward/back movement axis into ladder control, with no dependence on the camera.
	///
	/// The game climbs a ladder by playing a "go through" animation from the link's start to its end. Two values
	/// steer it:
	/// - a playback value (-1..1) per frame: positive plays the current climb animation forwards, negative plays
	///   it backwards, zero holds it. Vanilla computes this from the camera direction; the mod supplies
	///   <see cref="PlaybackValue"/> instead.
	/// - a rung-stop direction (NavMeshNavigator.OffMeshLinkTraverseDirection), read when the animation reaches a
	///   rung: 0 parks the climber there, 1 carries on with the forward animation, -1 switches to the reverse one.
	///   The mod only ever uses 0 and 1 (<see cref="RungDirection"/>); going back is done by playing backwards,
	///   which reverses at once instead of at the next rung, and running back past the start makes the game
	///   abort the traversal and put the character back where they started.
	/// </summary>
	public static class ClimbInput
	{
		/// <summary>Axis values smaller than this (absolute) are treated as no input (gamepad drift).</summary>
		public const float DeadZone = 0.2f;

		/// <summary>
		/// The key mapping. Returns where the player wants to go along the link being traversed: +1 on toward its
		/// end (the direction they entered), -1 back toward its start, 0 hold. Proportional for analogue sticks,
		/// clamped to -1..1. Both the per-frame playback value and the rung-stop direction are derived from this
		/// one value, so the two never disagree.
		///
		/// The direction the player entered is always the link's own direction: each ladder has one link per
		/// direction, and a climb always starts at a link's start. So <paramref name="leadsUp"/> is also the
		/// entered direction (up = entered at the bottom).
		///
		/// Traversal-relative (default): W = +1 on every ladder (keep going the way you entered), S = -1.
		/// Classic (the game's own mapping, LadderUseActionFPP.UpdateAction): W = up, S = down in the world, so
		/// on a ladder entered at the top W is -1 (back up) and S is +1 (on down).
		/// </summary>
		/// <param name="forwardAxis">The game's "Vertical Movement" axis (W = +1, S = -1).</param>
		/// <param name="leadsUp">The link goes up: the player entered at the bottom.</param>
		/// <param name="classicKeys">Setting ClassicKeys: W = world up, S = world down.</param>
		public static float DesiredProgress(float forwardAxis, bool leadsUp, bool classicKeys)
		{
			float v = forwardAxis;
			if (v > -DeadZone && v < DeadZone)
				return 0f;
			if (v > 1f)
				v = 1f;
			else if (v < -1f)
				v = -1f;
			if (classicKeys && !leadsUp)
				v = -v;
			return v;
		}

		/// <summary>
		/// The per-frame playback value for the animation that is actually playing. If the character is in the
		/// game's reverse climb animation (which runs from the end back to the start), playing it forwards
		/// means going back, so the sign flips.
		/// </summary>
		public static float PlaybackValue(float desiredProgress, bool playingReverseAnimation)
		{
			return playingReverseAnimation ? -desiredProgress : desiredProgress;
		}

		/// <summary>Rung-stop direction: keep moving through rungs while there is input, park at the next rung without.</summary>
		public static int RungDirection(float desiredProgress)
		{
			return desiredProgress != 0f ? 1 : 0;
		}
	}
}
