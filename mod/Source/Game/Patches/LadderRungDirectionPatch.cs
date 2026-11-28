using System;
using EasyLadders.Core.Climb;
using EasyLadders.Core.Settings;
using EasyLadders.Game.Infrastructure;
using EasyLadders.Game.Ladders;
using EasyLadders.Game.Settings;
using HarmonyLib;
using UBOAT.Game.Scene.Characters;
using UBOAT.Game.Scene.Characters.Actions;
using UBOAT.Game.Scene.Characters.Navigation;

namespace EasyLadders.Game.Patches
{
	/// <summary>
	/// The rung-stop direction. The game's climb action sets NavMeshNavigator.OffMeshLinkTraverseDirection from W/S
	/// every frame (inverted on ladders that lead down); the ladder reads it at each rung to park, carry on or switch
	/// to the reverse animation. For the local player the postfix replaces it with "carry on while a movement key
	/// is held, park without": going back is done by playing the climb backwards (see FppClimbInputPatch), which
	/// reverses at once instead of at the next rung. AI crew keep the game's value.
	/// </summary>
	[HarmonyPatch(typeof(LadderUseActionFPP), "UpdateAction")]
	public static class LadderRungDirectionPatch
	{
		public const string Id = "LadderRungDirection";

		private static Exception Cleanup(Exception ex)
		{
			return PatchGuard.Cleanup(Id, ex);
		}

		private static void Postfix(LadderUseActionFPP __instance)
		{
			if (PatchGuard.Failed(Id))
				return;
			try
			{
				LadderSettings s = SettingsStore.Current;
				if (!s.Enabled || !s.InputDrivenClimbing || __instance.Stage == CharacterActionStage.Completed)
					return;
				PlayableCharacter character = __instance.Character;
				if (!LocalPlayer.IsLocal(character))
					return;
				NavMeshNavigator navigator = character.Navigator;
				if (!navigator || !navigator.IsOnOffMeshLink)
					return;
				navigator.OffMeshLinkTraverseDirection = ClimbInput.RungDirection(LocalPlayer.DesiredProgress);
			}
			catch (Exception e)
			{
				PatchGuard.Fail(Id, e);
			}
		}
	}
}
