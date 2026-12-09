using HarmonyLib;
using RimWorld;
using VEF.Monsters;
using Verse;

namespace VEF.Monsters
{

    // This Harmony patch will only be patched if MonsterAttributesMechanics is added via XML to a mod using OptionalFeatures

    public static class VEF_Monsters_InspectPaneUtility_DoTabs_Patch
    {
        public static void Prefix(IInspectPane pane)
        {
            if (pane.CurTabs == null || Current.Game == null || Find.CurrentMap == null)
            {
                return;
            }

            Thing thing = Find.Selector.SingleSelectedThing;
            Pawn pawn = thing as Pawn ?? (thing as Corpse)?.InnerPawn;

            string label = pawn?.MonsterAttributes is CompMonsterWithAttributes comp
                ? comp.Props.tabLabel
                : "VQEMH_TabMonster";

            foreach (InspectTabBase tab in pane.CurTabs)
            {
                if (tab is ITab_MonsterAttributes)
                {
                    tab.labelKey = label;
                    break;
                }
            }
        }
    }
}