using HarmonyLib;
using Verse;
using VEF;
using VEF.AestheticScaling;

namespace VEF.Genes
{
    /// <summary>
    /// 
    /// </summary>
    [HarmonyPatch(typeof(Pawn_AgeTracker), "GrowthPointsPerDayAtLearningLevel")] //"LearnRateFactor"
    public static class VanillaExpandedFramework_GrowthPointPerDayAtLearningLevel_Patch
    {
		public static void Postfix(ref float __result, Pawn ___pawn)
		{
			__result *= ___pawn.ComputedScalingData().growthPointMultiplier;
		}
    }
}
