using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.Genes;

[HarmonyPatch(typeof(TradeUtility), nameof(TradeUtility.AllLaunchableThingsForTrade))]
public static class TradeUtility_AllLaunchableThingsForTrade_Patch
{
	public static IEnumerable<Thing> Postfix(IEnumerable<Thing> __result, Map map, ITrader trader)
	{
		if (ModsConfig.BiotechActive is false)
		{
			return __result;
		}
		return ModdedGenebanksSupport.DedupeAndAppend(__result, ModdedGenebanksSupport.PacksInBeaconRange(map, trader));
	}
}
