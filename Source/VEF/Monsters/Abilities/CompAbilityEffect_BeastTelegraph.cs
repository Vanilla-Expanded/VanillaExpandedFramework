using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using VEF.AnimalBehaviours;
using Verse;
using Verse.Noise;
using static UnityEngine.GraphicsBuffer;

namespace VEF.Monsters
{
    public class CompProperties_MonsterTelegraph : CompProperties_AbilityEffect
    {
        public MonsterTelegraphShape shape;
        public ThingDef aimMote;
        public ThingDef warmupMote;
        public float radius = 0.75f;
        public float coneVisualScale = 0.85f;
        public float warmupLineWidth = 0.8f;
        public float warmupLineLengthFactor = 1f;
        public float warmupLineMaxLength = -1f;
        public bool lockTargetTile = true;
        public bool tailSwish;
        public ThingDef tailSwishMote;
        public ThingDef tailDistortionMote;
        public bool dirtShot = true;
        public FleckDef dirtShotFleck;
        public bool groundCracks;
        public FleckDef groundCracksFleck;
        public FleckDef finalAbilityFleck;
        public int finalFleckRadius = 3;

        public CompProperties_MonsterTelegraph()
        {
            compClass = typeof(CompAbilityEffect_MonsterTelegraph);
        }
    }

    public class CompAbilityEffect_MonsterTelegraph : CompAbilityEffect
    {
        private Stance_Warmup trackedStance;
        private int warmupStartedTick = -1;
        private int warmupDurationTicks;
        private Mote_MonsterTelegraph aimMote;
        private Mote_MonsterTelegraph warmupMote;
        private Mote_MonsterCastBubble castBubble;

        public new CompProperties_MonsterTelegraph Props => (CompProperties_MonsterTelegraph)props;
        public float Progress => MonsterTelegraphUtility.Progress(trackedStance?.ticksLeft ?? 0, warmupDurationTicks);
        public bool Active => parent.pawn.Spawned && !parent.pawn.Dead && !parent.pawn.Downed
            && trackedStance != null && parent.verb.WarmupStance == trackedStance
            && parent.verb.CurrentTarget.IsValid
            && (!parent.verb.CurrentTarget.HasThing ||
                (parent.verb.CurrentTarget.Thing.Spawned && parent.verb.CurrentTarget.Thing.Map == parent.pawn.Map));

        public override void CompTick()
        {
            var stance = parent.verb.WarmupStance;
            if (stance == null || !parent.pawn.Spawned || parent.pawn.Dead || parent.pawn.Downed)
            {
                Cleanup();
                return;
            }

            if (stance != trackedStance)
            {
                if (Props.lockTargetTile)
                {
                    MonsterAbilityTargeting.LockWarmupTarget((Verb_CastAbility)parent.verb);
                }

                DestroyMotes();
                if (warmupStartedTick != stance.startedTick || warmupDurationTicks <= 0)
                {
                    warmupDurationTicks = Mathf.Max(1, stance.ticksLeft + Find.TickManager.TicksGame - stance.startedTick);
                }

                warmupStartedTick = stance.startedTick;
                trackedStance = stance;
            }

            if (!Active || !parent.verb.CurrentTarget.Cell.InBounds(parent.pawn.Map))
            {
                DestroyMotes();
                return;
            }

            MaintainMote(ref aimMote, Props.aimMote, false);
            MaintainMote(ref warmupMote, Props.warmupMote, true);
            MaintainCastBubble();
        }

        private void MaintainCastBubble()
        {
            if (castBubble == null || castBubble.Destroyed)
            {
                castBubble = parent.pawn.MonsterAttributes.Props.customCastBubble != null ? (Mote_MonsterCastBubble)ThingMaker.MakeThing(parent.pawn.MonsterAttributes?.Props.customCastBubble) :
                    (Mote_MonsterCastBubble)ThingMaker.MakeThing(InternalDefOf.VQEMH_Mote_CastBubble);
                castBubble.owner = this;
                castBubble.SetupMoteBubble(parent.def.uiIcon, null);
                castBubble.Attach(parent.pawn, new Vector3(0f, 0f, Mathf.Clamp(Mathf.Sqrt(parent.pawn.BodySize) * 0.2f, 0.15f, 0.65f)));
                GenSpawn.Spawn(castBubble, parent.pawn.Position, parent.pawn.Map);
            }
            castBubble.Maintain();
        }

        private void MaintainMote(ref Mote_MonsterTelegraph mote, ThingDef def, bool line)
        {
            if (def == null)
                return;
            if (mote == null || mote.Destroyed)
            {
                mote = (Mote_MonsterTelegraph)ThingMaker.MakeThing(def);
                mote.owner = this;
                mote.isWarmupLine = line;
                var cell = !line && (Props.shape == MonsterTelegraphShape.Blast || Props.shape == MonsterTelegraphShape.Landing)
                    ? parent.verb.CurrentTarget.Cell : parent.pawn.Position;
                GenSpawn.Spawn(mote, cell, parent.pawn.Map);
            }
            mote.Maintain();
            mote.UpdateGeometry();
        }

        public float ConeRange
        {
            get
            {
                var comp = parent.CompOfType<CompAbilityConicalSpew>();
                return comp != null ? ((CompProperties_AbilityConicalSpew)comp.props).range : parent.verb.EffectiveRange;
            }
        }

        public float TargetRadius
        {
            get
            {
                if (Props.shape == MonsterTelegraphShape.Blast)
                {
                    var launch = parent.CompOfType<CompAbilityEffect_LaunchProjectile>();
                    if (launch != null)
                        return launch.Props.projectileDef.projectile.explosionRadius;
                }
                return Props.radius;
            }
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (Props.tailSwish)
            {
                MonsterAbilityEffects.TailImpact(this, target);
            }

            Cleanup();
            if (Props.finalAbilityFleck != null)
            {
                DoExtraFinalMotes(target);
            }


            base.Apply(target, dest);
        }

        public void DoExtraFinalMotes(LocalTargetInfo target)
        {
            var cells = new List<IntVec3>();
            foreach (var candidate in GenRadial.RadialCellsAround(((IntVec3)target), 3, true))
            {
                if (candidate.InBounds(parent.pawn.Map) && !candidate.Filled(parent.pawn.Map))
                {
                    cells.Add(candidate);
                }
            }
            int count = Mathf.Min(8, cells.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = Rand.Range(i, cells.Count);
                (cells[i], cells[pick]) = (cells[pick], cells[i]);
                MonsterAbilityEffects.Decal(parent.pawn.Map, Props.finalAbilityFleck, cells[i].ToVector3Shifted() + Gen.RandomHorizontalVector(0.15f), Rand.Range(0.8f, 1.3f) * Props.finalFleckRadius, Rand.Range(0f, 360f));
            }

        }

        private void Cleanup()
        {
            DestroyMotes();
            trackedStance = null;
            warmupStartedTick = -1;
            warmupDurationTicks = 0;

        }

        private void DestroyMotes()
        {
            if (aimMote != null && !aimMote.Destroyed) aimMote.Destroy();
            if (warmupMote != null && !warmupMote.Destroyed) warmupMote.Destroy();
            if (castBubble != null && !castBubble.Destroyed) castBubble.Destroy();
            aimMote = null;
            warmupMote = null;
            castBubble = null;
        }

        public override void PostExposeData()
        {
            Scribe_Values.Look(ref warmupStartedTick, "telegraphWarmupStartedTick", -1);
            Scribe_Values.Look(ref warmupDurationTicks, "telegraphWarmupDurationTicks");
        }
    }
}
