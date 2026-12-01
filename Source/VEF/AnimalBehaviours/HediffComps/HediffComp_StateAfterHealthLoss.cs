using RimWorld;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Verse;
using UnityEngine;
using System.Collections;

namespace VEF.AnimalBehaviours
{
    public class HediffComp_StateAfterHealthLoss : HediffComp
    {
        public HediffCompProperties_StateAfterHealthLoss Props
        {
            get
            {
                return (HediffCompProperties_StateAfterHealthLoss)this.props;
            }
        }

        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);
            //Only check things every tickInterval
            if (parent.pawn.IsHashIntervalTick(Props.tickInterval, delta))
            {
                Pawn thisPawn = parent.pawn as Pawn;
                if (thisPawn != null && thisPawn.Map != null && !thisPawn.Dead && !thisPawn.Downed)
                {
                    //If pawn's health reaches a threshold
                    if (thisPawn.health.summaryHealth.SummaryHealthPercent < ((float)(Props.healthPercent) / 100))
                    {
                        //apply mental state
                        thisPawn.mindState.mentalStateHandler.TryStartMentalState(DefDatabase<MentalStateDef>.GetNamed(Props.mentalState, true), null, true, false, false, null, false);
                    }
                }
            }
        }
    }
}

