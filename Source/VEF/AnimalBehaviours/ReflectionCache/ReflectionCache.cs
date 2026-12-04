using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;



namespace VEF.AnimalBehaviours
{
    public class ReflectionCache
    {
        public static readonly AccessTools.FieldRef<Pawn, Pawn_DrawTracker> drawer =
           AccessTools.FieldRefAccess<Pawn, Pawn_DrawTracker>(AccessTools.Field(typeof(Pawn), "drawer"));

        public static readonly AccessTools.FieldRef<JobGiver_AIAbilityFight, AbilityDef> AbilityField =
           AccessTools.FieldRefAccess<JobGiver_AIAbilityFight, AbilityDef>("ability");

    }
}
