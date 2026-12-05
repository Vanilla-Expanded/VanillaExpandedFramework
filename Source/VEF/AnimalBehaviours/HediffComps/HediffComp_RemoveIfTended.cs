

using RimWorld;
using System.Collections.Generic;
using Verse;
using System.Linq;
using Verse.Sound;
using UnityEngine;

namespace VEF.AnimalBehaviours
{
    public class HediffComp_RemoveIfTended : HediffComp
    {
        public HediffCompProperties_RemoveIfTended Props
        {
            get
            {
                return (HediffCompProperties_RemoveIfTended)this.props;
            }
        }


        public override void CompTended(float quality, float maxQuality, int batchPosition = 0)
        {
            base.CompTended(quality, maxQuality, batchPosition);
            this.parent.pawn.health.RemoveHediff(this.parent);
        }

    }
}
