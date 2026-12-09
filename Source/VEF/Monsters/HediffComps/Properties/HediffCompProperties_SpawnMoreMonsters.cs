
using Verse;
using RimWorld;


namespace VEF.Monsters
{
    public class HediffCompProperties_SpawnMoreMonsters : HediffCompProperties
    {
        public IntRange monsterAmount;

        public HediffCompProperties_SpawnMoreMonsters()
        {
            this.compClass = typeof(HediffComp_SpawnMoreMonsters);
        }
    }
}
