using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEF.AnimalBehaviours
{
    public class CompAbilityEffect_Explosion_Extended : CompAbilityEffect
    {
        private new CompProperties_AbilityExplosion_Extended Props => (CompProperties_AbilityExplosion_Extended)props;

        private Pawn Pawn => parent.pawn;

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            if (Pawn?.Map == null)
                return false;

            foreach (IntVec3 cell in GenRadial.RadialCellsAround(Pawn.Position, Props.explosionRadius, true))
            {
                List<Thing> thingList = cell.GetThingList(Pawn.Map);

                for (int i = 0; i < thingList.Count; i++)
                {
                    if (thingList[i] is Pawn otherPawn &&
                        otherPawn != Pawn &&
                        otherPawn.HostileTo(Pawn))
                    {
                        return true;
                    }
                }
            }

            return false;
        }


        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            int num = Props.damageAmount;
            float num2 = Props.armorPenetration;
            if (num == -1)
            {
                num = Props.damageDef.defaultDamage;
            }
            if (Mathf.Approximately(num2, -1f))
            {
                num2 = Props.damageDef.defaultArmorPenetration;
            }
            IntVec3 position = Pawn.Position;
            Map mapHeld = Pawn.MapHeld;
            float explosionRadius = Props.explosionRadius;
            DamageDef damageDef = Props.damageDef;
            Pawn pawn = Pawn;
            int damAmount = num;
            float armorPenetration = num2;
            SoundDef soundExplode = Props.soundExplode;
            ThingDef weapon = parent.verb?.EquipmentSource?.def;
            ThingDef postExplosionSpawnThingDef = Props.postExplosionSpawnThingDef;
            ThingDef postExplosionSpawnThingDefWater = Props.postExplosionSpawnThingDefWater;
            float postExplosionSpawnChance = Props.postExplosionSpawnChance;
            int postExplosionSpawnThingCount = Props.postExplosionSpawnThingCount;
            GasType? postExplosionGasType = Props.postExplosionGasType;
            float? postExplosionGasRadiusOverride = Props.postExplosionGasRadiusOverride;
            int postExplosionGasAmount = Props.postExplosionGasAmount;
            ThingDef preExplosionSpawnThingDef = Props.preExplosionSpawnThingDef;
            float preExplosionSpawnChance = Props.preExplosionSpawnChance;
            int preExplosionSpawnThingCount = Props.preExplosionSpawnThingCount;
            bool applyDamageToExplosionCellsNeighbors = Props.applyDamageToExplosionCellsNeighbors;
            float explosionChanceToStartFire = Props.explosionChanceToStartFire;
            bool explosionDamageFalloff = Props.explosionDamageFalloff;
            float expolosionPropagationSpeed = Props.damageDef.expolosionPropagationSpeed;
            float screenShakeFactor = Props.screenShakeFactor;
            bool doExplosionVFX = Props.doExplosionVFX;
            ThingDef preExplosionSpawnSingleThingDef = Props.preExplosionSpawnSingleThingDef;
            ThingDef postExplosionSpawnSingleThingDef = Props.postExplosionSpawnSingleThingDef;
            List<Thing> ignoredThings = null;
            if (Props.ignoreCausingPawn)
            {
                ignoredThings = new List<Thing>() { pawn };
            }
            float excludeRadius = Props.excludeRadius;
            bool doSoundEffects = Props.doSoundEffects;
            GenExplosion.DoExplosion(position, mapHeld, explosionRadius, damageDef, pawn, damAmount, armorPenetration, soundExplode, weapon, null, null, postExplosionSpawnThingDef,
                postExplosionSpawnChance, postExplosionSpawnThingCount, postExplosionGasType, postExplosionGasRadiusOverride, postExplosionGasAmount, applyDamageToExplosionCellsNeighbors,
                preExplosionSpawnThingDef, preExplosionSpawnChance, preExplosionSpawnThingCount, explosionChanceToStartFire, explosionDamageFalloff, null, ignoredThings, null, doExplosionVFX,
                expolosionPropagationSpeed, excludeRadius, doSoundEffects, postExplosionSpawnThingDefWater, screenShakeFactor, null, null, postExplosionSpawnSingleThingDef, preExplosionSpawnSingleThingDef);
        }
    }
}