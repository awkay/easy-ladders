using System;

namespace EasyLadders.Game.Infrastructure
{
	/// <summary>
	/// Declares a call a transpiler anchors on: the patched method must contain exactly <see cref="Count"/> calls
	/// to <see cref="DeclaringType"/>::<see cref="Method"/>. ./verify checks this against the game's IL
	/// (tools/PatchVerifier, CallAnchorCheck), and the transpiler itself refuses to change anything if the count
	/// differs at run time.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
	public sealed class ExpectedCallAttribute : Attribute
	{
		public ExpectedCallAttribute(string declaringType, string method, int count)
		{
			DeclaringType = declaringType;
			Method = method;
			Count = count;
		}

		public string DeclaringType { get; private set; }

		public string Method { get; private set; }

		public int Count { get; private set; }
	}
}
