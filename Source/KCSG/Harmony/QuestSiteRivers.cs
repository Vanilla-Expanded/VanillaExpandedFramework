using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using VEF.Storyteller;
using Verse;

namespace KCSG
{
    [HarmonyPatch]
    internal static class QuestSiteRivers
    {
        [ThreadStatic]
        private static Predicate<PlanetTile> siteFilter;

        [HarmonyPrepare]
        private static bool Prepare()
        {
            return DefDatabase<GenStepDef>.AllDefsListForReading.Any(step =>
                step.linkWithSite != null && step.genStep is GenStep_CustomStructureGen { HasTileRestrictions: true });
        }

        private static Predicate<PlanetTile> Combine(Predicate<PlanetTile> original, Predicate<PlanetTile> filter)
        {
            if (filter == null) return original;
            if (original == null) return filter;
            return tile => filter(tile) && original(tile);
        }

        private static Predicate<PlanetTile> AddFilters(SitePartDef part, Predicate<PlanetTile> validator = null)
        {
            if (part == null) return validator;

            foreach (var step in part.ExtraGenSteps)
            {
                if (step.genStep is GenStep_CustomStructureGen { HasTileRestrictions: true } gen)
                    validator = Combine(validator, gen.AllowsTile);
            }
            return validator;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(QuestNode_Site), "TryFindSiteTile",
            new[] { typeof(Map), typeof(PlanetTile), typeof(Predicate<PlanetTile>) },
            new[] { ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
        private static void FilterFrameworkSite(QuestNode_Site __instance, ref Predicate<PlanetTile> validator)
        {
            validator = AddFilters(__instance.sitePartDef.GetValue(QuestGen.slate), validator);
        }

        private static Predicate<PlanetTile> GetSiteFilter(QuestNode_GetSiteTile node, Slate slate)
        {
            var parts = node.sitePartDefs.GetValue(slate);
            if (parts == null)
            {
                var value = slate.Get<object>("sitePartDef");
                if (value is string name)
                    return AddFilters(DefDatabase<SitePartDef>.GetNamedSilentFail(name));
                if (value is SitePartDef part)
                    return AddFilters(part);

                parts = slate.Get<object>("sitePartDefs") as IEnumerable<SitePartDef>;
                if (parts == null) return null;
            }

            Predicate<PlanetTile> filter = null;
            foreach (var part in parts)
                filter = AddFilters(part, filter);
            return filter;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(QuestNode_GetSiteTile), "TryFindTile")]
        private static void BeginSearch(QuestNode_GetSiteTile __instance, Slate slate, out Predicate<PlanetTile> __state)
        {
            __state = siteFilter;
            siteFilter = GetSiteFilter(__instance, slate);
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(QuestNode_GetSiteTile), "TryFindTile")]
        private static void EndSearch(Predicate<PlanetTile> __state)
        {
            siteFilter = __state;
        }

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPatch(typeof(FastTileFinder), nameof(FastTileFinder.Query))]
        private static void FilterCandidates(ref List<PlanetTile> __result)
        {
            if (siteFilter != null)
                __result = __result.FindAll(siteFilter);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(TileFinder), "TryFillFindTile")]
        private static void FilterFallback(ref Predicate<PlanetTile> validator)
        {
            if (siteFilter != null)
                validator = Combine(validator, siteFilter);
        }
    }
}
