using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using Verse;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public static class VEF_Monsters_Hediff_Pregnant_DoBirthSpawn_Patch
    {
       
        public static IEnumerable<CodeInstruction> AddAttributes(IEnumerable<CodeInstruction> codeInstructions)
        {
            var codes = codeInstructions.ToList();
            var adjustAttributesTargetMethod = AccessTools.Method(typeof(TaleRecorder), "RecordTale");
            var adjustAttributesMethod = AccessTools.Method(typeof(VEF_Monsters_Hediff_Pregnant_DoBirthSpawn_Patch), "AdjustAttributes");

            for (var i = 0; i < codes.Count; i++)
            {
                if (i > 0 && codes[i - 1].opcode == OpCodes.Call && codes[i - 1].OperandIs(adjustAttributesTargetMethod))
                {
                    yield return codes[i];
                    yield return new CodeInstruction(OpCodes.Ldloc_2);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return new CodeInstruction(OpCodes.Call, adjustAttributesMethod);
                }
                else
                {
                    yield return codes[i];
                }
            }
        }

        public static void AdjustAttributes(Pawn pawn, Pawn mother, Pawn father)
        {
            CompMonsterWithAttributes comp = pawn?.MonsterAttributes;
            CompMonsterWithAttributes compMother = mother?.MonsterAttributes;

            if (comp == null || compMother == null)
            {
                return;
            }

            // Remove all attributes except the body
            foreach (MonsterAttributeDef attribute in comp.attributes.ToList())
            {
                if (attribute.category != InternalDefOf.VQEMH_Body)
                {
                    MonsterAttributeUtility.RemoveAttribute(comp, attribute);
                }
            }

            CompMonsterWithAttributes compFather = father?.MonsterAttributes;

            // If there is no father, inherit all the mother's attributes
            if (compFather == null)
            {
                foreach (MonsterAttributeDef attribute in compMother.attributes)
                {
                    if (attribute.category != InternalDefOf.VQEMH_Body)
                    {
                        MonsterAttributeUtility.AddAttribute(comp, attribute);
                    }
                }

                return;
            }

            List<MonsterAttributeDef> motherAttributes = compMother.attributes;
            List<MonsterAttributeDef> fatherAttributes = compFather.attributes;

            List<string> collatedTags = new List<string>();

            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                collatedTags.AddRange(attribute.attributeTags);
            }

            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Head, comp.Props.headAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Tail, comp.Props.tailAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_EssentialAttachment, comp.Props.attachmentAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Attachment, comp.Props.attachmentAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Wings, 1);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Leather, 1);

            // Average number of Misc attributes possessed by the parents,
            // otherwise the offspring tend to accumulate the maximum!
            int motherMiscCount = motherAttributes.Count(x => x.category == InternalDefOf.VQEMH_Misc);
            int fatherMiscCount = fatherAttributes.Count(x => x.category == InternalDefOf.VQEMH_Misc);

            int targetMiscCount = (int)Math.Round((motherMiscCount + fatherMiscCount) / 2f, MidpointRounding.AwayFromZero);
            int currentMiscCount = comp.attributes.Count(x => x.category == InternalDefOf.VQEMH_Misc);

            int miscToInherit = Math.Min(targetMiscCount - currentMiscCount, comp.Props.maxAmountOfAttributes - comp.attributes.Count);

            if (miscToInherit > 0)
            {
                // Prioritize Misc attributes shared by both parents
                List<MonsterAttributeDef> sharedMiscAttributes = motherAttributes.Where(x => x.category == InternalDefOf.VQEMH_Misc && fatherAttributes.Contains(x))
                .Where(x => !comp.attributes.Contains(x) && collatedTags.ContainsNone(x.exclusionTags)).Distinct().InRandomOrder().ToList();

                foreach (MonsterAttributeDef attribute in sharedMiscAttributes)
                {
                    if (miscToInherit <= 0)
                    {
                        break;
                    }

                    MonsterAttributeUtility.AddAttribute(comp, attribute);
                    collatedTags.AddRange(attribute.attributeTags);
                    miscToInherit--;
                }

                // Fill remaining slots with other parental Misc attributes
                if (miscToInherit > 0)
                {
                    MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Misc, miscToInherit);
                }
            }
            comp.hasGeneratedName = false;
            MonsterNameUtility.EnsureName(comp);
            comp.attributesGenerated = true;
        }


    }
}