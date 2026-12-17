using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using VEF.AnimalBehaviours;
using Verse;

namespace VEF.Monsters
{
    public static class MonsterAbilityEffects
    {
        private static readonly Color DirtColor = new Color(0.48f, 0.43f, 0.36f, 0.9f);
        private static readonly Color TailDirtColor = new Color(0.68f, 0.6f, 0.49f, 1f);


        public static void TailImpact(CompAbilityEffect_MonsterTelegraph comp, LocalTargetInfo target)
        {
            var pawn = comp.parent.pawn;
            if (!pawn.Spawned || !target.IsValid)
                return;
            var origin = pawn.Position.ToVector3Shifted();
            var direction = (target.Cell - pawn.Position).ToVector3().normalized;
            if (direction == Vector3.zero)
                direction = pawn.Rotation.FacingCell.ToVector3();
            float angle = direction.AngleFlat();
            float range = comp.ConeRange;

            var swish = comp.Props.tailSwishMote != null ? (Mote_MonsterTailSwish)ThingMaker.MakeThing(comp.Props.tailSwishMote) : (Mote_MonsterTailSwish)ThingMaker.MakeThing(InternalDefOf.VQEMH_Mote_TailSwish);
            swish.exactPosition = origin;
            swish.exactRotation = angle;
            swish.Scale = range * comp.Props.coneVisualScale / 0.43f;
            GenSpawn.Spawn(swish, pawn.Position, pawn.Map);

            var cone = comp.parent.CompOfType<CompAbilityConicalSpew>();
            var coneProps = (CompProperties_AbilityConicalSpew)cone.props;
            float spread = Mathf.Atan2(coneProps.lineWidthEnd * 0.5f, range) * Mathf.Rad2Deg;
            var distortion = comp.Props.tailDistortionMote != null ? (Mote_MonsterTailDistortion)ThingMaker.MakeThing(comp.Props.tailDistortionMote) : (Mote_MonsterTailDistortion)ThingMaker.MakeThing(InternalDefOf.VQEMH_Mote_TailDistortion);
            distortion.exactPosition = origin;
            distortion.exactRotation = angle;
            distortion.maxRadius = range * comp.Props.coneVisualScale;
            distortion.arcAngle = spread * 2f;
            GenSpawn.Spawn(distortion, pawn.Position, pawn.Map);
            const int dirtCount = 28;
            if (comp.Props.dirtShot)
            {
                for (int i = 0; i < dirtCount; i++)
                {
                    float dirtAngle = angle + Mathf.Lerp(-spread, spread, (i + Rand.Value) / dirtCount);
                    var dir = Quaternion.AngleAxis(dirtAngle, Vector3.up) * Vector3.forward;
                    var pos = origin + dir * Rand.Range(0.8f, Mathf.Max(0.8f, range * 0.35f));
                    DirtShot(pawn.Map, pos, dirtAngle, Rand.Range(1.8f, 2.8f), tailImpact: true, comp);
                }
            }


            if (!comp.Props.groundCracks)
                return;
            var cells = new List<IntVec3>(ReflectionCache.ConeCells(cone, target));
            int count = Mathf.Min(9, cells.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = Rand.Range(i, cells.Count);
                (cells[i], cells[pick]) = (cells[pick], cells[i]);
                if (!cells[i].Filled(pawn.Map))
                    Decal(pawn.Map, comp.Props.groundCracksFleck != null ? comp.Props.groundCracksFleck : InternalDefOf.VQEMH_GroundCrack, cells[i].ToVector3Shifted() + Gen.RandomHorizontalVector(0.2f), Rand.Range(0.8f, 1.5f), Rand.Range(0f, 360f));
            }
        }

        public static float FootprintScale(Pawn pawn)
        {
            return Mathf.Clamp(Mathf.Pow(pawn.BodySize, 1f / 3f) * 0.7f, 0.65f, 1.3f);
        }

        public static void ChargeStep(Map map, Vector3 position, Vector3 direction, bool left, float scale)
        {
            var side = new Vector3(direction.z, 0f, -direction.x);
            var foot = position + side * ((left ? -1f : 1f) * 0.32f * scale);
            float angle = direction.AngleFlat();
            Decal(map, InternalDefOf.VQEMH_MonsterFootprint, foot, scale, angle);
            for (int i = 0; i < 3; i++)
                Decal(map, InternalDefOf.VQEMH_TrampleRocks, foot + Gen.RandomHorizontalVector(0.9f * scale), Rand.Range(0.55f, 1f) * scale, Rand.Range(0f, 360f));
            for (int i = 0; i < 2; i++)
                DirtShot(map, foot + Gen.RandomHorizontalVector(0.2f), angle + Rand.Range(-22f, 22f), Rand.Range(0.7f, 1.2f) * scale);
        }

        public static void FlightWake(Map map, Vector3 position, Vector3 direction, float scale)
        {
            var data = FleckMaker.GetDataStatic(position - direction * 0.35f * scale, map, InternalDefOf.VQEMH_FlightWake, 0.65f * scale);
            data.rotation = direction.AngleFlat();
            data.velocityAngle = data.rotation + 180f;
            data.velocitySpeed = 1.5f;
            data.instanceColor = new Color(1f, 1f, 1f, 0.6f);
            CreateFleck(map, data);
        }

        public static void LandingEffects(Pawn pawn, Vector3 position, Map map)
        {
            var cell = position.ToIntVec3();
            if (!cell.InBounds(map) || cell.Fogged(map))
                return;

            ApplyLandingAttributeEffects(pawn, cell, map);

            float scale = FootprintScale(pawn);
            CreateFleck(map, FleckMaker.GetDataStatic(position, map, InternalDefOf.VQEMH_LandingShockwave, scale));

            var cells = new List<IntVec3>();
            foreach (var candidate in GenRadial.RadialCellsAround(cell, 1.7f * scale, true))
            {
                if (candidate.InBounds(map) && !candidate.Filled(map))
                {
                    cells.Add(candidate);
                }

            }

            int count = Mathf.Min(8, cells.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = Rand.Range(i, cells.Count);
                (cells[i], cells[pick]) = (cells[pick], cells[i]);
                Decal(map, InternalDefOf.VQEMH_LandingCrack, cells[i].ToVector3Shifted() + Gen.RandomHorizontalVector(0.15f), Rand.Range(0.8f, 1.3f) * scale, Rand.Range(0f, 360f));
            }

            if (map == Find.CurrentMap && Find.CameraDriver != null)
            {
                float distance = (cell - Find.CameraDriver.MapPosition).LengthHorizontal;
                float zoom = 1f - Mathf.Clamp01((Find.CameraDriver.ZoomRootSize - 11f) / 49f);
                float shake = LandingShake(scale, distance, zoom);
                if (shake > 0f)
                    Find.CameraDriver.shaker.DoShake(shake);
            }
        }

        private static void ApplyLandingAttributeEffects(Pawn pawn, IntVec3 cell, Map map)
        {
            CompMonsterWithAttributes comp = pawn.MonsterAttributes;
            if (comp?.attributes == null || comp.attributes.Count == 0) return;

            float maxRadius = 0f;

            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                if (attribute.hediffAfterJumping != null)
                {
                    pawn.health.AddHediff(attribute.hediffAfterJumping);
                }
                    
                if (attribute.damageAfterJumping != null || attribute.hediffToOthersAfterJumping != null) {
                    maxRadius = Mathf.Max(maxRadius, attribute.damageAfterJumpingRadius);
                }                  
            }

            if (maxRadius <= 0f) return;

            List<Thing> nearbyThings = new List<Thing>();

            foreach (IntVec3 candidateCell in GenRadial.RadialCellsAround(cell, maxRadius, true))
            {
                if (!candidateCell.InBounds(map)) continue;

                foreach (Thing thing in candidateCell.GetThingList(map))
                {
                    if (thing != pawn && !thing.Destroyed)
                    {
                        nearbyThings.Add(thing);
                    }                    
                }
            }

            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                float radius = attribute.damageAfterJumpingRadius;
                if (radius <= 0f) continue;

                foreach (Thing other in nearbyThings)
                {
                    if ((other.Position - cell).LengthHorizontal > radius) continue;

                    if (attribute.hediffToOthersAfterJumping != null && other is Pawn affectedPawn)
                    {
                        affectedPawn.health.AddHediff(attribute.hediffToOthersAfterJumping);
                    }                

                    if (attribute.damageAfterJumping != null && attribute.damageAfterJumpingAmount > 0f)
                    {
                        other.TakeDamage(new DamageInfo(attribute.damageAfterJumping,attribute.damageAfterJumpingAmount,instigator: pawn));
                    }
                }
            }
        }

        public static float LandingShake(float scale, float distance, float zoom)
        {
            return 0.12f * Mathf.Clamp(scale, 0.65f, 1.3f) * (1f - Mathf.Clamp01(distance / 28f)) * Mathf.Clamp01(zoom);
        }

        private static void DirtShot(Map map, Vector3 position, float angle, float scale, bool tailImpact = false, CompAbilityEffect_MonsterTelegraph comp = null)
        {
            var def = comp?.Props.dirtShotFleck!=null ? comp.Props.dirtShotFleck : tailImpact ? InternalDefOf.VQEMH_TailDirtShot : InternalDefOf.VQEMH_DirtShot;
            var data = FleckMaker.GetDataStatic(position, map, def, scale);
            data.instanceColor = tailImpact ? TailDirtColor : DirtColor;
            data.rotation = angle;
            data.velocityAngle = angle;
            data.velocitySpeed = tailImpact ? Rand.Range(5.5f, 8f) : Rand.Range(7f, 11f);
            CreateFleck(map, data);
        }

        public static void Decal(Map map, FleckDef def, Vector3 position, float scale, float angle)
        {
            var data = FleckMaker.GetDataStatic(position, map, def, scale);
            data.rotation = angle;
            CreateFleck(map, data);
        }

        private static void CreateFleck(Map map, FleckCreationData data)
        {
            var cell = data.spawnPosition.ToIntVec3();
            if (cell.InBounds(map) && !cell.Fogged(map))
                map.flecks.CreateFleck(data);
        }
    }
}
