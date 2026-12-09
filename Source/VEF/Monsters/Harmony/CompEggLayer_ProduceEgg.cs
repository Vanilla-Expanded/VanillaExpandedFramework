using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public class VEF_Monsters_CompEggLayer_ProduceEgg_Patch
    {

        public static void ModifyEggs(CompEggLayer __instance, Pawn ___fertilizedBy, ref Thing __result)
        {
            CompHatcher compHatcher = __result.TryGetComp<CompHatcher>();
            if (compHatcher == null) { return; }

            Pawn mother = __instance.parent as Pawn;
            Pawn father = ___fertilizedBy;
            PawnKindDef pawn = compHatcher.Props.hatcherPawn;

            if (__result.MonsterAttributes is not CompMonsterWithAttributes comp) return;
            if (mother?.MonsterAttributes is not CompMonsterWithAttributes compMother) return;

            List<MonsterAttributeDef> motherAttributes = compMother.attributes;
            List<MonsterAttributeDef> fatherAttributes = father?.MonsterAttributes?.attributes;

            foreach (MonsterAttributeDef attribute in comp.attributes.ToList())
            {
                MonsterAttributeUtility.RemoveAttribute(comp, attribute);
            }

            if (fatherAttributes.NullOrEmpty())
            {
                foreach (MonsterAttributeDef motherAttribute in motherAttributes)
                {
                    MonsterAttributeUtility.AddAttribute(comp, motherAttribute);
                }
            }
            List<string> collatedTags = new List<string>();

            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                collatedTags.AddRange(attribute.attributeTags);
            }
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Body, 1);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Head, comp.Props.headAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Tail, comp.Props.tailAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Attachment, comp.Props.attachmentAmount);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Wings, 1);
            MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Leather, 1);

            // average number of Misc attributes possessed by the parents, otherwise the offspring tend to accumulate the maximum!
            int motherMiscCount = motherAttributes.Count(x => x.category == InternalDefOf.VQEMH_Misc);
            int fatherMiscCount = fatherAttributes.Count(x => x.category == InternalDefOf.VQEMH_Misc);

            int targetMiscCount = (int)Math.Round((motherMiscCount + fatherMiscCount) / 2f, MidpointRounding.AwayFromZero);
            int currentMiscCount = comp.attributes.Count(x => x.category == InternalDefOf.VQEMH_Misc);

            int miscToInherit = Math.Min(targetMiscCount - currentMiscCount, comp.Props.maxAmountOfAttributes - comp.attributes.Count);

            if (miscToInherit > 0)
            {
                MonsterAttributeUtility.InheritAttributes(comp, motherAttributes, fatherAttributes, collatedTags, x => x.category == InternalDefOf.VQEMH_Misc, miscToInherit);
            }

            comp.attributesGenerated = true;

        }
    }
}
