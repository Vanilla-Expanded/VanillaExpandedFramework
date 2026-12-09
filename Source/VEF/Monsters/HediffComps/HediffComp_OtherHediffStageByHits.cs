
using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VEF.AestheticScaling;
using Verse;
using Verse.Noise;
using Verse.Sound;

namespace VEF.Monsters
{
    public class HediffComp_OtherHediffStageByHits : HediffComp
    {

        public HediffCompProperties_OtherHediffStageByHits Props
        {
            get
            {
                return (HediffCompProperties_OtherHediffStageByHits)this.props;
            }
        }

        public override void Notify_PawnPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.Notify_PawnPostApplyDamage(dinfo, totalDamageDealt);

            Hediff hediff = parent.pawn.health.hediffSet.GetFirstHediffOfDef(Props.otherHediff);
            if (hediff == null)
            {
                hediff = parent.pawn.health.AddHediff(Props.otherHediff);
                hediff.Severity = 1f;

            }
            else
            {
                hediff.Severity += 1;
                HediffComp_Disappears hediffComp_Disappears = hediff.TryGetComp<HediffComp_Disappears>();
                if (hediffComp_Disappears != null)
                {
                    hediffComp_Disappears.ticksToDisappear = hediffComp_Disappears.Props.disappearsAfterTicks.RandomInRange;
                }

            }


            if (Props.restoreTimer)
            {
                HediffComp_Disappears hediffComp_Disappears = this.parent.TryGetComp<HediffComp_Disappears>();
                if (hediffComp_Disappears != null)
                {
                    hediffComp_Disappears.ticksToDisappear = hediffComp_Disappears.Props.disappearsAfterTicks.RandomInRange;
                }

            }

        }


    }
}
