using RimWorld;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Verse;
using UnityEngine;
using System.Linq;
using System.Collections;
using System.Reflection;
using Verse.AI;

namespace VEF.AnimalBehaviours
{
    public class HediffComp_JobAfterHealthLoss : HediffComp
    {
        private static readonly List<Thing> tmpPawns = new List<Thing>();


        public HediffCompProperties_JobAfterHealthLoss Props
        {
            get
            {
                return (HediffCompProperties_JobAfterHealthLoss)this.props;
            }
        }


        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);

            if (parent.pawn.IsHashIntervalTick(Props.tickInterval, delta) && parent.pawn.Map!=null)
            {
               
                Pawn pawn = this.parent.pawn;

                if (pawn.CurJob.def == JobDefOf.AttackMelee || pawn.mindState.mentalStateHandler.CurStateDef == MentalStateDefOf.Manhunter || pawn.mindState.mentalStateHandler.CurStateDef == MentalStateDefOf.ManhunterPermanent)
                {
                    Pawn enemy = pawn.CurJob?.targetA.Pawn;

                    if (enemy != null && enemy.Spawned && enemy.Map == pawn.Map && enemy != pawn)
                    {
                        tmpPawns.Clear();
                        tmpPawns.Add(enemy);

                        IntVec3 fleeDest = CellFinderLoose.GetFleeDest(pawn, tmpPawns, 50);

                        if (fleeDest.IsValid && fleeDest != pawn.Position)
                        {
                            Job job = JobMaker.MakeJob(Props.jobToGive, fleeDest);
                            job.checkOverrideOnExpire = true;
                            job.expiryInterval = 600;

                            pawn.jobs.TryTakeOrderedJob(job);
                        }
                    }
                
                }
                   



            }
        }



    }
}

