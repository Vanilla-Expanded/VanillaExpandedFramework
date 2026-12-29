using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace VEF.Monsters
{
    public class MonsterAttributeDef : Def
    {

        [NoTranslate]
        public string iconPath;

        private Color? iconColor;

        [Unsaved(false)]
        private Texture2D cachedIcon;

        [Unsaved(false)]
        private string cachedDescription;

        public int powerLevel;

        public MonsterAttributeCategoryDef category;

        public float commonality;

        public int uiOrder;

        public List<string> exclusionTags = new List<string>();

        public List<string> prerequisiteTags = new List<string>();

        public List<string> attributeTags = new List<string>();

        public List<StatModifier> statOffsets = new List<StatModifier>();

        public List<StatModifier> statFactors = new List<StatModifier>();

        public List<ConditionalStatAffecter> conditionalStatAffecters;

        public List<StatModifier> equippedStatFactors;

        public List<StatModifier> equippedStatOffsets;

        public float marketValueFactor = 1f;

        public HediffDef hediffToAdd = null;

        public AbilityDef abilityToAdd = null;

        public ThingDef weaponToAdd = null;

        public string extraDescriptions = "";

        public string crossbreedsWith = "";

        public string DescriptionFull => cachedDescription ?? (cachedDescription = GetDescriptionFull());

        public string texturePath;

        public string outlinePath;

        public string femaleTexturePath;

        public string femaleOutlinePath;

        public List<DrawData> headAttachmentPoints = new List<DrawData>();

        public float headAttachmentScale;

        public List<DrawData> tailAttachmentPoints = new List<DrawData>();

        public float tailAttachmentScale;

        public List<DrawData> wingAttachmentPoints = new List<DrawData>();

        public float wingAttachmentScale = 1;

        public List<DrawData> genericAttachmentPoints = new List<DrawData>();

        public float genericAttachmentScale = 1;

        public List<ColorInt> colorOverrides;

        public bool neverTint = false;

        public ShaderTypeDef shaderOverride;

        public ThingDef leatherOverride;

        public ThingDef meatDefOverride;

        public ThingDef bloodFilthOverride;

        public AttributeSymbolPack symbolPacks;

        public List<string> belongsToPartsPacks;

        public bool summonsAdditionalMonsters = false;

        public List<ThingDefCountClass> extraButcherProducts;

        public float chanceForExtraButcherProducts = 1;

        public bool scaleButcherProductsByMeatAmount = true;

        public string forceLabel = "";

        public string forceDescription = "";

        public List<WorkTypeDef> unlockedWorkTypes;

        public List<WorkGiverDef> unlockedWorkGivers;

        public SoundDef soundWounded;
        public SoundDef soundDeath;
        public SoundDef soundCall;
        public SoundDef soundAngry;

        public SoundDef soundWoundedFemale;
        public SoundDef soundDeathFemale;
        public SoundDef soundCallFemale;
        public SoundDef soundAngryFemale;

        public DamageDef damageAfterJumping;
        public float damageAfterJumpingRadius;
        public float damageAfterJumpingAmount;
        public HediffDef hediffAfterJumping;
        public HediffDef hediffToOthersAfterJumping;

        //This field is only used by VQE Monster Hunt
        public float verticalStatueOffset = 0.5f;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string item in base.ConfigErrors())
            {
                yield return item;
            }
            if (powerLevel < 0 || powerLevel > 5)
            {
                yield return "powerLevel of an MonsterAttributeDef needs to be between 0 and 5.";
            }

        }

        public Texture2D Icon
        {
            get
            {
                if (cachedIcon == null)
                {
                    if (iconPath.NullOrEmpty())
                    {
                        cachedIcon = BaseContent.BadTex;
                    }
                    else
                    {
                        cachedIcon = ContentFinder<Texture2D>.Get(iconPath) ?? BaseContent.BadTex;
                    }
                }
                return cachedIcon;
            }
        }

        public Color IconColor
        {
            get
            {
                if (iconColor.HasValue)
                {
                    return iconColor.Value;
                }

                return Color.white;
            }
        }

        public string GetDescriptionFull()
        {
            StringBuilder sb = new StringBuilder();
            if (!description.NullOrEmpty())
            {
                sb.Append(description).AppendLine().AppendLine();
            }

            sb.AppendLineTagged("VQEMH_PowerLevel".Translate().Colorize(Color.red) + ": " + powerLevel.ToStringWithSign());
            sb.AppendLine();

            if (leatherOverride != null)
            {
                sb.AppendLineTagged("VQEMH_LeatherType".Translate().Colorize(ColoredText.TipSectionTitleColor) + ": " + leatherOverride.LabelCap);
                sb.AppendLine();
            }
            if (meatDefOverride != null)
            {
                sb.AppendLineTagged("VQEMH_MeatType".Translate().Colorize(ColoredText.TipSectionTitleColor) + ": " + meatDefOverride.LabelCap);
                sb.AppendLine();
            }
            if (!extraButcherProducts.NullOrEmpty())
            {
                sb.AppendLineTagged("VQEMH_AdditionalButcherProducts".Translate().Colorize(ColoredText.TipSectionTitleColor) + ": " + extraButcherProducts.Select(x => $"{x.count}x {x.thingDef.label}").ToStringSafeEnumerable());
                sb.AppendLineTagged("VQEMH_AdditionalButcherProductsChance".Translate(chanceForExtraButcherProducts.ToStringPercent()));

                sb.AppendLine();
            }
            if (abilityToAdd != null)
            {
                sb.AppendLineTagged("VQEMH_AbilityAdded".Translate().Colorize(ColoredText.TipSectionTitleColor) + ": " + abilityToAdd.LabelCap);
                sb.AppendLine();
            }
            if (weaponToAdd != null)
            {
                sb.AppendLineTagged("VQEMH_WeaponAdded".Translate().Colorize(ColoredText.TipSectionTitleColor) + ": " + weaponToAdd.LabelCap);
                sb.AppendLine();
            }
            if (!crossbreedsWith.NullOrEmpty())
            {
                sb.AppendLineTagged("VQEMH_CrossbreedsWith".Translate().Colorize(ColoredText.TipSectionTitleColor) + ": " + crossbreedsWith);
                sb.AppendLine();
            }

            bool effectsTitleWritten = false;
            bool wornEffectsTitleWritten = false;
            if (!statFactors.NullOrEmpty())
            {
                for (int i = 0; i < statFactors.Count; i++)
                {
                    StatModifier statModifier = statFactors[i];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        AppendEffectLine(statModifier.stat.LabelCap + " " + statModifier.ToStringAsFactor);
                    }
                }
            }

            if (!conditionalStatAffecters.NullOrEmpty())
            {
                for (int num2 = 0; num2 < conditionalStatAffecters.Count; num2++)
                {
                    if (conditionalStatAffecters[num2].statFactors.NullOrEmpty())
                    {
                        continue;
                    }
                    for (int num3 = 0; num3 < conditionalStatAffecters[num2].statFactors.Count; num3++)
                    {
                        StatModifier statModifier2 = conditionalStatAffecters[num2].statFactors[num3];
                        if (statModifier2.stat.CanShowWithLoadedMods())
                        {
                            AppendEffectLine(statModifier2.stat.LabelCap + " " + statModifier2.ToStringAsFactor + " (" + conditionalStatAffecters[num2].Label + ")");
                        }
                    }
                }
            }

            if (!statOffsets.NullOrEmpty())
            {
                for (int l = 0; l < statOffsets.Count; l++)
                {
                    StatModifier statModifier = statOffsets[l];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        AppendEffectLine(statModifier.stat.LabelCap + " " + statModifier.ValueToStringAsOffset);
                    }
                }
            }

            if (!conditionalStatAffecters.NullOrEmpty())
            {
                for (int num5 = 0; num5 < conditionalStatAffecters.Count; num5++)
                {
                    if (conditionalStatAffecters[num5].statOffsets.NullOrEmpty())
                    {
                        continue;
                    }
                    for (int num6 = 0; num6 < conditionalStatAffecters[num5].statOffsets.Count; num6++)
                    {
                        StatModifier statModifier4 = conditionalStatAffecters[num5].statOffsets[num6];
                        if (statModifier4.stat.CanShowWithLoadedMods())
                        {
                            AppendEffectLine(statModifier4.stat.LabelCap + " " + statModifier4.ValueToStringAsOffset + " (" + conditionalStatAffecters[num5].Label.UncapitalizeFirst() + ")");
                        }
                    }
                }
            }
            if (!equippedStatFactors.NullOrEmpty())
            {
                for (int i = 0; i < equippedStatFactors.Count; i++)
                {
                    StatModifier statModifier = equippedStatFactors[i];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        AppendWornEffectLine(statModifier.stat.LabelCap + " " + statModifier.ToStringAsFactor);
                    }
                }
            }
            if (!equippedStatOffsets.NullOrEmpty())
            {
                for (int l = 0; l < equippedStatOffsets.Count; l++)
                {
                    StatModifier statModifier = equippedStatOffsets[l];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        AppendWornEffectLine(statModifier.stat.LabelCap + " " + statModifier.ValueToStringAsOffset);
                    }
                }
            }

            if (extraDescriptions != "")
            {
                sb.AppendLine();
                sb.AppendLineTagged(extraDescriptions);
            }


            return sb.ToString().TrimEndNewlines();
            void AppendEffectLine(string text)
            {
                if (!effectsTitleWritten)
                {
                    sb.AppendLineTagged(("Effects".Translate().CapitalizeFirst() + ":").Colorize(ColoredText.TipSectionTitleColor));
                    effectsTitleWritten = true;
                }
                sb.AppendLine("  - " + text);
            }
            void AppendWornEffectLine(string text)
            {
                if (!wornEffectsTitleWritten)
                {
                    sb.AppendLineTagged(("VQEMH_WornEffects".Translate().CapitalizeFirst() + ":").Colorize(ColoredText.TipSectionTitleColor));
                    wornEffectsTitleWritten = true;
                }
                sb.AppendLine("  - " + text);
            }
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
        {
            foreach (StatDrawEntry item in base.SpecialDisplayStats(req))
            {
                yield return item;
            }

            yield return new StatDrawEntry(StatCategoryDefOf.BasicsImportant, "VQEMH_PowerLevel".Translate(), powerLevel.ToString(), "VQEMH_PowerLevelDesc".Translate(), 4080);
            yield return new StatDrawEntry(StatCategoryDefOf.BasicsImportant, "VQEMH_AttributeCategory".Translate(), category.LabelCap, "VQEMH_AttributeCategoryDesc".Translate(category.description), 4081);

            if (!crossbreedsWith.NullOrEmpty())
            {
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn, "VQEMH_CrossbreedsWith".Translate(), crossbreedsWith, "VQEMH_CrossbreedsWith_Desc".Translate(), 3550, null);
            }
            if (leatherOverride != null)
            {
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn, "LeatherType".Translate(), leatherOverride.LabelCap, "Stat_Race_LeatherType_Desc".Translate(), 3550, null, new Dialog_InfoCard.Hyperlink[1]
                {
                    new Dialog_InfoCard.Hyperlink(leatherOverride)
                });
            }
            if (meatDefOverride != null)
            {
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn, "VQEMH_MeatType".Translate(), meatDefOverride.LabelCap, "VQEMH_MeatType_Desc".Translate(), 3550, null, new Dialog_InfoCard.Hyperlink[1]
                {
                    new Dialog_InfoCard.Hyperlink(meatDefOverride)
                });
            }
            if (!extraButcherProducts.NullOrEmpty())
            {
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn, "VQEMH_AdditionalButcherProducts".Translate(), extraButcherProducts.Select(x => $"{x.count}x {x.thingDef.label}").ToStringSafeEnumerable(),
                "VQEMH_AdditionalButcherProducts_Desc".Translate(chanceForExtraButcherProducts.ToStringPercent()), 3550, null, extraButcherProducts.Select(x => new Dialog_InfoCard.Hyperlink(x.thingDef)).ToArray());
            }
            if (abilityToAdd != null)
            {
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn, "VQEMH_AbilityAdded".Translate(), abilityToAdd.LabelCap, "VQEMH_AbilityAdded_Desc".Translate(), 3550, null, new Dialog_InfoCard.Hyperlink[1]
                {
                    new Dialog_InfoCard.Hyperlink(abilityToAdd)
                });
            }
            if (weaponToAdd != null)
            {
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn, "VQEMH_WeaponAdded".Translate(), weaponToAdd.LabelCap, "VQEMH_WeaponAdded_Desc".Translate(), 3550, null, new Dialog_InfoCard.Hyperlink[1]
                {
                    new Dialog_InfoCard.Hyperlink(weaponToAdd)
                });
            }

            if (statOffsets != null)
            {
                for (int k = 0; k < statOffsets.Count; k++)
                {
                    StatModifier statModifier = statOffsets[k];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        yield return new StatDrawEntry(StatCategoryDefOf.CapacityEffects, statModifier.stat.LabelCap, statModifier.ValueToStringAsOffset, statModifier.stat.description, 4070);
                    }
                }
            }
            if (equippedStatOffsets != null)
            {
                for (int k = 0; k < equippedStatOffsets.Count; k++)
                {
                    StatModifier statModifier = equippedStatOffsets[k];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        yield return new StatDrawEntry(StatCategoryDefOf.CapacityEffects, statModifier.stat.LabelCap, statModifier.ValueToStringAsOffset, statModifier.stat.description, 4070);
                    }
                }
            }
            if (statFactors != null)
            {
                for (int k = 0; k < statFactors.Count; k++)
                {
                    StatModifier statModifier = statFactors[k];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        yield return new StatDrawEntry(StatCategoryDefOf.CapacityEffects, statModifier.stat.LabelCap, statModifier.ToStringAsFactor, statModifier.stat.description, 4070);
                    }
                }
            }
            if (equippedStatFactors != null)
            {
                for (int k = 0; k < equippedStatFactors.Count; k++)
                {
                    StatModifier statModifier = equippedStatFactors[k];
                    if (statModifier.stat.CanShowWithLoadedMods())
                    {
                        yield return new StatDrawEntry(StatCategoryDefOf.CapacityEffects, statModifier.stat.LabelCap, statModifier.ToStringAsFactor, statModifier.stat.description, 4070);
                    }
                }
            }
            if (!conditionalStatAffecters.NullOrEmpty())
            {
                for (int num2 = 0; num2 < conditionalStatAffecters.Count; num2++)
                {
                    if (conditionalStatAffecters[num2].statFactors.NullOrEmpty())
                    {
                        continue;
                    }
                    for (int num3 = 0; num3 < conditionalStatAffecters[num2].statFactors.Count; num3++)
                    {
                        StatModifier statModifier2 = conditionalStatAffecters[num2].statFactors[num3];
                        if (statModifier2.stat.CanShowWithLoadedMods())
                        {
                            yield return new StatDrawEntry(StatCategoryDefOf.CapacityEffects, statModifier2.stat.LabelCap, statModifier2.ToStringAsFactor + " (" + conditionalStatAffecters[num2].Label + ")", statModifier2.stat.description, 4070);

                        }
                    }
                }
                for (int num5 = 0; num5 < conditionalStatAffecters.Count; num5++)
                {
                    if (conditionalStatAffecters[num5].statOffsets.NullOrEmpty())
                    {
                        continue;
                    }
                    for (int num6 = 0; num6 < conditionalStatAffecters[num5].statOffsets.Count; num6++)
                    {
                        StatModifier statModifier4 = conditionalStatAffecters[num5].statOffsets[num6];
                        if (statModifier4.stat.CanShowWithLoadedMods())
                        {
                            yield return new StatDrawEntry(StatCategoryDefOf.CapacityEffects, statModifier4.stat.LabelCap, statModifier4.ToStringAsFactor + " (" + conditionalStatAffecters[num6].Label + ")", statModifier4.stat.description, 4070);
                        }
                    }
                }
            }

        }

    }
}
