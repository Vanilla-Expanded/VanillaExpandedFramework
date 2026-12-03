using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace VEF.AnimalBehaviours
{
    public class CompProperties_AbilityLaunchProjectile_Multiple : CompProperties_AbilityEffect
    {
        public ThingDef projectileDef;
        public int burstShotCount = 1;
        public int ticksBetweenBurstShots = 1;
        public bool preventFriendlyFire;
        public bool soundEveryShot = true;

        public CompProperties_AbilityLaunchProjectile_Multiple()
        {
            compClass = typeof(CompAbilityEffect_LaunchProjectile_Multiple);
        }
    }
}
