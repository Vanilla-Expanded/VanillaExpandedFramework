using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures


    public class VEF_Monsters_StatWorker_GetValueUnfinalized_Patch
    {

        public static void ApplyStatModifiers(StatDef ___stat, StatRequest req, ref float __result)
        {
            Thing thing = req.Thing as Thing;
            if (thing != null)
            {
                if (thing.MonsterAttributes is CompMonsterWithAttributes comp)
                {

                    List<MonsterAttributeDef> attributeListForReading = comp.attributes;
                    if (!comp.attributes.NullOrEmpty())
                    {

                        for (int num = 0; num < attributeListForReading.Count; num++)
                        {
                            __result += attributeListForReading[num].statOffsets.GetStatOffsetFromList(___stat);
                            if (attributeListForReading[num].conditionalStatAffecters != null)
                            {
                                for (int i = 0; i < attributeListForReading[num].conditionalStatAffecters.Count; i++)
                                {
                                    ConditionalStatAffecter conditionalStatAffecter = attributeListForReading[num].conditionalStatAffecters[i];
                                    if (conditionalStatAffecter.Applies(req))
                                    {
                                        __result += conditionalStatAffecter.statOffsets.GetStatOffsetFromList(___stat);
                                    }
                                }
                            }


                            __result *= attributeListForReading[num].statFactors.GetStatFactorFromList(___stat);
                            if (attributeListForReading[num].conditionalStatAffecters != null)
                            {
                                for (int i = 0; i < attributeListForReading[num].conditionalStatAffecters.Count; i++)
                                {
                                    ConditionalStatAffecter conditionalStatAffecter = attributeListForReading[num].conditionalStatAffecters[i];
                                    if (conditionalStatAffecter.Applies(req))
                                    {
                                        __result *= conditionalStatAffecter.statFactors.GetStatFactorFromList(___stat);
                                    }
                                }
                            }



                        }
                    }


                }
                Pawn pawn = req.Thing as Pawn;
                // Apparel attribute modifiers.
                if (pawn?.apparel?.WornApparel != null)
                {
                    foreach (Apparel apparel in pawn.apparel.WornApparel)
                    {
                        var attributes = apparel.MonsterAttributes?.attributes;

                        if (attributes.NullOrEmpty())
                            continue;

                        foreach (MonsterAttributeDef attribute in attributes)
                        {
                            if (!attribute.equippedStatOffsets.NullOrEmpty())
                            {
                                __result += attribute.equippedStatOffsets.GetStatOffsetFromList(___stat);
                            }

                            if (!attribute.equippedStatFactors.NullOrEmpty())
                            {
                                __result *= attribute.equippedStatFactors.GetStatFactorFromList(___stat);
                            }
                        }
                    }
                }

            }

        }
    }
}