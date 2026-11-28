using System.Collections.Generic;
using DWS.Common.InjectionFramework;
using EasyLadders.Core.Climb;
using EasyLadders.Core.Settings;
using EasyLadders.Game.Infrastructure;
using EasyLadders.Game.Patches;
using EasyLadders.Game.Settings;
using TMPro;
using UBOAT.Game.Core.Input;
using UBOAT.Game.Core.Time;
using UBOAT.Game.Scene.Characters;
using UBOAT.Game.Scene.Characters.Navigation;
using UBOAT.Game.Scene.Camera;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EasyLadders.Game.Ladders
{
	/// <summary>
	/// Once per first-person frame (after the game's own walk-into check for bulkhead hatches): the interact key
	/// starts the ladder the player looks at (see StartRules for the selection), and the opt-in walk-into does the
	/// same while forward is held. Works on every deck, including the exterior bridge.
	/// </summary>
	public static class LadderController
	{
#pragma warning disable 0649 // assigned by the game's injection framework
		[Inject]
		private static GameInput gameInput;

		[Inject]
		private static TimeCompressionController timeCompression;
#pragma warning restore 0649

		private static readonly List<LadderCandidate> candidates = new List<LadderCandidate>();
		private static readonly List<LadderEntry> candidateEntries = new List<LadderEntry>();
		private static readonly HashSet<int> seenIds = new HashSet<int>();
		private static string lastDebugLine;

		public static void OnFrame(PlayableCharacter character, NavMeshNavigator navigator, MainCamera mainCamera,
			bool movementControlledByAnimation, float forwardInput, bool interfaceShown)
		{
			SettingsStore.Poll();
			LadderSettings s = SettingsStore.Current;
			if (!s.Enabled || !character || !navigator)
				return;
			LocalPlayer.Set(character);
			LocalPlayer.TrackLinks(navigator);

			KeyCode key = SettingsStore.InteractKey;
			KeyConflicts.CheckOnce(key);
			bool keyDown = s.InteractKeyEnabled && key != KeyCode.None && Input.GetKeyDown(key);
			bool wantAuto = s.AutoClimb && forwardInput >= StartRules.ForwardThreshold;
			if (!keyDown && !wantAuto && LocalPlayer.Arming.DisarmedCount == 0)
				return;

			// The interior camera is the space the ladder links live in (the game steers ladder climbs with it too).
			Transform eye = mainCamera != null && mainCamera.InteriorCamera != null ? mainCamera.InteriorCamera.transform : null;
			if (!eye)
				return;
			LadderRegistry.EnsurePopulated();
			var player = new PlayerState
			{
				Eye = ToVec(eye.position),
				Gaze = ToVec(eye.forward),
				ForwardInput = forwardInput,
				InputBlocked = InputBlocked(interfaceShown),
				Busy = IsBusy(character, navigator, movementControlledByAnimation),
				SecondsSinceLastLink = LocalPlayer.SecondsSinceLastLink,
			};
			BuildCandidates(player, s);

			if (keyDown)
			{
				if (!TryRanked(character, s, player, true, "interact key"))
					ModLog.Debug("interact key: nothing started (" + Explain(s, player, true, s.InteractDistance) + ")");
				return;
			}
			if (wantAuto)
			{
				if (ModLog.DebugEnabled)
					DebugWalkInto(s, player);
				TryRanked(character, s, player, false, "walked into it");
			}
		}

		private static bool TryRanked(PlayableCharacter character, LadderSettings s, PlayerState player, bool interactKey, string how)
		{
			List<int> ranked = StartRules.Rank(s, player, candidates, interactKey);
			for (int i = 0; i < ranked.Count; i++)
				if (ClimbStarter.TryStart(character, candidateEntries[ranked[i]].Activator, how))
					return true;
			return false;
		}

		/// <summary>Every known ladder direction as start, end and facing in the interior camera's space; also re-arms ladders the player has left.</summary>
		private static void BuildCandidates(PlayerState player, LadderSettings s)
		{
			candidates.Clear();
			candidateEntries.Clear();
			seenIds.Clear();
			float rearm = StartRules.RearmDistance(s);
			List<LadderEntry> entries = LadderRegistry.Entries;
			for (int i = 0; i < entries.Count; i++)
			{
				LadderEntry e = entries[i];
				Transform start = e.StartPoint;
				Transform end = e.Link.endTransform;
				if (!start || !end || !e.Activator.isActiveAndEnabled)
					continue;
				var c = new LadderCandidate
				{
					Id = e.Id,
					Start = ToVec(start.position),
					End = ToVec(end.position),
					Facing = ToVec(e.Link.transform.forward),
					LeadsUp = e.Activator.LeadsUp,
					Occupied = e.Ladder && e.Ladder.IsOccupied,
				};
				LadderSight sight = StartRules.Look(player, c);
				seenIds.Add(c.Id);
				LocalPlayer.Arming.Observe(c.Id, sight.Reach, sight.StartAboveFeet, rearm);
				c.Armed = LocalPlayer.Arming.IsArmed(c.Id);
				candidates.Add(c);
				candidateEntries.Add(e);
				if (!e.Described && ModLog.DebugEnabled)
				{
					e.Described = true;
					ModLog.Debug("ladder " + e.Activator.name + " (" + (c.LeadsUp ? "up" : "down") + "): start " + c.Start + ", end " + c.End
						+ ", facing " + c.Facing + "; from the player: " + sight.Reach.ToString("0.00") + " m, start "
						+ sight.StartAboveFeet.ToString("0.00") + " m above the feet");
				}
			}
			LocalPlayer.Arming.RetainOnly(seenIds);
		}

		private static Vec3 ToVec(Vector3 v)
		{
			return new Vec3(v.x, v.y, v.z);
		}

		private static bool IsBusy(PlayableCharacter character, NavMeshNavigator navigator, bool movementControlledByAnimation)
		{
			return movementControlledByAnimation
				|| navigator.IsOnOffMeshLink
				|| character.Action != null
				|| character.IsInteracting
				|| ClimbStarter.Pending
				|| (character.ActionQueue != null && character.ActionQueue.PreStartingAction != null);
		}

		private static bool InputBlocked(bool interfaceShown)
		{
			// The game parses first-person movement only while the cursor is hidden and the character is alive;
			// FppClimbInputPatch records that. Without that patch, fall back to the other checks.
			if (interfaceShown || (!LocalPlayer.InputParsedThisFrame && !PatchGuard.Unavailable(FppClimbInputPatch.Id)))
				return true;
			if (timeCompression != null && timeCompression.TimeCompression)
				return true;
			if (gameInput != null && gameInput.HasActiveBlockades())
				return true;
			return TextFieldFocused();
		}

		/// <summary>A focused UI text field (chat, naming, console) owns the keyboard.</summary>
		private static bool TextFieldFocused()
		{
			EventSystem events = EventSystem.current;
			GameObject selected = events ? events.currentSelectedGameObject : null;
			if (!selected)
				return false;
			TMP_InputField tmp = selected.GetComponent<TMP_InputField>();
			if (tmp && tmp.isFocused)
				return true;
			UnityEngine.UI.InputField legacy = selected.GetComponent<UnityEngine.UI.InputField>();
			return legacy && legacy.isFocused;
		}

		private static void DebugWalkInto(LadderSettings s, PlayerState player)
		{
			string line = Explain(s, player, false, s.AutoClimbDistance);
			if (line == lastDebugLine)
				return;
			lastDebugLine = line;
			ModLog.Debug("walk-into: " + line);
		}

		/// <summary>What the player is looking at and why it did or did not start (debug log).</summary>
		private static string Explain(LadderSettings s, PlayerState player, bool interactKey, float reach)
		{
			string gaze = "gaze pitch " + player.Gaze.PitchDegrees.ToString("0") + " deg";
			int n = StartRules.BestLookedAt(s, player, candidates, reach);
			if (n < 0)
				return gaze + ", no ladder " + (player.Gaze.PitchDegrees <= -s.DownGazePitch ? "going down" : "going up") + " starts on this deck within " + reach + " m";
			LadderCandidate c = candidates[n];
			LadderSight sight = StartRules.Look(player, c);
			StartVerdict v = interactKey ? StartRules.EvaluateInteract(s, player, c) : StartRules.EvaluateAuto(s, player, c);
			return gaze + ", best " + candidateEntries[n].Activator.name + " (" + (c.LeadsUp ? "up" : "down") + ") "
				+ sight.GazeAngle.ToString("0") + " deg off, " + sight.Reach.ToString("0.00") + " m: "
				+ (v == StartVerdict.Start ? "refused by the game (hidden variant, locked hatch, or busy)" : v.ToString());
		}
	}
}
