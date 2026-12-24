using HarmonyLib;
using RimWorld;
using Verse;

namespace VEF.Monsters
{

    public static class OptionalFeatures_MonsterAttributesMechanics
    {
        public static void ApplyFeature(Harmony harm)
        {

            harm.Patch(AccessTools.Method(typeof(CompEggLayer), "ProduceEgg"),
                postfix: new HarmonyMethod(typeof(VEF_Monsters_CompEggLayer_ProduceEgg_Patch), "ModifyEggs"));

            harm.Patch(AccessTools.Method(typeof(CompHatcher), "CompTick"),
                postfix: new HarmonyMethod(typeof(VEF_Monsters_CompHatcher_CompTick_Patch), "RemoveIfRuined"));

            harm.Patch(AccessTools.Method(typeof(CompHatcher), "Hatch"),
                transpiler: new HarmonyMethod(typeof(VEF_Monsters_CompHatcher_Hatch_Patch), "Transpiler"));

            harm.Patch(AccessTools.Method(typeof(Hediff_Pregnant), "DoBirthSpawn"),
                transpiler: new HarmonyMethod(typeof(VEF_Monsters_Hediff_Pregnant_DoBirthSpawn_Patch), "AddAttributes"));

            harm.Patch(AccessTools.Method(typeof(InspectPaneUtility), "DoTabs"),
               prefix: new HarmonyMethod(typeof(VEF_Monsters_InspectPaneUtility_DoTabs_Patch), "Prefix"));

            harm.Patch(AccessTools.Method(typeof(LifeStageUtility), "GetNearestLifestageSound"),
                postfix: new HarmonyMethod(typeof(VEF_Monsters_LifeStageUtility_GetNearestLifestageSound_Patch), "Postfix"));

            harm.Patch(AccessTools.Method(typeof(Pawn), "ButcherProducts"),
                postfix: new HarmonyMethod(typeof(VEF_Monsters_Pawn_ButcherProducts_Patch), "AddAdditionalButcherProducts"));

            harm.Patch(AccessTools.Method(typeof(Pawn_HealthTracker), "DropBloodFilth"),
                transpiler: new HarmonyMethod(typeof(VEF_Monsters_Pawn_HealthTracker_DropBloodFilth_Patch), "Transpiler"));

            harm.Patch(AccessTools.Method(typeof(PawnFlyer), "LandingEffects"),
                postfix: new HarmonyMethod(typeof(VEF_Monsters_PawnFlyer_LandingEffects_Patch), "Postfix"));

            harm.Patch(AccessTools.Method(typeof(RaceProperties), "SpecialDisplayStats"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_RaceProperties_SpecialDisplayStats_Patch), "Postfix"));

            harm.Patch(AccessTools.Method(typeof(StatDef), "PopulateMutableStats"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_StatDef_PopulateMutableStats_Patch), "Postfix"));

            harm.Patch(AccessTools.Method(typeof(StatsReportUtility), "StatsToDraw", new[] { typeof(Thing) }),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_StatsReportUtility_StatsToDraw_Patch), "Postfix"));

            harm.Patch(AccessTools.Method(typeof(StatWorker), "GetOffsetsAndFactorsExplanation"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_StatWorker_GetOffsetsAndFactorsExplanation_Patch), "ApplyStatModifiersExplanations"));

            harm.Patch(AccessTools.Method(typeof(StatWorker), "GetValueUnfinalized"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_StatWorker_GetValueUnfinalized_Patch), "ApplyStatModifiers"));

            harm.Patch(AccessTools.Method(typeof(Verb_CastAbility), "TryStartCastOn", new[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo), typeof(bool), typeof(bool), typeof(bool), typeof(bool) }),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_Verb_CastAbility_TryStartCastOn_Patch), "Postfix"));
            
            harm.Patch(AccessTools.Method(typeof(Widgets), "DefIcon"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_Widgets_DefIcon_Patch), "DoAttributeDefIcon"));

            harm.Patch(AccessTools.Method(typeof(Pawn_ApparelTracker), "Notify_ApparelAdded"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_Pawn_ApparelTracker_Patches), "ApparelAdded"));
            harm.Patch(AccessTools.Method(typeof(Pawn_ApparelTracker), "Notify_ApparelRemoved"),
               postfix: new HarmonyMethod(typeof(VEF_Monsters_Pawn_ApparelTracker_Patches), "ApparelRemoved"));
        }
    }
}
