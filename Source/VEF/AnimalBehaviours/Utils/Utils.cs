using RimWorld;
using System.Collections.Generic;
using Verse;

namespace VEF.AnimalBehaviours
{
    public static class Utils
    {

        public static float VacuumResistanceFromArmor(this Pawn pawn)
        {
            float vacuumResistance = 0f;
            List<Apparel> wornApparel = pawn.apparel?.WornApparel;
            if (!wornApparel.NullOrEmpty())
            {
                for (int i = 0; i < wornApparel.Count; i++)
                {
                    float statValue;
                    if ((statValue = StatWorker.StatOffsetFromGear(wornApparel[i], StatDefOf.VacuumResistance)) != 0)
                    {
                        vacuumResistance += statValue;
                    }
                }
            }        
            return vacuumResistance;
        }

        public static IEnumerable<Hediff_Injury> GetInjuriesTendable(List<Hediff> hediffs)
        {
            int i = 0;
            while (i < hediffs.Count)
            {
                Hediff_Injury hediff_Injury = hediffs[i] as Hediff_Injury;
                if (hediff_Injury != null && hediff_Injury.TendableNow())
                {
                    yield return hediff_Injury;
                }
                int num = i + 1;
                i = num;
            }
        }
    }
}
