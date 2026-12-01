
using Verse;

namespace VEF.AnimalBehaviours
{
    public class HediffCompProperties_StateAfterHealthLoss : HediffCompProperties
    {

        //A hediff comp class that applies a mental state to the pawn after losing a precent of its health

        public int healthPercent = 50;
        public int tickInterval = 1000;
        public string mentalState = "PanicFlee";


        public HediffCompProperties_StateAfterHealthLoss()
        {
            this.compClass = typeof(HediffComp_StateAfterHealthLoss);
        }


    }
}