using System;
using EasyLadders.Game.Infrastructure;
using EasyLadders.Game.Ladders;
using HarmonyLib;
using UBOAT.Game.Scene.Characters.Navigation;
using UBOAT.Game.Scene.Entities.NavMesh;
using UnityEngine;

namespace EasyLadders.Game.Patches
{
	/// <summary>
	/// Notes whether the local player's climb is currently in the ladder's reverse animation (end back to start).
	/// The mod itself never asks for it, but if anything else does (an older climb, another mod), playing that
	/// animation forwards means going back, and FppClimbInputPatch flips its value so W and S keep their meaning.
	/// Read-only.
	/// </summary>
	[HarmonyPatch(typeof(NavMeshLadder), "TraverseUpdate")]
	public static class LadderReverseAnimationPatch
	{
		public const string Id = "LadderReverseAnimation";

		private static Exception Cleanup(Exception ex)
		{
			return PatchGuard.Cleanup(Id, ex);
		}

		private static void Postfix(NavMeshNavigator navigator, int ___oppositeStateNameHash)
		{
			if (PatchGuard.Failed(Id))
				return;
			try
			{
				if (!LocalPlayer.IsLocalNavigator(navigator) || !navigator.IsOnOffMeshLink)
					return;
				Animator animator = navigator.Animator;
				LocalPlayer.NoteReverseAnimation(animator && animator.GetCurrentAnimatorStateInfo(0).fullPathHash == ___oppositeStateNameHash);
			}
			catch (Exception e)
			{
				PatchGuard.Fail(Id, e);
			}
		}
	}
}
