using PipeSystem;
using RimWorld;
using System;
using System.Linq;
using Verse;

namespace VEF.Buildings
{
    public class CompDamageEffects : ThingComp
    {
        private bool leavingsGenerated;
        private CompProperties_DamageEffects Props => (CompProperties_DamageEffects)props;

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            if (Props.sprayBlood && totalDamageDealt > 0f && parent.Spawned)
            {
                SprayBlood(parent.Map);
            }

            if (Props.filthDef != null)
            {
                int remaining = Props.filthCount;
                var cells = GenRadial.RadialCellsAround(parent.Position, Props.filthRadius, true).Where(cell => cell.InBounds(parent.Map) && cell.Walkable(parent.Map)).InRandomOrder().ToList();
                while (remaining > 0)
                {
                    int before = remaining;
                    foreach (IntVec3 cell in cells)
                    {
                        if (remaining <= 0)
                        {
                            break;
                        }

                        if (FilthMaker.TryMakeFilth(cell, parent.Map, Props.filthDef))
                        {
                            remaining--;
                        }

                    }

                    if (remaining == before)
                    {
                        break;
                    }
                }
            }
            if (!Props.resourceDefs.NullOrEmpty() && Rand.Chance(Props.resourceDropChanceOnDamage))
            {
                foreach (ThingDefCountClass thingDefCountClass in Props.resourceDefs)
                {

                    if (thingDefCountClass.count > 0)
                    {
                        Thing thing = ThingMaker.MakeThing(thingDefCountClass.thingDef);
                        thing.stackCount = thingDefCountClass.count;
                        if (!GenPlace.TryPlaceThing(thing, parent.Position, parent.Map, ThingPlaceMode.Near))
                        {
                            thing.Destroy(DestroyMode.Vanish);
                        }
                    }
                }
            }

        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            if (previousMap == null || leavingsGenerated || (mode != DestroyMode.KillFinalize && mode != DestroyMode.Deconstruct))
                return;

            leavingsGenerated = true;

            if (Props.sprayBlood && mode == DestroyMode.KillFinalize)
            {
                SprayBlood(previousMap);
            }
                      
        }

        private void SprayBlood(Map map)
        {
            TargetInfo target = new TargetInfo(parent.Position, map);
            Effecter effecter = InternalDefOf.Damage_HitFlesh.Spawn();
            effecter.Trigger(target, target);
            effecter.Cleanup();
            FilthMaker.TryMakeFilth(parent.Position, map, ThingDefOf.Filth_Blood);
        }
    }
}
