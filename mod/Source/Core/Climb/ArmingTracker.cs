using System.Collections.Generic;

namespace EasyLadders.Core.Climb
{
	/// <summary>
	/// Stops a walk-into climb from firing again the moment the player gets off a ladder. Getting off (at the far
	/// end, or by backing off) leaves the player standing on a start point: the reverse direction's at the end, the
	/// same ladder's when backing off. Those ladders are disarmed until the player has moved clearly away from them
	/// or changed deck; other ladders nearby stay armed.
	/// </summary>
	public sealed class ArmingTracker
	{
		private readonly HashSet<int> disarmed = new HashSet<int>();

		public int DisarmedCount
		{
			get { return disarmed.Count; }
		}

		public void Disarm(int id)
		{
			disarmed.Add(id);
		}

		public bool IsArmed(int id)
		{
			return !disarmed.Contains(id);
		}

		/// <summary>Re-arms a disarmed ladder once the player is beyond <paramref name="rearmDistance"/> or off its level.</summary>
		public void Observe(int id, float horizontalDistance, float verticalOffset, float rearmDistance)
		{
			if (disarmed.Count == 0 || !disarmed.Contains(id))
				return;
			bool offLevel = verticalOffset > StartRules.LevelTolerance || verticalOffset < -StartRules.LevelTolerance;
			if (offLevel || horizontalDistance > rearmDistance)
				disarmed.Remove(id);
		}

		/// <summary>Forgets every disarmed ladder not in <paramref name="present"/> (left the scene, or switched off).</summary>
		public void RetainOnly(ICollection<int> present)
		{
			if (disarmed.Count == 0)
				return;
			disarmed.RemoveWhere(id => !present.Contains(id));
		}

		/// <summary>Forgets a ladder that no longer exists (scene unloaded).</summary>
		public void Forget(int id)
		{
			disarmed.Remove(id);
		}

		public void Clear()
		{
			disarmed.Clear();
		}
	}
}
