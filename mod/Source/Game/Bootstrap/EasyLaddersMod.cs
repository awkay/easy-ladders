using System;
using DWS.Common.InjectionFramework;
using EasyLadders.Core.Common;
using EasyLadders.Game.Infrastructure;
using EasyLadders.Game.Ladders;
using EasyLadders.Game.Settings;
using HarmonyLib;
using UBOAT.Game;
using UnityEngine.SceneManagement;

namespace EasyLadders.Game.Bootstrap
{
	/// <summary>
	/// Entry point. The game creates the first IUserMod in the compiled mod and calls OnLoaded() once, before the
	/// main scene loads. Every step is isolated: an exception is logged and later steps still run.
	/// </summary>
	public sealed class EasyLaddersMod : IUserMod
	{
		private static bool loaded;

		public void OnLoaded()
		{
			if (loaded)
				return;
			loaded = true;

			ModLog.Info(ModInfo.Describe() + " loaded.");
			Step("settings", SettingsStore.LoadOrCreate);
			Step("ladder registry", LadderRegistry.Install);
			Step("harmony", () => new Harmony(ModInfo.HarmonyId).PatchAll());
			if (PatchGuard.NotAppliedCount == 0)
				ModLog.Info("Harmony patches applied.");
			else
				ModLog.Warn("Harmony patches applied; " + PatchGuard.NotAppliedCount + " could not be applied and stay vanilla (see \"(not applied)\" lines).");
			Step("scene events", SubscribeSceneEvents);
		}

		private static void SubscribeSceneEvents()
		{
			SceneEventsListener.OnSceneAwake -= OnSceneAwake;
			SceneEventsListener.OnSceneAwake += OnSceneAwake;
		}

		/// <summary>Fills our static [Inject] fields with the scene singletons (game input, time compression).</summary>
		private static void OnSceneAwake(Scene scene)
		{
			Step("inject on scene awake (" + scene.name + ")", () => InjectionFramework.Instance.InjectIntoAssembly(typeof(EasyLaddersMod).Assembly));
		}

		private static void Step(string name, Action action)
		{
			try
			{
				action();
			}
			catch (Exception e)
			{
				ModLog.Error("bootstrap step \"" + name + "\" failed", e);
			}
		}
	}
}
