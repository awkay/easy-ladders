using System;

namespace EasyLadders.Core.Climb
{
	/// <summary>
	/// Geometry in the character's own frame: x = right, y = up, z = forward. The game side converts the ladder's
	/// start point into that frame, so these functions never deal with world axes or virtual scenes.
	/// </summary>
	public static class LadderGeometry
	{
		/// <summary>Distance in the character's horizontal plane.</summary>
		public static float HorizontalDistance(float localX, float localZ)
		{
			return (float)Math.Sqrt(localX * localX + localZ * localZ);
		}

		/// <summary>
		/// Angle in degrees (0..180) between straight ahead and the direction to a point at (localX, localZ).
		/// A point exactly at the character's feet counts as straight ahead (0).
		/// </summary>
		public static float FacingAngle(float localX, float localZ)
		{
			if (localX == 0f && localZ == 0f)
				return 0f;
			double degrees = Math.Atan2(localX, localZ) * (180.0 / Math.PI);
			return (float)Math.Abs(degrees);
		}
	}
}
