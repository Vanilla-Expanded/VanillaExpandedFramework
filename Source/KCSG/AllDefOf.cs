using RimWorld;
using Verse;

namespace KCSG
{
    [DefOf]
    public static class AllDefOf
    {
        static AllDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(AllDefOf));

        public static QuestSiteDefaultsDef KCSG_QuestSiteDefaults;

        public static ThingDef KCSG_PowerConduit;

        public static ThingDef KCSG_LongMote_DustPuff;

        public static JobDef KCSG_GoToPassage;

        public static WorldObjectDef KCSG_UndergroundRoom;

        public static DesignationCategoryDef Security;
    }
}