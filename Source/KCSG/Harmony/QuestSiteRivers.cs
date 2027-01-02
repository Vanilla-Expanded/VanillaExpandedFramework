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
        private static bool avoidRivers;

        [HarmonyPrepare]
        private static bool Prepare()
        {
            return DefDatabase<GenStepDef>.AllDefsListForReading.Any(step => step.linkWithSite != null && AvoidsRivers(step));
        }

        private static bool AvoidsRivers(GenStepDef step)
        {
            return step.genStep is GenStep_CustomStructureGen { avoidRivers: true };
        }

        private static bool AvoidsRivers(SitePartDef part)
        {
            return part != null && part.ExtraGenSteps.Any(AvoidsRivers);
        }

        private static bool NoRiver(PlanetTile tile)
        {
            return tile.Valid && (tile.Tile is not SurfaceTile surface || surface.Rivers.NullOrEmpty());
        }

        private static Predicate<PlanetTile> Filter(Predicate<PlanetTile> original)
        {
            return original == null ? NoRiver : tile => NoRiver(tile) && original(tile);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(QuestNode_Site), "TryFindSiteTile",
            new[] { typeof(Map), typeof(PlanetTile), typeof(Predicate<PlanetTile>) },
            new[] { ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
        private static void FilterFrameworkSite(QuestNode_Site __instance, ref Predicate<PlanetTile> validator)
        {
            if (AvoidsRivers(__instance.sitePartDef.GetValue(QuestGen.slate)))
                validator = Filter(validator);
        }

        private static bool AvoidsRivers(QuestNode_GetSiteTile node, Slate slate)
        {
            var parts = node.sitePartDefs.GetValue(slate);
            if (parts != null)
                return parts.Any(AvoidsRivers);

            var value = slate.Get<object>("sitePartDef");
            if (value is string name)
                return AvoidsRivers(DefDatabase<SitePartDef>.GetNamedSilentFail(name));
            if (value is SitePartDef part)
                return AvoidsRivers(part);

            return slate.Get<object>("sitePartDefs") is IEnumerable<SitePartDef> defs && defs.Any(AvoidsRivers);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(QuestNode_GetSiteTile), "TryFindTile")]
        private static void BeginSearch(QuestNode_GetSiteTile __instance, Slate slate, out bool __state)
        {
            __state = avoidRivers;
            avoidRivers = AvoidsRivers(__instance, slate);
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(QuestNode_GetSiteTile), "TryFindTile")]
        private static void EndSearch(bool __state)
        {
            avoidRivers = __state;
        }

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPatch(typeof(FastTileFinder), nameof(FastTileFinder.Query))]
        private static void FilterCandidates(ref List<PlanetTile> __result)
        {
            if (avoidRivers)
                __result = __result.FindAll(NoRiver);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(TileFinder), "TryFillFindTile")]
        private static void FilterFallback(ref Predicate<PlanetTile> validator)
        {
            if (avoidRivers)
                validator = Filter(validator);
        }
    }
}
