using HarmonyLib;
using RimWorld;
using System.Reflection;
using Verse;
using Verse.AI;

namespace VEF.AnimalBehaviours
{
  

    public class JobGiver_AIAnimalAbilityFight : JobGiver_AIAbilityFight
    {

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!pawn.Drafted || pawn.abilities == null)
            {
                return null;
            }

            foreach (Ability ability in pawn.abilities.AllAbilitiesForReading)
            {
                if (ability.verb == null || !ability.def.aiCanUse || !ability.verb.verbProps.requireLineOfSight)
                {
                    continue;
                }

                ReflectionCache.AbilityField(this) = ability.def;

                Job job = base.TryGiveJob(pawn);

                ReflectionCache.AbilityField(this) = null;

                if (job != null)
                {
                    return job;
                }
            }

            return null;
        }
    }
}
