using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.AnimalBehaviours
{
    /*This Harmony Prefix avoids the creature trying to eat normal food
    */
    [HarmonyPatch(typeof(JobGiver_GetFood))]
    [HarmonyPatch("TryGiveJob")]
    public static class VanillaExpandedFramework_JobGiver_GetFood_GetPriority_Patch
    {
        [HarmonyPrefix]
        public static bool StopEatingThings(Pawn pawn)
        {
          
            bool flagIsCreatureWeirdEater = pawn.weirdEaterAnimal;

            if (flagIsCreatureWeirdEater)
            {
               
                return false;
            }
            else return true;


        }
    }
}
