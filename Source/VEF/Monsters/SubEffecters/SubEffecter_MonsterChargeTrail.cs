using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEF.Monsters
{


    public class SubEffecter_MonsterChargeTrail : SubEffecter
    {
        private readonly MonsterChargeTrailTracker tracker = new MonsterChargeTrailTracker();
        private readonly Action<Vector3, Vector3, bool> emitStep;
        private Map map;
        private float scale;

        public SubEffecter_MonsterChargeTrail(SubEffecterDef def, Effecter parent) : base(def, parent)
        {
            emitStep = EmitStep;
        }

        public override void SubTrigger(TargetInfo A, TargetInfo B, int overrideSpawnTick = -1, bool force = false)
        {
            UpdateTrail(A);
        }

        public override void SubEffectTick(TargetInfo A, TargetInfo B)
        {
            UpdateTrail(A);
        }

        private void UpdateTrail(TargetInfo source)
        {
            if (!(source.Thing is PawnFlyer flyer) || !flyer.Spawned || flyer.FlyingPawn == null)
                return;
            map = flyer.Map;
            scale = MonsterAbilityEffects.FootprintScale(flyer.FlyingPawn);
            var position = flyer.DrawPos.Yto0();
            var direction = (flyer.DestinationPos.Yto0() - position).normalized;
            if (direction == Vector3.zero)
                direction = flyer.Rotation.FacingCell.ToVector3();
            tracker.Advance(position, direction, 0.9f * scale, emitStep);
        }

        private void EmitStep(Vector3 position, Vector3 direction, bool left)
        {
            MonsterAbilityEffects.ChargeStep(map, position, direction, left, scale);
        }
    }
}
