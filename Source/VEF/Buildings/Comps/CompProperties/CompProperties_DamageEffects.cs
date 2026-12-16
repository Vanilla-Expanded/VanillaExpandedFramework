using System.Collections.Generic;
using Verse;

namespace VEF.Buildings
{
    public class CompProperties_DamageEffects : CompProperties
    {
        public ThingDef filthDef;
        public int filthCount;
        public float filthRadius = 2f;
        public float resourceDropChanceOnDamage = 1f;
        public List<ThingDefCountClass> resourceDefs;
        public bool sprayBlood;

        public CompProperties_DamageEffects()
        {
            compClass = typeof(CompDamageEffects);
        }
    }
}
