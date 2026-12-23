using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;

namespace VEF.Storyteller
{
    [HarmonyPatch(typeof(MainTabWindow_Quests), "DoTitle")]
    public static class VanillaExpandedFramework_MainTabWindow_Quests_DoTitle_Patch
    {
        private const float IconSize = 40f;
        private const float HeaderButtonSize = 32f;
        private const float HeaderOffset = (IconSize - HeaderButtonSize) / 2f;

        public static void Prefix(ref Rect innerRect, ref float curY, Quest ___selected, out bool __state)
        {
            __state = false;
            if (TitleIconFor(___selected) is { } titleIcon)
            {
                __state = true;
                GUI.DrawTexture(new Rect(innerRect.x, curY, IconSize, IconSize), titleIcon.TitleIcon);
                innerRect.xMin += IconSize + 8f;
                innerRect.xMax = VanillaExpandedFramework_MainTabWindow_Quests_DoCharityIcon_Patch.ChainIconRect(innerRect, ___selected).x - 4f;
                curY += HeaderOffset;
            }
        }

        public static void Postfix(ref float curY, bool __state)
        {
            if (__state)
            {
                curY += HeaderOffset;
            }
        }

        public static void CenterOnIcon(ref Rect innerRect, Quest quest)
        {
            if (TitleIconFor(quest) is not null)
            {
                innerRect.y += HeaderOffset;
            }
        }

        private static IQuestTitleIcon TitleIconFor(Quest quest)
        {
            return quest.PartsListForReading.OfType<IQuestTitleIcon>().FirstOrDefault();
        }
    }
}
