using HarmonyLib;
using RimWorld;
using UnityEngine;

namespace VEF.Storyteller
{
    [HarmonyPatch(typeof(MainTabWindow_Quests), "DoDismissButton")]
    public static class VanillaExpandedFramework_MainTabWindow_Quests_DoDismissButton_Patch
    {
        public static void Prefix(ref Rect innerRect, Quest ___selected)
        {
            VanillaExpandedFramework_MainTabWindow_Quests_DoTitle_Patch.CenterOnIcon(ref innerRect, ___selected);
        }
    }
}
