using System;
using System.Collections.Generic;
using EasyLadders.Game.Infrastructure;
using UBOAT.Game.Scene.Characters;
using UBOAT.Game.Scene.Characters.Actions;
using UBOAT.Game.Scene.Characters.Activators;
using UBOAT.Game.Scene.Characters.Skills;

namespace EasyLadders.Game.Ladders
{
	/// <summary>
	/// Starts a climb exactly the way a click on the ladder does in first person: the activator's own
	/// LadderUseActionFPP template, Duplicate, IsDirectPlayerOrder, ActionQueue.PreStartAction, AddCharacter for the
	/// impersonated character, ActionQueue.ResetAndAddPreStarted. The mod never sets an off-mesh link or moves the
	/// character itself, so everything that watches the vanilla action path (including multiplayer mods) sees an
	/// ordinary player click.
	/// </summary>
	public static class ClimbStarter
	{
		private static readonly List<CharacterActionInfo> infos = new List<CharacterActionInfo>();

		/// <summary>A start is awaiting ActionQueue.PreStartAction.</summary>
		public static bool Pending { get; private set; }

		/// <summary>
		/// The activator's climb action for this character if the game would let the player click it now, else null.
		/// Mirrors the click path's checks: action state at least Utility, CanStartNormalActions, nothing pre-starting.
		/// </summary>
		public static CharacterAction UsableTemplate(PlayableCharacter character, LadderActivatorFPP activator)
		{
			if (!character || !activator || !activator.isActiveAndEnabled)
				return null;
			infos.Clear();
			activator.GetActionInfos(infos, character, ActionContext.Normal, true);
			CharacterAction template = null;
			for (int i = 0; i < infos.Count; i++)
			{
				if (infos[i].ActionTemplate is LadderUseActionFPP)
				{
					template = infos[i].ActionTemplate;
					break;
				}
			}
			infos.Clear();
			if (template == null)
				return null;
			if (template.GetState(activator, character, false, true, ActionContext.Normal).ActionState < ActionState.Utility)
				return null;
			return template;
		}

		/// <summary>Starts the climb; false if the game would not start it now.</summary>
		public static bool TryStart(PlayableCharacter character, LadderActivatorFPP activator, string how)
		{
			if (Pending || !character)
				return false;
			ActionQueue queue = character.ActionQueue;
			if (queue == null || queue.PreStartingAction != null || !character.CanStartNormalActions())
				return false;
			CharacterAction template = UsableTemplate(character, activator);
			if (template == null)
				return false;
			CharacterAction action = template.Duplicate(activator);
			action.IsDirectPlayerOrder = true;
			ModLog.Debug("starting " + (activator.LeadsUp ? "climb up" : "climb down") + " at " + activator.name + " (" + how + ")");
			Run(character, queue, action);
			return true;
		}

		private static async void Run(PlayableCharacter character, ActionQueue queue, CharacterAction action)
		{
			Pending = true;
			try
			{
				bool ok = await queue.PreStartAction(action);
				if (!ok || !character)
					return;
				if (character.IsImpersonated)
					action.AddCharacter(character);
				if (action.Stage != CharacterActionStage.Completed)
					queue.ResetAndAddPreStarted(action);
			}
			catch (Exception e)
			{
				ModLog.ErrorOnce("climb-start", "starting a ladder climb failed", e);
			}
			finally
			{
				Pending = false;
			}
		}
	}
}
