using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.Monsters
{
    public static class MonsterAbilityTargeting
    {

        public static void LockWarmupTarget(Verb_CastAbility verb)
        {
            var stance = verb.WarmupStance;
            if (stance == null || !verb.CurrentTarget.IsValid)
                return;

            LocalTargetInfo tile = new LocalTargetInfo(verb.CurrentTarget.Cell);
            ReflectionCache.CurrentTarget(verb) = tile;
            stance.focusTarg = tile;

            var job = verb.CasterPawn.CurJob;
            if (job != null && job.verbToUse == verb && job.ability == verb.ability)
                job.targetA = tile;
        }
    }


}
