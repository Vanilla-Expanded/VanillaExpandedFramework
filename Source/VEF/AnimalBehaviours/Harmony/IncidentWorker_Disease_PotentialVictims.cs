using System.Collections.Generic;
using Verse;
using RimWorld;
using HarmonyLib;

namespace VEF.AnimalBehaviours
{

    [HarmonyPatch(typeof(IncidentWorker_Disease))]
    [HarmonyPatch("PotentialVictims")]

    public static class VanillaExpandedFramework_IncidentWorker_Disease_PotentialVictims_Patch
    {

        public static IEnumerable<Pawn> Postfix(IEnumerable<Pawn> values)
        {
            List<Pawn> resultingList = new List<Pawn>();

            foreach (Pawn pawn in values)
            {
                if (!pawn.noDiseaseAnimal)
                {
                    resultingList.Add(pawn);
                }
            }
            return resultingList;           
           
        }

    }

}
