using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public static class VEF_Monsters_Verb_CastAbility_TryStartCastOn_Patch
    {
        public static void Postfix(Verb_CastAbility __instance, bool __result)
        {
            if (__result && __instance.ability?.CompOfType<CompAbilityEffect_MonsterTelegraph>() is { } telegraph && telegraph.Props.lockTargetTile)
                MonsterAbilityTargeting.LockWarmupTarget(__instance);
        }
    }

}
