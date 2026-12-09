using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;
namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public static class VEF_Monsters_RaceProperties_SpecialDisplayStats_Patch
    {
        public static IEnumerable<StatDrawEntry> Postfix(IEnumerable<StatDrawEntry> __result, ThingDef parentDef, StatRequest req)
        {
            Pawn pawn = req.Pawn ?? req.Thing as Pawn;
            CompMonsterWithAttributes comp = pawn?.MonsterAttributes;

            foreach (StatDrawEntry entry in __result)
            {
                if (comp != null && comp.Props.useProceduralDescription && entry.category == StatCategoryDefOf.BasicsPawn && entry.DisplayPriorityWithinCategory == 4205)
                {
                    entry.SetReportText(comp.Description);
                }

                yield return entry;
            }
        }
    }
}
