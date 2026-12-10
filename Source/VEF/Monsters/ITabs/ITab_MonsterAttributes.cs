using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace VEF.Monsters
{
    public class ITab_MonsterAttributes : ITab
    {
        protected Vector2 scrollPosition;
        private static CompMonsterWithAttributes descriptionOwner;

        private static float scrollHeight;
        private static float attributeHeight;

        public override bool IsVisible => CanShowMonsterTab();

        protected Thing SelPawnForAttributes => ThingForAttributes(SelThing);

        public ITab_MonsterAttributes()
        {
            size = new Vector2(Mathf.Min(650, UI.screenWidth), 550f);
            labelKey = "VQEMH_TabMonster";
        }

        protected override void FillTab()
        {
            DrawAttributesInfo(new Rect(0f, 20f, size.x, size.y - 20f), Find.Selector.SingleSelectedThing, 550f, ref size, ref scrollPosition);
        }

        private static Thing ThingForAttributes(Thing thing)
        {
            Pawn pawn = thing as Pawn;
            if (pawn != null)
            {
                return pawn;
            }
            Corpse corpse = thing as Corpse;
            if (corpse != null)
            {
                return corpse.InnerPawn;
            }
            if (thing.HasThingCategory(ThingCategoryDefOf.EggsFertilized) || thing is Building)
            {
                return thing;
            }

            return null;
        }


        public static bool CanShowMonsterTab()
        {

            Thing thing = ThingForAttributes(Find.Selector.SingleSelectedThing);
            if (thing?.MonsterAttributes is CompMonsterWithAttributes comp && comp.active && !comp.attributes.NullOrEmpty())
            {
                return true;
            }

            return false;
        }

        public static void DrawAttributesInfo(Rect rect, Thing target, float initialHeight, ref Vector2 size, ref Vector2 scrollPosition)
        {
            Thing sourcePawn = ThingForAttributes(target);

            if (sourcePawn?.MonsterAttributes is not CompMonsterWithAttributes comp)
            {
                return;
            }

            int totalPowerLevel = MonsterAttributeUtility.GetTotalPowerLevel(comp);

            Rect rect2 = rect;
            Rect position = rect2.ContractedBy(10f);
            GUI.BeginGroup(position);

            float num = Text.LineHeight * 3f;
            float descriptionHeight = 145f;
            float spacing = 6f;

            float attributeHeight = position.height - num - descriptionHeight - spacing * 2f - 12f;

            Rect rect3 = new Rect(0f, 0f, position.width, attributeHeight);
            DrawMonsterAttributeSections(rect3, target, comp, ref scrollPosition);

            Rect descriptionRect = new Rect(0f, rect3.yMax + spacing, position.width,
                position.height - rect3.yMax - num - spacing - 12f);
            DrawMonsterDescription(descriptionRect, comp);

            Rect rect4 = new Rect(0f, descriptionRect.yMax + spacing, position.width - 140f - 4f, num);

            Rect rect5 = new Rect(0f, descriptionRect.yMax + spacing, position.width - 440f, num);
            TryDrawPowerLevel(rect5, totalPowerLevel, comp);

            Text.Anchor = TextAnchor.UpperLeft;
            Rect rect6 = new Rect(rect5.xMax, descriptionRect.yMax + spacing, 250f, num);

            GUI.EndGroup();
        }

        public static void TryDrawPowerLevel(Rect rect, int totalPowerLevel, CompMonsterWithAttributes comp)
        {

            Rect rect2 = rect;
            Rect position = rect2.ContractedBy(10f);
            Widgets.DrawHighlightIfMouseover(position);
            TaggedString taggedString = comp.Props.budgetPointsDescriptionLong.Translate();
            TooltipHandler.TipRegion(position, taggedString);
            GUI.BeginGroup(rect);

            GUI.DrawTexture(new Rect(16, 16f, 16, 16), comp.Props.powerLevelTexture.Texture);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(32, 8f, 100, 32), comp.Props.budgetPointsName.Translate().CapitalizeFirst());

            Widgets.Label(new Rect(90, 8f, 90f, 32), totalPowerLevel.ToString());
            GUI.EndGroup();
        }




        private static void DrawMonsterAttributeSections(Rect rect, Thing target, CompMonsterWithAttributes comp, ref Vector2 scrollPosition)
        {

            GUI.BeginGroup(rect);
            Rect rect2 = new Rect(0f, 0f, rect.width - 16f, scrollHeight);
            float curY = 0f;
            Widgets.BeginScrollView(rect.AtZero(), ref scrollPosition, rect2);
            Rect containingRect = rect2;
            containingRect.y = scrollPosition.y;
            containingRect.height = rect.height;

            List<MonsterAttributeDef> reorderedAttributes = comp.attributes.OrderBy(x => x.uiOrder).ToList();

            DrawSection(rect, reorderedAttributes.Count, ref curY, ref attributeHeight, delegate (int i, Rect r)
            {
                DrawAttribute(comp, reorderedAttributes[i], r);
            }, containingRect, comp);
            curY += 12f;

            if (Event.current.type == EventType.Layout)
            {
                scrollHeight = curY;
            }
            Widgets.EndScrollView();
            GUI.EndGroup();
        }

        private static void DrawSection(Rect rect, int count, ref float curY, ref float sectionHeight, Action<int, Rect> drawer, Rect containingRect, CompMonsterWithAttributes comp)
        {
            Widgets.Label(10f, ref curY, rect.width, comp.Props.attributeName.Translate(), comp.Props.attributeDesc.Translate());
            float num = curY;
            Rect rect2 = new Rect(rect.x, curY, rect.width, sectionHeight);

            Widgets.DrawMenuSection(rect2);
            float num2 = (rect.width - 12f - 530f - 36f) / 2f;
            curY += num2;

            for (int i = 0; i < count; i++)
            {
                int column = i % 6;
                int row = i / 6;

                Rect rect3 = new Rect(num2 + column * 96f, curY + row * 96f, 90f, 90f);
                if (containingRect.Overlaps(rect3))
                {
                    drawer(i, rect3);
                }
            }

            int num3 = (count - 1) / 6;
            curY += (num3 + 1) * 90f + num3 * 6f + num2;

            if (Event.current.type == EventType.Layout)
            {
                sectionHeight = curY - num;
            }
        }
        public static void DrawAttribute(CompMonsterWithAttributes comp, MonsterAttributeDef attribute, Rect attributeRect, bool doBackground = true, bool clickable = true)
        {
            DrawAttributeBasics(comp, attribute, attributeRect, doBackground, clickable);
            if (Mouse.IsOver(attributeRect))
            {
                string text = attribute.LabelCap.Colorize(Color.red) + "\n\n" + attribute.DescriptionFull;

                if (clickable)
                {
                    text = text + "\n\n" + "ClickForMoreInfo".Translate().ToString().Colorize(ColoredText.SubtleGrayColor);
                }
                TooltipHandler.TipRegion(attributeRect, text);
            }
        }

        private static void DrawAttributeBasics(CompMonsterWithAttributes comp, MonsterAttributeDef attribute, Rect attributeRect, bool doBackground, bool clickable)
        {
            GUI.BeginGroup(attributeRect);
            Rect rect = attributeRect.AtZero();
            if (doBackground)
            {
                Widgets.DrawHighlight(rect);
                GUI.color = new Color(1f, 1f, 1f, 0.05f);
                Widgets.DrawBox(rect);
                GUI.color = Color.white;
            }
            float num = rect.width - Text.LineHeight;
            Rect rect2 = new Rect(attributeRect.width / 2f - num / 2f, 0f, num, num);
            Color iconColor = attribute.IconColor;

            GUI.DrawTexture(rect2, comp.Props.attributeBGTexture.Texture);
            GUI.color = attribute.IconColor;
            Widgets.DrawTextureFitted(rect2, attribute.Icon, 0.9f);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            float num2 = Text.CalcHeight(attribute.LabelCap, rect.width);
            Rect rect3 = new Rect(0f, rect.yMax - num2, rect.width, num2);
            GUI.DrawTexture(new Rect(rect3.x, rect3.yMax - num2, rect3.width, num2), TexUI.GrayTextBG);
            Text.Anchor = TextAnchor.LowerCenter;

            if (doBackground && num2 < (Text.LineHeight - 2f) * 2f)
            {
                rect3.y -= 3f;
            }
            Widgets.Label(rect3, attribute.LabelCap);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            if (clickable)
            {
                if (Widgets.ButtonInvisible(rect))
                {
                    Find.WindowStack.Add(new Dialog_InfoCard(attribute));
                }
                if (Mouse.IsOver(rect))
                {
                    Widgets.DrawHighlight(rect);
                }
            }
            GUI.EndGroup();
        }

        private static void DrawMonsterDescription(Rect rect, CompMonsterWithAttributes comp)
        {
            const float horizontalPadding = 16f;
            const float verticalPadding = 8f;

            string description = comp.Props.useProceduralDescription ? comp.Description : comp.buildingDescription!=null ? comp.buildingDescription : comp.parent.def.description;

            if (descriptionOwner != comp)
            {
                descriptionOwner = comp;

            }

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            Widgets.Label(rect.ContractedBy(horizontalPadding, verticalPadding), description);
        }

    }
}
