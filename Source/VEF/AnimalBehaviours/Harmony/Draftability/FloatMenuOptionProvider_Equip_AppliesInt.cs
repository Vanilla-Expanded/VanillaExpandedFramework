using HarmonyLib;
using RimWorld;
using System.Reflection;
using Verse;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Verse.AI;
using RimWorld.Planet;

namespace VEF.AnimalBehaviours
{


    [HarmonyPatch(typeof(FloatMenuOptionProvider_Equip))]
    [HarmonyPatch("AppliesInt")]
    public static class VanillaExpandedFramework_FloatMenuOptionProvider_Equip_AppliesInt_Patch
    {
        [HarmonyPostfix]
        public static void NoWeaponEquipping(FloatMenuContext context, ref bool __result)
        {
            if (context.FirstSelectedPawn.draftableAnimal && !context.FirstSelectedPawn.weaponWieldingAnimal)
            {
                __result = false;
            }

        }
    }
}
