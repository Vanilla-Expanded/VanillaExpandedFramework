using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Text;
using Verse;
using static Unity.IO.LowLevel.Unsafe.AsyncReadManagerMetrics;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public class VEF_Monsters_StatWorker_GetOffsetsAndFactorsExplanation_Patch
    {
        public static string whitespace = "";

        public static void ApplyStatModifiersExplanations(StatDef ___stat, StatRequest req, StringBuilder sb, StatWorker __instance)
        {
            Pawn pawn = req.Thing as Pawn;
            if (pawn != null)
            {
                bool flag2 = false;
                if (pawn?.MonsterAttributes is CompMonsterWithAttributes comp)
                {
                    
                    List<MonsterAttributeDef> attributeListForReading = comp.attributes;
                    for (int i = 0; i < attributeListForReading.Count; i++)
                    {
                        float statOffsetFromList3 = attributeListForReading[i].statOffsets.GetStatOffsetFromList(___stat);
                        if (statOffsetFromList3 != 0f)
                        {
                            if (!flag2)
                            {
                                sb.AppendLine(whitespace + "VQEMH_StatsReport_Attributes".Translate());
                                flag2 = true;
                            }
                            sb.AppendLine(whitespace + "    " + attributeListForReading[i].LabelCap + ": " + __instance.ValueToString(statOffsetFromList3, finalized: false, ToStringNumberSense.Offset));
                        }

                        float statFactorFromList3 = attributeListForReading[i].statFactors.GetStatFactorFromList(___stat);
                        if (statFactorFromList3 != 1f)
                        {
                            if (!flag2)
                            {
                                sb.AppendLine(whitespace + "VQEMH_StatsReport_Attributes".Translate());
                                flag2 = true;
                            }
                            sb.AppendLine(whitespace + "    " + attributeListForReading[i].LabelCap + ": " + __instance.ValueToString(statFactorFromList3, finalized: false, ToStringNumberSense.Factor));
                        }

                        if (!attributeListForReading[i].conditionalStatAffecters.NullOrEmpty())
                        {
                            for (int j = 0; j < attributeListForReading[i].conditionalStatAffecters.Count; j++)
                            {
                                ConditionalStatAffecter conditionalStatAffecter = attributeListForReading[i].conditionalStatAffecters[j];
                                if (conditionalStatAffecter.statOffsets != null)
                                {
                                    float statOffsetFromList = conditionalStatAffecter.statOffsets.GetStatOffsetFromList(___stat);
                                    if (statOffsetFromList != 0 && conditionalStatAffecter.Applies(StatRequest.For(pawn)))
                                    {
                                        sb.AppendLine(whitespace + "    " + attributeListForReading[i].LabelCap + " (" + conditionalStatAffecter.Label + "): " + ___stat.ValueToString(statOffsetFromList, ToStringNumberSense.Offset, finalized: false));
                                    }
                                }

                                if (conditionalStatAffecter.statFactors != null)
                                {
                                    float statFactorFromList = conditionalStatAffecter.statFactors.GetStatFactorFromList(___stat);
                                    if (statFactorFromList != 1 && conditionalStatAffecter.Applies(StatRequest.For(pawn)))
                                    {
                                        sb.AppendLine(whitespace + "    " + attributeListForReading[i].LabelCap + " (" + conditionalStatAffecter.Label + "): " + ___stat.ValueToString(statFactorFromList, ToStringNumberSense.Factor, finalized: false));
                                    }
                                }
                            }
                        }
                    }
                }

                // Apparel attribute explanations.
                if (pawn?.apparel?.WornApparel != null)
                {
                    foreach (Apparel apparel in pawn.apparel.WornApparel)
                    {
                        List<MonsterAttributeDef> apparelAttributes = apparel.MonsterAttributes?.attributes;
                        if (apparelAttributes.NullOrEmpty())
                            continue;

                        for (int i = 0; i < apparelAttributes.Count; i++)
                        {
                            MonsterAttributeDef attribute = apparelAttributes[i];
                            string label = apparel.LabelCap + " (" + attribute.LabelCap + ")";

                            float statOffset = attribute.equippedStatOffsets.GetStatOffsetFromList(___stat);
                            if (statOffset != 0f)
                            {
                                if (!flag2)
                                {
                                    sb.AppendLine(whitespace + "VQEMH_StatsReport_Apparel".Translate());
                                    flag2 = true;
                                }
                                sb.AppendLine(whitespace + "    " + label + ": " + __instance.ValueToString(statOffset, finalized: false, ToStringNumberSense.Offset));
                            }

                            float statFactor = attribute.equippedStatFactors.GetStatFactorFromList(___stat);
                            if (statFactor != 1f)
                            {
                                if (!flag2)
                                {
                                    sb.AppendLine(whitespace + "VQEMH_StatsReport_Apparel".Translate());
                                    flag2 = true;
                                }
                                sb.AppendLine(whitespace + "    " + label + ": " + __instance.ValueToString(statFactor, finalized: false, ToStringNumberSense.Factor));
                            }
                        }
                    }
                }
            }
        }
    }
}