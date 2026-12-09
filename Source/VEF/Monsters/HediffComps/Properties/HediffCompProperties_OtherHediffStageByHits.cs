
using Verse;
using RimWorld;


namespace VEF.Monsters
{
    public class HediffCompProperties_OtherHediffStageByHits : HediffCompProperties
    {

        public bool restoreTimer = false;
        public HediffDef otherHediff;

        public HediffCompProperties_OtherHediffStageByHits()
        {
            this.compClass = typeof(HediffComp_OtherHediffStageByHits);
        }
    }
}
