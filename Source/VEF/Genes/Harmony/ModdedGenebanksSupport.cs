using System.Collections.Generic;
using RimWorld;
using Verse;

namespace VEF.Genes;

public static class ModdedGenebanksSupport
{
	public static bool IsNonVanillaGeneBank(Thing thing)
	{
		if (thing.def == ThingDefOf.GeneBank)
		{
			return false;
		}
		return thing.HasComp<CompGenepackContainer>() && thing.def.HasModExtension<GeneBankExtension>();
	}

	public static IEnumerable<Genepack> PacksInBeaconRange(Map map, ITrader trader)
	{
		HashSet<Genepack> yielded = [];
		foreach (var beacon in Building_OrbitalTradeBeacon.AllPowered(map))
		{
			foreach (var cell in beacon.TradeableCells)
			{
				var things = cell.GetThingList(map);
				for (var i = 0; i < things.Count; i++)
				{
					var thing = things[i];
					if (!IsNonVanillaGeneBank(thing) || !TradeUtility.PlayerSellableNow(thing, trader))
					{
						continue;
					}
					var container = thing.TryGetComp<CompGenepackContainer>();
					foreach (var pack in container.ContainedGenepacks)
					{
						if (yielded.Add(pack))
						{
							yield return pack;
						}
					}
				}
			}
		}
	}

	public static IEnumerable<Genepack> PacksInReachableBanks(Pawn_TraderTracker tracker)
	{
		HashSet<Genepack> yielded = [];
		var buildings = ReflectionCache.traderPawn(tracker).Map.listerBuildings.allBuildingsColonist;
		for (var i = 0; i < buildings.Count; i++)
		{
			var building = buildings[i];
			if (!IsNonVanillaGeneBank(building) || !ReflectionCache.traderReachableForTrade(tracker, building))
			{
				continue;
			}
			var container = building.TryGetComp<CompGenepackContainer>();
			foreach (var pack in container.ContainedGenepacks)
			{
				if (yielded.Add(pack))
				{
					yield return pack;
				}
			}
		}
	}

	public static IEnumerable<Thing> DedupeAndAppend(IEnumerable<Thing> result, IEnumerable<Thing> appended)
	{
		HashSet<Thing> yielded = [];
		foreach (var thing in result)
		{
			yielded.Add(thing);
			yield return thing;
		}
		foreach (var thing in appended)
		{
			if (yielded.Add(thing))
			{
				yield return thing;
			}
		}
	}
}
