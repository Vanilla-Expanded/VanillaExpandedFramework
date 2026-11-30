using HarmonyLib;
using VEF.AestheticScaling;
using Verse;

namespace VEF.Genes
{
	[HarmonyPatch(typeof(Pawn), nameof(Pawn.PostMapInit))]
	public static class Pawn_PostMapInit_Patch
	{
		public static void Postfix(Pawn __instance) => __instance.ScalingDataField().RegenerateCache();
	}
}
