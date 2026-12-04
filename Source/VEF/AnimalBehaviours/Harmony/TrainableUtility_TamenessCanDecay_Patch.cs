using HarmonyLib;
using RimWorld;
using Verse;
using System;

namespace VEF.AnimalBehaviours
{

    [HarmonyPatch(typeof(TrainableUtility))]
    [HarmonyPatch("TamenessCanDecay")]
    [HarmonyPatch(new Type[] { typeof(Pawn) })]
    public static class VanillaExpandedFramework_TrainableUtility_TamenessCanDecay_Patch
    {
        [HarmonyPrefix]
        public static bool RemoveTamenessDecayCheck(Pawn pawn)

        {
            if (StaticCollectionsClass.IsNoTamingDecayAnimal(pawn.def))
            {
                return false;

            }
            else return true;
        }
    }

    [HarmonyPatch(typeof(TrainableUtility))]
    [HarmonyPatch("TamenessCanDecay")]
    [HarmonyPatch(new Type[] { typeof(ThingDef) })]
    public static class VanillaExpandedFramework_TrainableUtility_TamenessCanDecay_ForThingDef_Patch
    {
        [HarmonyPrefix]
        public static bool RemoveTamenessDecayCheck(ThingDef def)

        {
            if (StaticCollectionsClass.IsNoTamingDecayAnimal(def))
            {
                return false;

            }
            else return true;
        }
    }


}
