using RimWorld;
using UnityEngine;
using Verse;

namespace VEF.Monsters
{
    public class SubEffecter_MonsterFlightWake : SubEffecter
    {
        private bool initialized;
        private Vector3 lastPosition;
        private int nextEmissionTick;

        public SubEffecter_MonsterFlightWake(SubEffecterDef def, Effecter parent) : base(def, parent) { }

        public override void SubTrigger(TargetInfo A, TargetInfo B, int overrideSpawnTick = -1, bool force = false)
        {
            UpdateWake(A);
        }

        public override void SubEffectTick(TargetInfo A, TargetInfo B)
        {
            UpdateWake(A);
        }

        private void UpdateWake(TargetInfo source)
        {
            if (!(source.Thing is PawnFlyer flyer) || !flyer.Spawned || flyer.FlyingPawn == null)
                return;
            var position = flyer.DrawPos.Yto0();
            var movement = position - lastPosition;
            lastPosition = position;
            if (!initialized)
            {
                initialized = true;
                return;
            }
            int tick = Find.TickManager.TicksGame;
            if (tick < nextEmissionTick || movement.sqrMagnitude < 0.0004f)
                return;
            nextEmissionTick = tick + 4;
            MonsterAbilityEffects.FlightWake(flyer.Map, position, movement.normalized, MonsterAbilityEffects.FootprintScale(flyer.FlyingPawn));
        }
    }
}
