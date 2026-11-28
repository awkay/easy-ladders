using System;

namespace EasyLadders.Game.Infrastructure
{
	/// <summary>
	/// Fail-safes for the Harmony patches.
	///
	/// Apply time: Harmony's PatchAll stops at the first patch class whose target cannot be found (a game update
	/// renamed a method), leaving every later class unpatched. Each patch class therefore declares
	/// <code>private static Exception Cleanup(Exception ex) { return PatchGuard.Cleanup("Id", ex); }</code>
	/// Returning null swallows the exception: that class stays vanilla, the failure is logged, PatchAll goes on.
	///
	/// Run time: a patch body that throws is switched off for the rest of the session (<see cref="Failed"/>) and
	/// the game carries on with vanilla behaviour for that part.
	/// </summary>
	public static class PatchGuard
	{
		private static readonly System.Collections.Generic.HashSet<string> failed = new System.Collections.Generic.HashSet<string>();
		private static readonly System.Collections.Generic.HashSet<string> notApplied = new System.Collections.Generic.HashSet<string>();

		/// <summary>Patch classes that could not be applied this run.</summary>
		public static int NotAppliedCount { get; private set; }

		public static Exception Cleanup(string patchId, Exception exception)
		{
			if (exception == null)
				return null;
			NotAppliedCount++;
			notApplied.Add(patchId);
			ModLog.Error("patch " + patchId + " (not applied) threw; that part stays vanilla", exception);
			return null;
		}

		/// <summary>True once <paramref name="patchId"/> has thrown at run time.</summary>
		public static bool Failed(string patchId)
		{
			return failed.Count != 0 && failed.Contains(patchId);
		}

		/// <summary>True if <paramref name="patchId"/> could not be applied or has failed at run time.</summary>
		public static bool Unavailable(string patchId)
		{
			return notApplied.Contains(patchId) || Failed(patchId);
		}

		/// <summary>Records a run-time failure: logged once, then the patch body is skipped for the session.</summary>
		public static void Fail(string patchId, Exception exception)
		{
			if (failed.Add(patchId))
				ModLog.Error("patch " + patchId + " threw and falls back to vanilla behaviour for this session", exception);
		}
	}
}
