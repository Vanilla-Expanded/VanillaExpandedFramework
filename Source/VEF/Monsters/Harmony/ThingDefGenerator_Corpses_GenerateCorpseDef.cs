using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using VEF.AnimalGenes;
using Verse;

namespace VEF.Monsters
{

    //This patch wouldn't work in OptionalFeatures

    [HarmonyPatch(typeof(ThingDefGenerator_Corpses), "GenerateCorpseDef")]
    public static class VEF_Monsters_ThingDefGenerator_Corpses_GenerateCorpseDef_Patch
    {
        [HarmonyPostfix]
        public static void HandleCorpses(ThingDef pawnDef, bool hotReload,ThingDef __result)
        {
            if (!hotReload && pawnDef.HasComp<CompMonsterWithAttributes>())
            {
                if (!__result.inspectorTabs.Contains(typeof(ITab_MonsterAttributes)))
                {
                    __result.inspectorTabs.Add(typeof(ITab_MonsterAttributes));
                }

            }



        }
    }


}