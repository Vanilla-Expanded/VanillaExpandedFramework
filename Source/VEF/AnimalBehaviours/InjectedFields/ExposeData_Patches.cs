using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;
using RimWorld;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace VEF.AnimalBehaviours
{

    public static class ExposeData_Patches
    {

        // This may not be needed

        /*[HarmonyPatch(typeof(Pawn))]
        [HarmonyPatch(nameof(Pawn.ExposeData))]
        public static class VEF_AnimalBehaviours_Pawn_ExposeData_Patches
        {

            public static void Postfix(Pawn __instance)
            {
                var draftableAnimal = __instance.draftableAnimal;
                Scribe_Values.Look(ref draftableAnimal, nameof(draftableAnimal));


            }

        }*/

    }

}
