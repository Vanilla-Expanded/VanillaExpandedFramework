using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;
using Waylith.Math;

namespace VEF.Monsters
{

    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public class VEF_Monsters_Pawn_ButcherProducts_Patch
    {
        
        public static IEnumerable<Thing> AddAdditionalButcherProducts(IEnumerable<Thing> values, Pawn __instance, float efficiency)
        {
            foreach (var thing in values) yield return thing;

            if (__instance?.MonsterAttributes is CompMonsterWithAttributes comp)
            {
                foreach (MonsterAttributeDef attribute in comp.attributes)
                {
                    if (attribute.leatherOverride != null)
                    {
                        int num2 = GenMath.RoundRandom(__instance.GetStatValue(StatDefOf.LeatherAmount) * efficiency);
                        if (num2 > 0)
                        {
                            Thing thing2 = ThingMaker.MakeThing(attribute.leatherOverride);
                            thing2.stackCount = num2;
                            yield return thing2;
                        }
                    }
                    if (!attribute.extraButcherProducts.NullOrEmpty() && Rand.Chance(attribute.chanceForExtraButcherProducts))
                    {
                        foreach (ThingDefCountClass thingDefCountClass in attribute.extraButcherProducts)
                        {
                            float num = attribute.scaleButcherProductsByMeatAmount ? __instance.GetStatValue(StatDefOf.MeatAmount) / 140 * efficiency : efficiency;
                            if (num > 0)
                            {
                                int count = Mathf.Max(1, (int)(thingDefCountClass.count * num));
                                Thing thing = ThingMaker.MakeThing(thingDefCountClass.thingDef);
                                thing.stackCount = count;
                                yield return thing;
                            }
                        }
                    }
                }
            }
        }
        [HarmonyPostfix]
        public static IEnumerable<Thing> MeatOverride(IEnumerable<Thing> __result, Pawn __instance)
        {
            CompMonsterWithAttributes comp = __instance.MonsterAttributes;

            ThingDef originalMeatDef = __instance.RaceProps.meatDef;
            ThingDef meatOverride = comp?.attributes.FirstOrDefault(x => x.meatDefOverride != null)?.meatDefOverride;

            foreach (Thing thing in __result)
            {
                if (meatOverride != null && thing.def == originalMeatDef)
                {
                    Thing replacement = ThingMaker.MakeThing(meatOverride);
                    replacement.stackCount = thing.stackCount;
                    thing.Destroy();
                    yield return replacement;
                }
                else
                {
                    yield return thing;
                }
            }
        }
    }
}