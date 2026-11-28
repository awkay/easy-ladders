using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using DWS.Common.Resources;
using EasyLadders.Core.Climb;
using EasyLadders.Core.Settings;
using EasyLadders.Game.Infrastructure;
using EasyLadders.Game.Ladders;
using EasyLadders.Game.Settings;
using HarmonyLib;
using UBOAT.Game.Core.Input;
using UBOAT.Game.Scene.Camera;
using UBOAT.Game.Scene.Characters;
using UBOAT.Game.Scene.Characters.Actions;
using UBOAT.Game.Scene.Characters.Activators;
using UBOAT.Game.Scene.Characters.Navigation;
using UnityEngine;

namespace EasyLadders.Game.Patches
{
	/// <summary>
	/// Input-driven climbing. While the local player is on a ladder, the game turns movement keys into a climb
	/// speed through a dot product between the ladder link's forward vector and the camera-relative input, so
	/// looking away slows, stops or reverses the climb. The transpiler swaps that single Vector3.Dot call for
	/// <see cref="TravelDot"/>; the prefix decides, before the method runs, whether this frame uses the mod's
	/// camera-independent value (<see cref="ClimbInput"/>) or the original dot product. Everything else in the
	/// method (smoothing, backwards playback, the abort when backing past the start) stays the game's.
	///
	/// The prefix also records that first-person input was parsed this frame (cursor hidden, character alive),
	/// which gates walk-into and the interact key.
	/// </summary>
	[HarmonyPatch(typeof(FPPCameraController), "ParseInputsFPPMode")]
	[ExpectedCall("UnityEngine.Vector3", "Dot", 1)]
	public static class FppClimbInputPatch
	{
		public const string Id = "FppClimbInput";

		private static bool overrideActive;
		private static float overrideValue;

		private static Exception Cleanup(Exception ex)
		{
			return PatchGuard.Cleanup(Id, ex);
		}

		private static void Prefix(PlayableCharacter ___character, ResourceLink<InputAxis> ___verticalMoveAxis)
		{
			overrideActive = false;
			if (PatchGuard.Failed(Id))
				return;
			try
			{
				LadderSettings s = SettingsStore.Current;
				if (!s.Enabled || !___character)
					return;
				LocalPlayer.Set(___character);
				LocalPlayer.MarkInputParsed();
				if (!s.InputDrivenClimbing)
					return;
				NavMeshNavigator navigator = ___character.Navigator;
				if (!navigator || !navigator.IsOnOffMeshLink || !LadderRegistry.LadderOf(navigator.CurrentLink))
					return;
				LadderUseActionFPP climb = ___character.Action as LadderUseActionFPP;
				LadderActivatorFPP activator = climb != null ? climb.Activator as LadderActivatorFPP : null;
				if (activator == null)
					return;
				InputAxis axis = ___verticalMoveAxis != null ? ___verticalMoveAxis.Asset : null;
				float forward = axis != null ? axis.Value : 0f;
				float desired = ClimbInput.DesiredProgress(forward, activator.LeadsUp, s.ClassicKeys);
				LocalPlayer.SetDesiredProgress(desired);
				overrideValue = ClimbInput.PlaybackValue(desired, LocalPlayer.PlayingReverseAnimation);
				overrideActive = true;
			}
			catch (Exception e)
			{
				overrideActive = false;
				PatchGuard.Fail(Id, e);
			}
		}

		private static void Postfix()
		{
			overrideActive = false;
		}

		/// <summary>Replacement for the Vector3.Dot call in ParseInputsFPPMode.</summary>
		public static float TravelDot(Vector3 linkForward, Vector3 cameraRelativeInput)
		{
			return overrideActive ? overrideValue : Vector3.Dot(linkForward, cameraRelativeInput);
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var list = new List<CodeInstruction>(instructions);
			MethodInfo dot = typeof(Vector3).GetMethod("Dot", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Vector3), typeof(Vector3) }, null);
			MethodInfo replacement = typeof(FppClimbInputPatch).GetMethod("TravelDot", BindingFlags.Public | BindingFlags.Static);
			int found = 0;
			for (int i = 0; i < list.Count; i++)
				if (IsCallTo(list[i], dot))
					found++;
			if (dot == null || replacement == null || found != 1)
			{
				ModLog.Warn("climb input: expected exactly one Vector3.Dot call in FPPCameraController.ParseInputsFPPMode, found "
					+ found + "; climbing stays camera-relative (vanilla)");
				return list;
			}
			for (int i = 0; i < list.Count; i++)
				if (IsCallTo(list[i], dot))
					list[i].operand = replacement;
			return list;
		}

		private static bool IsCallTo(CodeInstruction instruction, MethodInfo method)
		{
			return method != null && (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
				&& instruction.operand is MethodInfo && (MethodInfo)instruction.operand == method;
		}
	}
}
