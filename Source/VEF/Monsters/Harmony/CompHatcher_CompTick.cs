using HarmonyLib;
using RimWorld;

namespace VEF.Monsters
{

    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public class VEF_Monsters_CompHatcher_CompTick_Patch
    {
       
        public static void RemoveIfRuined(CompHatcher __instance)
        {
            if (__instance.TemperatureDamaged)
            {
                __instance.parent.MonsterAttributes?.active = false;
            }

        }
    }
}