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
            Thing thingWithComp = ITab_MonsterAttributes.ThingForAttributes(thing);

            string label = thing?.MonsterAttributes is CompMonsterWithAttributes comp ? comp.Props.tabLabel : "VQEMH_TabMonster";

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