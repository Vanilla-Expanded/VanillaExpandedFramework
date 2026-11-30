using HarmonyLib;
using RimWorld;
using VEF.AestheticScaling;

namespace VEF.Genes
{
	[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelChanged))]
	public static class Pawn_ApparelTracker_Notify_ApparelChanged_Patch
	{
		public static void Postfix(Pawn_ApparelTracker __instance) => __instance.pawn.ScalingDataField().MarkDirty();
	}
}
