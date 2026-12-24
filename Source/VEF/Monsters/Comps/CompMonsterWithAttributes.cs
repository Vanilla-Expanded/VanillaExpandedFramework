using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using VEF.AestheticScaling;
using Verse;


namespace VEF.Monsters
{
    public class CompMonsterWithAttributes : ThingComp
    {

        public List<MonsterAttributeDef> attributes = new List<MonsterAttributeDef>();
        public Color cachedLeatherColor = Color.white;
        public bool hasGeneratedName;
        public string generatedDescription;
        private int descriptionVersion;
        public bool attributesGenerated;
        public bool alignmentPreview;
        public Rot4 alignmentPreviewRotation = Rot4.South;
        public Dictionary<WorkTypeDef, int> unlockedWorkTypeCounts = new Dictionary<WorkTypeDef, int>();
        List<WorkTypeDef> dictionaryWorkTypeList;
        List<int> dictionaryAmountList;
        public Dictionary<WorkGiverDef, int> unlockedWorkGiverCounts = new Dictionary<WorkGiverDef, int>();
        List<WorkGiverDef> dictionaryWorkGiverList;
        List<int> dictionaryWorkGiverAmountList;
        public List<WorkGiver> cachedUnlockedWorkGivers = new List<WorkGiver>();
        public bool active = true;
        public string buildingDescription;

        public string Description
        {
            get
            {
                if (generatedDescription.NullOrEmpty() || descriptionVersion != MonsterDescriptionUtility.FormatVersion)
                {
                    generatedDescription = MonsterDescriptionUtility.GenerateDescription(this);
                    descriptionVersion = MonsterDescriptionUtility.FormatVersion;
                }
                return generatedDescription;
            }
        }

        public void InvalidateDescription()
        {
            generatedDescription = null;
        }


        public CompProperties_MonsterWithAttributes Props => (CompProperties_MonsterWithAttributes)props;

        public override void Initialize(CompProperties props)
        {
            base.Initialize(props);

            parent.MonsterAttributes = this;

        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            Pawn pawn = parent as Pawn;
            if (pawn is null) return;

            if (alignmentPreview && pawn != null)
            {
                pawn.Rotation = alignmentPreviewRotation;
                return;
            }
            if (Props.goManhunterOnSpawn)
            {
                pawn?.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent);
            }
            if (Props.forcedBodyAttribute != null && !attributes.Contains(Props.forcedBodyAttribute))
            {
                MonsterAttributeUtility.AddAttribute(this, Props.forcedBodyAttribute);
            }
            if (!respawningAfterLoad && !attributesGenerated)
            {

                MonsterAttributeUtility.GenerateAttributes(this);
                pawn.ScalingData();
            }
            if (Props.useProceduralDescription)
            {
                MonsterNameUtility.EnsureName(this);
                //Yeet the description 
                _ = Description;
            }

        }

        public void ApplyData(MonsterData data)
        {
            foreach (var attribute in data.attributes)
            {
                MonsterAttributeUtility.AddAttribute(this, attribute);
            }
            cachedLeatherColor = data.leatherColor;
            if (data.name is not null)
            {
                ((Pawn)parent).Name = new NameSingle(data.name);
                hasGeneratedName = true;
            }
            generatedDescription = data.description;
            descriptionVersion = MonsterDescriptionUtility.FormatVersion;
            attributesGenerated = true;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();

            Scribe_Collections.Look(ref attributes, "attributes", LookMode.Def);
            Scribe_Values.Look(ref cachedLeatherColor, "cachedLeatherColor", Color.white);
            Scribe_Values.Look(ref hasGeneratedName, "hasGeneratedName");
            Scribe_Values.Look(ref generatedDescription, "generatedDescription");
            Scribe_Values.Look(ref descriptionVersion, "descriptionVersion");
            Scribe_Values.Look(ref attributesGenerated, "attributesGenerated");
            Scribe_Values.Look(ref alignmentPreview, "alignmentPreview");
            Scribe_Values.Look(ref alignmentPreviewRotation, "alignmentPreviewRotation", Rot4.South);
            Scribe_Collections.Look(ref unlockedWorkTypeCounts, "unlockedWorkTypeCounts", LookMode.Def, LookMode.Value, ref dictionaryWorkTypeList, ref dictionaryAmountList);
            Scribe_Collections.Look(ref unlockedWorkGiverCounts, "unlockedWorkGiverCounts", LookMode.Def, LookMode.Value, ref dictionaryWorkGiverList, ref dictionaryWorkGiverAmountList);

            if (Scribe.mode == LoadSaveMode.PostLoadInit && parent is Pawn pawn && pawn.Name?.IsValid == true)
            {
                hasGeneratedName = true;
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                RebuildUnlockedWorkGivers();
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo item in base.CompGetGizmosExtra())
            {
                yield return item;
            }

            if (DebugSettings.ShowDevGizmos && parent is Pawn pawn && pawn.IsColonyAnimal)
            {
                Command_Action command_Action = new Command_Action();
                command_Action.defaultLabel = "DEV: Do birth";
                command_Action.action = delegate
                {
                    Pawn pawn = parent as Pawn;
                    Hediff pregnantHediff = pawn?.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Pregnant);
                    if (pregnantHediff != null)
                    {
                        pregnantHediff.Severity = 1;
                    }
                    else Messages.Message("VRE_NotPregnant".Translate(), pawn, MessageTypeDefOf.RejectInput);
                };
                yield return command_Action;
            }
        }

        // All these helper methods cache workgivers and types to try and reduce the impact

        public bool HasUnlockedWorkType(WorkTypeDef workType)
        {
            return unlockedWorkTypeCounts.ContainsKey(workType);
        }
        public bool HasUnlockedWorkGiver(WorkGiverDef workGiver)
        {
            return unlockedWorkGiverCounts.ContainsKey(workGiver);
        }

        public void AddUnlockedWorkTypes(MonsterAttributeDef attribute)
        {
            if (attribute.unlockedWorkTypes == null) return;

            foreach (WorkTypeDef workType in attribute.unlockedWorkTypes)
            {
                if (unlockedWorkTypeCounts.TryGetValue(workType, out int count))
                {
                    unlockedWorkTypeCounts[workType] = count + 1;
                }
                else
                {
                    unlockedWorkTypeCounts.Add(workType, 1);
                }
            }
        }
        public void AddUnlockedWorkGivers(MonsterAttributeDef attribute)
        {
            if (attribute.unlockedWorkGivers == null) return;

            foreach (WorkGiverDef workGiver in attribute.unlockedWorkGivers)
            {
                if (unlockedWorkGiverCounts.TryGetValue(workGiver, out int count))
                {
                    unlockedWorkGiverCounts[workGiver] = count + 1;
                }
                else
                {
                    unlockedWorkGiverCounts.Add(workGiver, 1);
                }
            }
        }

        public void RemoveUnlockedWorkTypes(MonsterAttributeDef attribute)
        {
            if (attribute.unlockedWorkTypes == null) return;

            foreach (WorkTypeDef workType in attribute.unlockedWorkTypes)
            {
                if (unlockedWorkTypeCounts.TryGetValue(workType, out int count))
                {
                    if (count <= 1)
                    {
                        unlockedWorkTypeCounts.Remove(workType);
                    }
                    else
                    {
                        unlockedWorkTypeCounts[workType] = count - 1;
                    }
                }
            }
        }
        public void RemoveUnlockedWorkGivers(MonsterAttributeDef attribute)
        {
            if (attribute.unlockedWorkGivers == null) return;

            foreach (WorkGiverDef workGiver in attribute.unlockedWorkGivers)
            {
                if (unlockedWorkGiverCounts.TryGetValue(workGiver, out int count))
                {
                    if (count <= 1)
                    {
                        unlockedWorkGiverCounts.Remove(workGiver);
                    }
                    else
                    {
                        unlockedWorkGiverCounts[workGiver] = count - 1;
                    }
                }
            }
        }
        public void RebuildUnlockedWorkGivers()
        {
            cachedUnlockedWorkGivers.Clear();

            HashSet<WorkGiverDef> added = new HashSet<WorkGiverDef>();

            foreach (WorkTypeDef workType in unlockedWorkTypeCounts.Keys)
            {
                foreach (WorkGiverDef workGiverDef in workType.workGiversByPriority)
                {
                    if (added.Add(workGiverDef))
                    {
                        cachedUnlockedWorkGivers.Add(workGiverDef.Worker);
                    }
                }
            }

            foreach (WorkGiverDef workGiverDef in unlockedWorkGiverCounts.Keys)
            {
                if (added.Add(workGiverDef))
                {
                    cachedUnlockedWorkGivers.Add(workGiverDef.Worker);
                }
            }
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
        {
            yield return new StatDrawEntry(StatCategoryDefOf.BasicsImportant,"VQEMH_MaximumAttributes".Translate(),Props.maxAmountOfAttributes.ToString(),"VQEMH_MaximumAttributesDesc".Translate(),4080);

            if (attributes.NullOrEmpty())yield break;

            foreach (MonsterAttributeDef attribute in attributes)
            {
                if (!attribute.statOffsets.NullOrEmpty())
                {
                    foreach (StatModifier modifier in attribute.statOffsets)
                    {
                        StatDef stat = modifier.stat;
                        float value = modifier.value;

                        StringBuilder report = new StringBuilder(stat.description);
                        report.AppendLine();
                        report.AppendLine();
                        report.AppendLine("VQEMH_AffectedByAttribute".Translate(attribute.LabelCap));
                        report.AppendLine("VQEMH_StatOffset".Translate() + ": " + stat.ValueToString(value, ToStringNumberSense.Offset));

                        yield return new StatDrawEntry(InternalDefOf.VEF_AttributeStatOffsets, stat, value, StatRequest.ForEmpty(), ToStringNumberSense.Offset, null, forceUnfinalizedMode: true).SetReportText(report.ToString());
                    }
                }

                if (!attribute.statFactors.NullOrEmpty())
                {
                    foreach (StatModifier modifier in attribute.statFactors)
                    {
                        StatDef stat = modifier.stat;
                        float value = modifier.value;

                        StringBuilder report = new StringBuilder(stat.description);
                        report.AppendLine();
                        report.AppendLine();
                        report.AppendLine("VQEMH_AffectedByAttribute".Translate(attribute.LabelCap));
                        report.AppendLine("VQEMH_StatFactor".Translate() + ": " + stat.ValueToString(value, ToStringNumberSense.Factor));

                        yield return new StatDrawEntry(InternalDefOf.VEF_AttributeStatFactors, stat, value, StatRequest.ForEmpty(), ToStringNumberSense.Factor, null, forceUnfinalizedMode: true).SetReportText(report.ToString());
                    }
                }

                if (!attribute.equippedStatOffsets.NullOrEmpty())
                {
                    foreach (StatModifier modifier in attribute.equippedStatOffsets)
                    {
                        StatDef stat = modifier.stat;
                        float value = modifier.value;

                        StringBuilder report = new StringBuilder(stat.description);
                        report.AppendLine();
                        report.AppendLine();
                        report.AppendLine("VQEMH_AffectedByAttribute".Translate(attribute.LabelCap));
                        report.AppendLine("VQEMH_StatOffset".Translate() + ": " +stat.ValueToString(value, ToStringNumberSense.Offset, !stat.formatString.NullOrEmpty()));

                        yield return new StatDrawEntry(InternalDefOf.VEF_AttributeEquippedStatOffsets,stat,value,StatRequest.ForEmpty(),ToStringNumberSense.Offset,null,forceUnfinalizedMode: true).SetReportText(report.ToString());
                    }
                }

                if (!attribute.equippedStatFactors.NullOrEmpty())
                {
                    foreach (StatModifier modifier in attribute.equippedStatFactors)
                    {
                        StatDef stat = modifier.stat;
                        float value = modifier.value;

                        StringBuilder report = new StringBuilder(stat.description);
                        report.AppendLine();
                        report.AppendLine();
                        report.AppendLine("VQEMH_AffectedByAttribute".Translate(attribute.LabelCap));
                        report.AppendLine("VQEMH_StatFactor".Translate() + ": " +stat.ValueToString(value, ToStringNumberSense.Factor));

                        yield return new StatDrawEntry(InternalDefOf.VEF_AttributeEquippedStatFactors, stat,value,StatRequest.ForEmpty(),ToStringNumberSense.Factor,null,forceUnfinalizedMode: true).SetReportText(report.ToString());
                    }
                }
            }
        }

    }
}
