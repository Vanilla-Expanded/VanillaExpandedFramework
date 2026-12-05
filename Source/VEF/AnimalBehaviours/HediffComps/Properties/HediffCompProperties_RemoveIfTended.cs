
using System;
using Verse;
using System.Collections.Generic;

namespace VEF.AnimalBehaviours
{
    public class HediffCompProperties_RemoveIfTended : HediffCompProperties
    {


        public HediffCompProperties_RemoveIfTended()
        {
            this.compClass = typeof(HediffComp_RemoveIfTended);
        }
    }
}