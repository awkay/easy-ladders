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
using UBOAT.Game.Scene.Spaces;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EasyLadders.Game.Ladders
{
	/// <summary>
	/// Once per first-person frame (after the game's own walk-into check for bulkhead hatches): walk-into-ladder
	/// and the interact key. Works on every deck, including the exterior bridge at the top of the conning tower.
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
		private static int lastNearestId;
		private static StartVerdict lastNearestVerdict = StartVerdict.FeatureOff;

		public static void OnFrame(PlayableCharacter character, NavMeshNavigator navigator, bool movementControlledByAnimation,
			float forwardInput, bool interfaceShown)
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

			LadderRegistry.EnsurePopulated();
			BuildCandidates(character, s);

			var player = new PlayerState
			{
				ForwardInput = forwardInput,
				InputBlocked = InputBlocked(interfaceShown),
				Busy = IsBusy(character, navigator, movementControlledByAnimation),
				SecondsSinceLastLink = LocalPlayer.SecondsSinceLastLink,
			};

			if (keyDown)
			{
				if (!TryRanked(character, s, player, true, "interact key"))
					ModLog.Debug("interact key: no usable ladder within " + s.InteractDistance + " m (" + Explain(s, player, true) + ")");
				return;
			}
			if (wantAuto)
			{
				if (ModLog.DebugEnabled)
					DebugNearest(s, player);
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

		/// <summary>Every known ladder start point, in the character's own frame; also re-arms ladders the player has left.</summary>
		private static void BuildCandidates(PlayableCharacter character, LadderSettings s)
		{
			candidates.Clear();
			candidateEntries.Clear();
			seenIds.Clear();
			VirtualSceneTransform characterSpace = character.VirtualSceneTransform;
			if (!characterSpace)
				return;
			Transform body = character.transform;
			Vector3 feet = body.position;
			float rearm = StartRules.RearmDistance(s);
			List<LadderEntry> entries = LadderRegistry.Entries;
			for (int i = 0; i < entries.Count; i++)
			{
				LadderEntry e = entries[i];
				Transform start = e.StartPoint;
				if (!start || !e.Activator.isActiveAndEnabled)
					continue;
				Vector3 point = characterSpace.GetCompatiblePosition((VirtualSceneTransform)start);
				Vector3 local = body.InverseTransformDirection(point - feet);
				var c = new LadderCandidate
				{
					Id = e.Id,
					HorizontalDistance = LadderGeometry.HorizontalDistance(local.x, local.z),
					VerticalOffset = local.y,
					FacingAngle = LadderGeometry.FacingAngle(local.x, local.z),
					Occupied = e.Ladder && e.Ladder.IsOccupied,
					LeadsUp = e.Activator.LeadsUp,
				};
				seenIds.Add(c.Id);
				LocalPlayer.Arming.Observe(c.Id, c.HorizontalDistance, c.VerticalOffset, rearm);
				c.Armed = LocalPlayer.Arming.IsArmed(c.Id);
				candidates.Add(c);
				candidateEntries.Add(e);
				if (!e.Described && ModLog.DebugEnabled)
				{
					e.Described = true;
					ModLog.Debug("ladder " + e.Activator.name + ": " + (e.Activator.LeadsUp ? "up" : "down")
						+ ", start " + start.name + ", start-to-link " + (start.position - e.Link.transform.position).magnitude.ToString("0.00") + " m"
						+ ", seen from the player: " + c.HorizontalDistance.ToString("0.00") + " m, " + c.FacingAngle.ToString("0") + " deg, dy " + c.VerticalOffset.ToString("0.00") + " m");
				}
			}
			LocalPlayer.Arming.RetainOnly(seenIds);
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

		private static void DebugNearest(LadderSettings s, PlayerState player)
		{
			int n = StartRules.Nearest(candidates);
			if (n < 0)
				return;
			LadderCandidate c = candidates[n];
			StartVerdict v = StartRules.EvaluateAuto(s, player, c);
			if (c.Id == lastNearestId && v == lastNearestVerdict)
				return;
			lastNearestId = c.Id;
			lastNearestVerdict = v;
			ModLog.Debug("walk-into: nearest ladder " + candidateEntries[n].Activator.name + " " + c.HorizontalDistance.ToString("0.00") + " m, "
				+ c.FacingAngle.ToString("0") + " deg, dy " + c.VerticalOffset.ToString("0.00") + " m -> " + v);
		}

		private static string Explain(LadderSettings s, PlayerState player, bool interactKey)
		{
			int n = StartRules.Nearest(candidates);
			if (n < 0)
				return "no ladder on this level";
			LadderCandidate c = candidates[n];
			StartVerdict v = interactKey ? StartRules.EvaluateInteract(s, player, c) : StartRules.EvaluateAuto(s, player, c);
			return "nearest " + candidateEntries[n].Activator.name + " at " + c.HorizontalDistance.ToString("0.00") + " m: "
				+ (v == StartVerdict.Start ? "refused by the game (hidden variant, locked hatch, or busy)" : v.ToString());
		}
	}
}
