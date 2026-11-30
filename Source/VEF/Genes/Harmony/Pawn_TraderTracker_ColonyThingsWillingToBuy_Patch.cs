using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.Genes;

[HarmonyPatch(typeof(Pawn_TraderTracker), nameof(Pawn_TraderTracker.ColonyThingsWillingToBuy))]
public static class Pawn_TraderTracker_ColonyThingsWillingToBuy_Patch
{
	public static IEnumerable<Thing> Postfix(IEnumerable<Thing> __result, Pawn_TraderTracker __instance)
	{
		if (ModsConfig.BiotechActive is false)
		{
			return __result;
		}
		return ModdedGenebanksSupport.DedupeAndAppend(__result, ModdedGenebanksSupport.PacksInReachableBanks(__instance));
	}
}