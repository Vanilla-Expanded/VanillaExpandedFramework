using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.Monsters;

// This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures
public static class VEF_Monsters_StatDef_PopulateMutableStats_Patch
{
    public static void Postfix(HashSet<StatDef> ___mutableStats)
    {
        if (___mutableStats == null)
        {
            Log.Error("[VEF.Monsters] Trying to mark relevant stats as mutable, but the mutable stat hash set is null.");
            return;
        }

        foreach (var attribute in DefDatabase<MonsterAttributeDef>.AllDefsListForReading)
        {
            if (attribute == null)
                continue;

            AddStatsFromModifiers(attribute.statOffsets);
            AddStatsFromModifiers(attribute.statFactors);

            // Apparel attribute modifiers.
            AddStatsFromModifiers(attribute.equippedStatOffsets);
            AddStatsFromModifiers(attribute.equippedStatFactors);

            if (attribute.conditionalStatAffecters != null)
            {
                foreach (var statAffecter in attribute.conditionalStatAffecters)
                {
                    AddStatsFromModifiers(statAffecter.statOffsets);
                    AddStatsFromModifiers(statAffecter.statFactors);
                }
            }
        }

        void AddStatsFromModifiers(List<StatModifier> mods)
        {
            if (mods != null)
                ___mutableStats.AddRange(mods.Select(mod => mod.stat));
        }
    }
}