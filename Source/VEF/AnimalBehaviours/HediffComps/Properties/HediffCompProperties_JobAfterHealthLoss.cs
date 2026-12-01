
using Verse;

namespace VEF.AnimalBehaviours
{
    public class HediffCompProperties_JobAfterHealthLoss : HediffCompProperties
    {

        //A hediff comp class that gives a job to the pawn after losing a precent of its health

        public int healthPercent = 50;
        public int tickInterval = 1000;
        public JobDef jobToGive;


        public HediffCompProperties_JobAfterHealthLoss()
        {
            this.compClass = typeof(HediffComp_JobAfterHealthLoss);
        }


    }
}