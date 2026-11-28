using System.Collections.Generic;
using EasyLadders.Game.Infrastructure;
using UBOAT.Game.Scene.Characters.Activators;
using UBOAT.Game.Scene.Entities.NavMesh;
using UnityEngine;
using UnityEngine.AI;
using GameActivator = UBOAT.Game.Scene.Characters.Activators.Activator;

namespace EasyLadders.Game.Ladders
{
	/// <summary>A ladder activator the mod knows about, with the components it needs cached.</summary>
	public sealed class LadderEntry
	{
		public LadderActivatorFPP Activator;
		public OffMeshLink Link;
		public NavMeshLadder Ladder;
		public int Id;
		public bool Described;

		/// <summary>The point a walking player arrives at: the link's start transform, or the link itself.</summary>
		public Transform StartPoint
		{
			get
			{
				if (!Link)
					return null;
				Transform start = Link.startTransform;
				return start ? start : Link.transform;
			}
		}
	}

	/// <summary>
	/// Every first-person ladder activator (LadderActivatorFPP) in the loaded scenes, kept current through the
	/// game's own Activator.ActivatorEnabled / ActivatorDisabled events. One activator = one direction of one
	/// ladder (each physical ladder has an "up" and a "down" activator and link).
	/// </summary>
	public static class LadderRegistry
	{
		private static readonly List<LadderEntry> entries = new List<LadderEntry>();
		private static readonly Dictionary<OffMeshLink, NavMeshLadder> laddersByLink = new Dictionary<OffMeshLink, NavMeshLadder>();
		private static float nextRescan;

		public static List<LadderEntry> Entries
		{
			get
			{
				Prune();
				return entries;
			}
		}

		public static void Install()
		{
			GameActivator.ActivatorEnabled -= OnEnabled;
			GameActivator.ActivatorEnabled += OnEnabled;
			GameActivator.ActivatorDisabled -= OnDisabled;
			GameActivator.ActivatorDisabled += OnDisabled;
		}

		/// <summary>
		/// Fallback if the events were missed (should not happen: the mod loads before the game scene): with no
		/// ladder known, look the activators up directly, at most every few seconds.
		/// </summary>
		public static void EnsurePopulated()
		{
			if (entries.Count != 0 || Time.unscaledTime < nextRescan)
				return;
			nextRescan = Time.unscaledTime + 5f;
			LadderActivatorFPP[] found = Object.FindObjectsOfType<LadderActivatorFPP>();
			for (int i = 0; i < found.Length; i++)
				Add(found[i]);
			if (found.Length != 0)
				ModLog.Debug("ladder registry filled by lookup: " + found.Length + " activators");
		}

		/// <summary>The NavMeshLadder of a link, or null (bulkhead hatches and doors are links too).</summary>
		public static NavMeshLadder LadderOf(OffMeshLink link)
		{
			if (!link)
				return null;
			NavMeshLadder ladder;
			if (!laddersByLink.TryGetValue(link, out ladder) || !ladder)
			{
				ladder = link.GetComponent<NavMeshLadder>();
				if (laddersByLink.Count > 256)
					laddersByLink.Clear();
				laddersByLink[link] = ladder;
			}
			return ladder;
		}

		/// <summary>The link that goes back the other way (the ladder's other direction), or null.</summary>
		public static OffMeshLink ReverseOf(OffMeshLink link)
		{
			if (!link || !link.endTransform)
				return null;
			return link.endTransform.GetComponent<OffMeshLink>();
		}

		private static void OnEnabled(GameActivator activator)
		{
			LadderActivatorFPP ladder = activator as LadderActivatorFPP;
			if (ladder != null)
				Add(ladder);
		}

		private static void OnDisabled(GameActivator activator)
		{
			LadderActivatorFPP ladder = activator as LadderActivatorFPP;
			if (ladder == null)
				return;
			for (int i = entries.Count - 1; i >= 0; i--)
				if (ReferenceEquals(entries[i].Activator, ladder))
					entries.RemoveAt(i);
		}

		private static void Add(LadderActivatorFPP activator)
		{
			if (!activator)
				return;
			for (int i = 0; i < entries.Count; i++)
				if (ReferenceEquals(entries[i].Activator, activator))
					return;
			OffMeshLink link = activator.OffMeshLink;
			entries.Add(new LadderEntry
			{
				Activator = activator,
				Link = link,
				Ladder = LadderOf(link),
				Id = activator.GetInstanceID(),
			});
		}

		private static void Prune()
		{
			for (int i = entries.Count - 1; i >= 0; i--)
				if (!entries[i].Activator || !entries[i].Link)
					entries.RemoveAt(i);
		}
	}
}
