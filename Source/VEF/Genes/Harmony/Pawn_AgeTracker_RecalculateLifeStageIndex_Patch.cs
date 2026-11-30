using HarmonyLib;
using VEF.AestheticScaling;
using Verse;

namespace VEF.Genes
{
	[HarmonyPatch(typeof(Pawn_AgeTracker), "RecalculateLifeStageIndex")]
	public static class Pawn_AgeTracker_RecalculateLifeStageIndex_Patch
	{
		public static void Postfix(Pawn ___pawn) => ___pawn.ScalingDataField().MarkDirty();
	}
}
