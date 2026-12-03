using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;
using Verse.Sound;

namespace VEF.AnimalBehaviours
{

    public class CompAbilityEffect_LaunchProjectile_Multiple : CompAbilityEffect
    {
        public new CompProperties_AbilityLaunchProjectile_Multiple Props => (CompProperties_AbilityLaunchProjectile_Multiple)props;

        private LocalTargetInfo burstTarget;
        private int remainingShots;
        private int ticksUntilNextShot;
        private bool preventFriendlyFire;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            remainingShots = 0;

            Pawn pawn = parent.pawn;
            if (Props.projectileDef == null || pawn?.Map == null)
            {
                return;
            }

            preventFriendlyFire = Props.preventFriendlyFire;

            FireProjectile(pawn, target);

            remainingShots = Props.burstShotCount - 1;

            if (remainingShots > 0)
            {
                burstTarget = target;
                ticksUntilNextShot = Props.ticksBetweenBurstShots;
            }
        }

        public override void CompTick()
        {
            if (remainingShots <= 0)
            {
                return;
            }

            Pawn pawn = parent.pawn;

            if (pawn == null || pawn.Dead || pawn.Map == null)
            {
                remainingShots = 0;
                return;
            }

            ticksUntilNextShot--;

            if (ticksUntilNextShot > 0)
            {
                return;
            }

            FireProjectile(pawn, burstTarget);

            remainingShots--;

            if (remainingShots > 0)
            {
                ticksUntilNextShot = Props.ticksBetweenBurstShots;
            }
        }

        private void FireProjectile(Pawn pawn, LocalTargetInfo target)
        {
            if (target.HasThing && target.Thing.Map != pawn.Map)
            {
                return;
            }

            ThingDef projectileDef = Props.projectileDef;
            if (projectileDef == null)
            {
                return;
            }
            
            VerbProperties verbProps = parent.verb.verbProps;
            if (verbProps.soundCast != null && (remainingShots == Props.burstShotCount - 1 || Props.soundEveryShot))
            {
                verbProps.soundCast.PlayOneShot(new TargetInfo(pawn.Position, pawn.MapHeld));
            }
            ShootLine resultingLine = new ShootLine(pawn.Position, target.Cell);

            Projectile projectile = (Projectile)GenSpawn.Spawn(projectileDef, pawn.Position, pawn.Map);

            if (verbProps.ForcedMissRadius > 0.5f)
            {
                float forcedMissRadius = verbProps.ForcedMissRadius;
                forcedMissRadius *= verbProps.GetForceMissFactorFor(null, pawn);

                float adjustedRadius = VerbUtility.CalculateAdjustedForcedMiss(forcedMissRadius, target.Cell - pawn.Position);

                if (adjustedRadius > 0.5f)
                {
                    int maxExclusive = GenRadial.NumCellsInRadius(adjustedRadius);
                    IntVec3 forcedMissTarget = target.Cell + GenRadial.RadialPattern[Rand.Range(0, maxExclusive)];

                    if (forcedMissTarget != target.Cell)
                    {
                        ProjectileHitFlags hitFlags = ProjectileHitFlags.NonTargetWorld;

                        if (Rand.Chance(0.5f))
                        {
                            hitFlags = ProjectileHitFlags.All;
                        }

                        projectile.Launch(pawn, pawn.DrawPos, forcedMissTarget, target, hitFlags, preventFriendlyFire);
                        return;
                    }
                }
            }

            ShotReport shotReport = ShotReport.HitReportFor(pawn, parent.verb, target);
            Thing randomCoverToMissInto = shotReport.GetRandomCoverToMissInto();
            ThingDef targetCoverDef = randomCoverToMissInto?.def;

            if (verbProps.canGoWild && !Rand.Chance(shotReport.AimOnTargetChance_IgnoringPosture))
            {
                bool flyOverhead = projectileDef.projectile.flyOverhead;
                resultingLine.ChangeDestToMissWild(shotReport.AimOnTargetChance_StandardTarget, flyOverhead, pawn.Map);

                ProjectileHitFlags hitFlags = ProjectileHitFlags.NonTargetWorld;

                if (Rand.Chance(0.5f))
                {
                    hitFlags |= ProjectileHitFlags.NonTargetPawns;
                }

                projectile.Launch(pawn, pawn.DrawPos, resultingLine.Dest, target, hitFlags, preventFriendlyFire, null, targetCoverDef);
                return;
            }

            if (target.Thing != null && target.Thing.def.CanBenefitFromCover && !Rand.Chance(shotReport.PassCoverChance))
            {
                ProjectileHitFlags hitFlags = ProjectileHitFlags.NonTargetWorld | ProjectileHitFlags.NonTargetPawns;

                projectile.Launch(pawn, pawn.DrawPos, randomCoverToMissInto, target, hitFlags, preventFriendlyFire, null, targetCoverDef);
                return;
            }

            ProjectileHitFlags projectileHitFlags = ProjectileHitFlags.IntendedTarget | ProjectileHitFlags.NonTargetPawns;

            if (!target.HasThing || target.Thing.def.Fillage == FillCategory.Full)
            {
                projectileHitFlags |= ProjectileHitFlags.NonTargetWorld;
            }

            if (target.Thing != null)
            {
                projectile.Launch(pawn, pawn.DrawPos, target, target, projectileHitFlags, preventFriendlyFire);
            }
            else
            {
                projectile.Launch(pawn, pawn.DrawPos, resultingLine.Dest, target, projectileHitFlags, preventFriendlyFire);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();

            Scribe_TargetInfo.Look(ref burstTarget, "burstTarget");
            Scribe_Values.Look(ref remainingShots, "remainingShots", 0);
            Scribe_Values.Look(ref ticksUntilNextShot, "ticksUntilNextShot", 0);
            Scribe_Values.Look(ref preventFriendlyFire, "preventFriendlyFire", false);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return target.Pawn != null;
        }
    }
}

