using HarmonyLib;
using VEF.AestheticScaling;
using Verse;

namespace VEF.Genes
{
	[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.Notify_HediffChanged))]
	public static class Pawn_HealthTracker_Notify_HediffChanged_Patch
	{
		public static void Postfix(Pawn ___pawn) => ___pawn.ScalingDataField().MarkDirty();
	}
}
