using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using VEF.AnimalBehaviours;
using Verse;

namespace VEF.Monsters
{
    public class ReflectionCache
    {

        public static readonly Func<CompAbilityConicalSpew, LocalTargetInfo, List<IntVec3>> ConeCells =
        AccessTools.MethodDelegate<Func<CompAbilityConicalSpew, LocalTargetInfo, List<IntVec3>>>(AccessTools.Method(typeof(CompAbilityConicalSpew), "AffectedCells"));

        public static readonly AccessTools.FieldRef<Verb, LocalTargetInfo> CurrentTarget = AccessTools.FieldRefAccess<Verb, LocalTargetInfo>("currentTarget");


    }
}
