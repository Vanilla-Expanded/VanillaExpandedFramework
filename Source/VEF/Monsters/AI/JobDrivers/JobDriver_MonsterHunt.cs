using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.AI;

namespace VEF.Monsters
{

    public class JobDriver_MonsterHunt : JobDriver
    {
        private bool firstHit = true;

        private const int MaxHuntTicks = 5000;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref firstHit, "firstHit", false);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(condition =>
            {
                Map.attackTargetsCache.UpdateTarget(pawn);
            });

            yield return Toils_General.DoAtomic(() =>
            {
                Map.attackTargetsCache.UpdateTarget(pawn);
            });

            Action hitAction = () =>
            {
                Pawn prey = job.targetA.Pawn;

                if (prey == null || prey.Dead)
                {
                    return;
                }

                bool surpriseAttack = firstHit && !prey.IsColonist;

                if (pawn.meleeVerbs.TryMeleeAttack(prey, job.verbToUse, surpriseAttack))
                {
                    Map.attackTargetsCache.UpdateTarget(pawn);
                    firstHit = false;
                }
            };

            Toil toil = Toils_Combat.FollowAndMeleeAttack(TargetIndex.A, hitAction)
                .FailOnDespawnedOrNull(TargetIndex.A)
                .FailOn(() => job.targetA.Pawn == null || job.targetA.Pawn.Dead)
                .FailOn(() =>
                    Find.TickManager.TicksGame > startTick + MaxHuntTicks &&
                    (job.targetA.Cell - pawn.Position).LengthHorizontalSquared > 4f);

            yield return toil;
        }
    }

}
