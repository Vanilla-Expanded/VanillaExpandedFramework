using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.AI;

namespace VEF.Monsters
{

    public class WorkGiver_HunterHuntMonster : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            foreach (Designation designation in pawn.Map.designationManager.SpawnedDesignationsOfDef(DesignationDefOf.Hunt))
            {
                yield return designation.target.Thing;
            }
        }

        public override Danger MaxPathDanger(Pawn pawn)
        {
            return Danger.Deadly;
        }

        private bool HasUnlockedWorkGiver(Pawn pawn)
        {
            CompMonsterWithAttributes comp = pawn.MonsterAttributes;

            return comp != null && comp.HasUnlockedWorkGiver(def);
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !HasUnlockedWorkGiver(pawn) || !pawn.Map.designationManager.AnySpawnedDesignationOfDef(DesignationDefOf.Hunt);
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (pawn.MonsterAttributes == null)
            {
                return false;
            }

            if (!(t is Pawn prey) || !prey.AnimalOrWildMan() || prey == pawn || prey.BodySize > 1)
            {
                return false;
            }

            if (!pawn.CanReserve(t, 1, -1, null, forced))
            {
                return false;
            }

            if (pawn.Map.designationManager.DesignationOn(t, DesignationDefOf.Hunt) == null)
            {
                return false;
            }

            if (!pawn.CanReach(t, PathEndMode.Touch, Danger.Deadly))
            {
                return false;
            }

            if (pawn.TryGetAttackVerb(prey)?.IsMeleeAttack != true)
            {
                return false;
            }

            if (HistoryEventUtility.IsKillingInnocentAnimal(pawn, prey) && !new HistoryEvent(HistoryEventDefOf.KilledInnocentAnimal, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job())
            {
                return false;
            }

            if (pawn.Ideo != null && pawn.Ideo.IsVeneratedAnimal(prey) && !new HistoryEvent(HistoryEventDefOf.HuntedVeneratedAnimal, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job())
            {
                return false;
            }

            return true;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(InternalDefOf.VQEMH_MonsterHunt, t);
        }
    }

}
