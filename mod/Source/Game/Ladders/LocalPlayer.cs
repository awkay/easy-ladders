using EasyLadders.Core.Climb;
using UBOAT.Game.Scene.Characters;
using UBOAT.Game.Scene.Characters.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace EasyLadders.Game.Ladders
{
	/// <summary>
	/// State about the one character the first-person camera drives on this machine. Everything the mod changes is
	/// limited to this character: crewmen (and, in multiplayer, other players' officers) are never touched.
	/// </summary>
	public static class LocalPlayer
	{
		private static PlayableCharacter character;
		private static int inputParsedFrame = -10;
		private static int desiredFrame = -10;
		private static float desiredProgress;
		private static int reverseFrame = -10;
		private static bool playingReverse;
		private static bool wasOnLink;
		private static OffMeshLink lastLink;
		private static float lastLinkTime = -1000f;

		/// <summary>Ladders the player just got off; see <see cref="ArmingTracker"/>.</summary>
		public static readonly ArmingTracker Arming = new ArmingTracker();

		public static PlayableCharacter Character
		{
			get { return character; }
		}

		/// <summary>Called from the first-person controller each frame with the character it drives.</summary>
		public static void Set(PlayableCharacter c)
		{
			if (ReferenceEquals(c, character))
				return;
			character = c;
			wasOnLink = false;
			lastLink = null;
			Arming.Clear();
		}

		public static bool IsLocal(PlayableCharacter c)
		{
			return c && ReferenceEquals(c, character) && c.IsImpersonated;
		}

		public static bool IsLocalNavigator(NavMeshNavigator navigator)
		{
			return navigator && character && ReferenceEquals(character.Navigator, navigator) && character.IsImpersonated;
		}

		/// <summary>The game parsed first-person movement input this frame (cursor hidden, character alive).</summary>
		public static void MarkInputParsed()
		{
			inputParsedFrame = Time.frameCount;
		}

		public static bool InputParsedThisFrame
		{
			get { return inputParsedFrame == Time.frameCount; }
		}

		public static void SetDesiredProgress(float value)
		{
			desiredProgress = value;
			desiredFrame = Time.frameCount;
		}

		/// <summary>This or last frame's climb input (the action update may run before the camera update); 0 if stale.</summary>
		public static float DesiredProgress
		{
			get { return Time.frameCount - desiredFrame <= 1 ? desiredProgress : 0f; }
		}

		public static void NoteReverseAnimation(bool reverse)
		{
			playingReverse = reverse;
			reverseFrame = Time.frameCount;
		}

		/// <summary>The climber is in the ladder's reverse animation (seen this or last frame).</summary>
		public static bool PlayingReverseAnimation
		{
			get { return playingReverse && Time.frameCount - reverseFrame <= 1; }
		}

		public static float SecondsSinceLastLink
		{
			get { return Time.unscaledTime - lastLinkTime; }
		}

		/// <summary>
		/// Follows the character on and off off-mesh links. Getting off a ladder link disarms that link and its
		/// reverse, so walking on does not immediately start the next climb.
		/// </summary>
		public static void TrackLinks(NavMeshNavigator navigator)
		{
			bool on = navigator.IsOnOffMeshLink;
			if (on)
			{
				lastLink = navigator.CurrentLink;
				lastLinkTime = Time.unscaledTime;
			}
			else if (wasOnLink)
			{
				lastLinkTime = Time.unscaledTime;
				if (lastLink && LadderRegistry.LadderOf(lastLink))
				{
					DisarmLink(lastLink);
					DisarmLink(LadderRegistry.ReverseOf(lastLink));
				}
				lastLink = null;
			}
			wasOnLink = on;
		}

		private static void DisarmLink(OffMeshLink link)
		{
			if (!link)
				return;
			foreach (LadderEntry e in LadderRegistry.Entries)
				if (ReferenceEquals(e.Link, link))
					Arming.Disarm(e.Id);
		}
	}
}
