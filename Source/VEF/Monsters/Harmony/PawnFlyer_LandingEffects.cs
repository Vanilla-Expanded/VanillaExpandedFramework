using HarmonyLib;
using RimWorld;


namespace VEF.Monsters
{
    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public static class VEF_Monsters_PawnFlyer_LandingEffects_Patch
    {
        public static bool IsAirborneMonster(PawnFlyer flyer)
        {
            return flyer.Spawned && flyer.def.pawnFlyer.heightFactor > 0f && flyer.FlyingPawn?.MonsterAttributes != null;
        }

        public static void Postfix(PawnFlyer __instance)
        {
            if (IsAirborneMonster(__instance))
            {
                MonsterAbilityEffects.LandingEffects(__instance.FlyingPawn, __instance.DestinationPos, __instance.Map);
            }
                
        }
    }
}
