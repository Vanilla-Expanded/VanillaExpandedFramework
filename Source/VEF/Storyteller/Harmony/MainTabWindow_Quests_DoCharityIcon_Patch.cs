using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEF.Storyteller
{
    [HarmonyPatch(typeof(MainTabWindow_Quests), "DoCharityIcon")]
    public static class VanillaExpandedFramework_MainTabWindow_Quests_DoCharityIcon_Patch
    {
        public static void Prefix(ref Rect innerRect, Quest ___selected)
        {
            if (___selected is not null)
            {
                VanillaExpandedFramework_MainTabWindow_Quests_DoTitle_Patch.CenterOnIcon(ref innerRect, ___selected);
            }
        }

        public static void Postfix(MainTabWindow_Quests __instance, Rect innerRect, Quest ___selected)
        {
            if (___selected != null)
            {
                var extension = ___selected.root.GetModExtension<QuestChainExtension>();
                if (extension != null)
                {
                    Rect rect = ChainIconRect(innerRect, ___selected);
                    GUI.DrawTexture(rect, extension.questChainDef.icon);
                    if (Mouse.IsOver(rect))
                    {
                        TooltipHandler.TipRegion(rect, "VEF.QuestChainTooltip".Translate(extension.questChainDef.label, extension.questChainDef.Worker.GetDescription()));
                    }
                }

            }
        }

        public static Rect ChainIconRect(Rect innerRect, Quest quest)
        {
            var rect = new Rect(innerRect.xMax - 32f - 26f - 32f - 4f, innerRect.y, 32f, 32f);
            if (quest.charity && ModsConfig.IdeologyActive)
            {
                rect.x -= 32f + 4f;
            }
            return rect;
        }
    }
}