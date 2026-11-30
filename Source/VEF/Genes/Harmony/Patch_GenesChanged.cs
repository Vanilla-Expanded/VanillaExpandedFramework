using HarmonyLib;
using RimWorld;
using Verse;
using VEF.AestheticScaling;

namespace VEF.Genes
{
	[HarmonyPatch(typeof(Pawn_GeneTracker), "Notify_GenesChanged")]
	public static class VanillaExpandedFramework_Notify_GenesChanged_Patch
	{
		public static void Postfix(Pawn_GeneTracker __instance)
		{
			__instance.pawn.ScalingDataField().MarkDirty();
		}
	}

	[HarmonyPatch(typeof(Pawn), nameof(Pawn.SpawnSetup))]
	public static class VanillaExpandedFramework_Pawn_SpawnSetup_Patch
	{
		public static void Postfix(Pawn __instance, bool respawningAfterLoad)
		{
			if (respawningAfterLoad is false)
			{
				__instance.ScalingDataField().RegenerateCache();
			}
		}
	}
}
