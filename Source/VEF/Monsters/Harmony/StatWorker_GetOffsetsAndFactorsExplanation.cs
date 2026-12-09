using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;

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
                if (pawn?.MonsterAttributes is CompMonsterWithAttributes comp)
                {

                    bool flag2 = false;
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
            }
        }
    }
}