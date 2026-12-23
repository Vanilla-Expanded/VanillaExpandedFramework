using RimWorld;
using Verse;

namespace VEF.Storyteller
{

    public class FutureQuestInfo : IExposable
    {
        public int tickToFire;
        public float mtbDays;
        public QuestScriptDef questDef;

        public bool TryFire()
        {
            if (tickToFire > 0 && Find.TickManager.TicksGame >= tickToFire
                || mtbDays > 0 && Rand.MTBEventOccurs(mtbDays, 60000f, 60f))
            {
                if (!questDef.CanCreateQuest())
                {
                    if (tickToFire > 0)
                    {
                        tickToFire = Find.TickManager.TicksGame + GenDate.TicksPerDay;
                    }
                    return false;
                }
                questDef.CreateQuest();
                return true;
            }
            return false;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref tickToFire, "tickToFire");
            Scribe_Values.Look(ref mtbDays, "mtbDays");
            Scribe_Defs.Look(ref questDef, "questDef");
        }
    }
}