
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace VEF.Monsters
{
    [StaticConstructorOnStartup]
    public static class StaticCollections
    {

        public static List<ThingDef> monsters = new List<ThingDef>();

        static StaticCollections()
        {
            monsters = DefDatabase<ThingDef>.AllDefsListForReading.Where(x => x.GetCompProperties<CompProperties_MonsterWithAttributes>() != null).ToList();

        }

    }
}
