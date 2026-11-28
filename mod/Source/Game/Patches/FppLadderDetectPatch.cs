using System;
using EasyLadders.Game.Infrastructure;
using EasyLadders.Game.Ladders;
using HarmonyLib;
using UBOAT.Game.Scene.Camera;
using UBOAT.Game.Scene.Characters;
using UBOAT.Game.Scene.Characters.Navigation;

namespace EasyLadders.Game.Patches
{
	/// <summary>
	/// The interact key (look at a ladder, press it) and the opt-in walk-into. FPPCameraController.DetectOffMeshLinks is the game's own per-frame
	/// walk-into check in first person (it only handles bulkhead hatches, and only on the interior deck); the
	/// postfix adds ladders on every deck. Runs only while the first-person controller is active, for the
	/// character it drives.
	/// </summary>
	[HarmonyPatch(typeof(FPPCameraController), "DetectOffMeshLinks")]
	public static class FppLadderDetectPatch
	{
		public const string Id = "FppLadderDetect";

		private static Exception Cleanup(Exception ex)
		{
			return PatchGuard.Cleanup(Id, ex);
		}

		private static void Postfix(PlayableCharacter ___character, NavMeshNavigator ___characterNavigator, MainCamera ___mainCamera,
			bool ___movementControlledByAnimation, float ___verticalMovementTarget, bool ___interfaceShown)
		{
			if (PatchGuard.Failed(Id))
				return;
			try
			{
				LadderController.OnFrame(___character, ___characterNavigator, ___mainCamera, ___movementControlledByAnimation, ___verticalMovementTarget, ___interfaceShown);
			}
			catch (Exception e)
			{
				PatchGuard.Fail(Id, e);
			}
		}
	}
}
