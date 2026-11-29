using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace VEF.AnimalBehaviours
{
    public class CompProperties_AbilityExplosion_Extended: CompProperties_AbilityEffect
    {
        public DamageDef damageDef;

        public int damageAmount = -1;

        public float armorPenetration = -1f;

        public SoundDef soundExplode;

        public float explosionRadius;

        public bool doExplosionVFX = true;

        public ThingDef preExplosionSpawnThingDef;

        public float preExplosionSpawnChance = 1f;

        public int preExplosionSpawnThingCount = 1;

        public ThingDef postExplosionSpawnThingDef;

        public ThingDef postExplosionSpawnThingDefWater;

        public float postExplosionSpawnChance = 1f;

        public int postExplosionSpawnThingCount = 1;

        public GasType? postExplosionGasType;

        public float? postExplosionGasRadiusOverride = null;

        public int postExplosionGasAmount = 255;

        public bool ignoreCausingPawn = false;

        public float excludeRadius = 0f;

        public bool applyDamageToExplosionCellsNeighbors;

        public float explosionChanceToStartFire;

        public bool explosionDamageFalloff;

        public float screenShakeFactor = 1f;

        public ThingDef preExplosionSpawnSingleThingDef;

        public ThingDef postExplosionSpawnSingleThingDef;

        public bool doSoundEffects = true;

        public CompProperties_AbilityExplosion_Extended()
        {
            compClass = typeof(CompAbilityEffect_Explosion_Extended);
        }
    }

}

