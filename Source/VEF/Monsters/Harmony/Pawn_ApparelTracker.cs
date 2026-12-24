using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace VEF.Monsters
{

    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public class VEF_Monsters_Pawn_ApparelTracker_Patches
    {

        public static void ApparelAdded(Pawn_ApparelTracker __instance, Apparel apparel, Pawn ___pawn)
        {
            Log.Message("Added");
            ResetApparelStatCache(___pawn, apparel);
            
        }

        public static void ApparelRemoved(Pawn_ApparelTracker __instance, Apparel apparel, Pawn ___pawn)
        {
            ResetApparelStatCache(___pawn, apparel);
        }

        public static void ResetApparelStatCache(Pawn pawn, Apparel apparel)
        {
            if (pawn == null || apparel == null)
                return;

            List<MonsterAttributeDef> attributes = apparel.MonsterAttributes?.attributes;
            if (attributes.NullOrEmpty()) return;

            foreach (MonsterAttributeDef attribute in attributes)
            {
                if (attribute.equippedStatOffsets != null)
                {
                    foreach (StatModifier modifier in attribute.equippedStatOffsets)
                    {
                        modifier.stat.Worker.ClearCacheForThing(pawn);
                    }
                }

                if (attribute.equippedStatFactors != null)
                {
                    foreach (StatModifier modifier in attribute.equippedStatFactors)
                    {
                        Log.Message("Resetting");
                        modifier.stat.Worker.ClearCacheForThing(pawn);
                    }
                }
            }
        }
    }

}
