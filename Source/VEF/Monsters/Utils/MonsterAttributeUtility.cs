using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;
using VEF.AestheticScaling;
using Verse;
using Verse.AI.Group;

namespace VEF.Monsters
{
    public static class MonsterAttributeUtility
    {

        public static int GetTotalPowerLevel(CompMonsterWithAttributes comp)
        {
            int totalPowerLevel = 0;
            foreach (MonsterAttributeDef attribute in comp.attributes)
            {
                totalPowerLevel += attribute.powerLevel;
            }
            return totalPowerLevel;
        }

        public static void AddAttribute(CompMonsterWithAttributes comp, MonsterAttributeDef attribute)
        {
            if (comp?.attributes?.Contains(attribute) == true || attribute is null) return;
            comp?.attributes?.Add(attribute);         
            comp?.cachedLeatherColor = Color.white;
            comp?.InvalidateDescription();

            foreach (StatModifier statModifier in attribute.statFactors)
            {
                statModifier.stat.Worker.ClearCacheForThing(comp.parent);
                if (statModifier.stat == StatDefOf.MaxHitPoints) { comp.parent.HitPoints = comp.parent.MaxHitPoints; }              
            }
            foreach (StatModifier statModifier2 in attribute.statOffsets)
            {
                statModifier2.stat.Worker.ClearCacheForThing(comp.parent);
                if (statModifier2.stat == StatDefOf.MaxHitPoints) { comp.parent.HitPoints = comp.parent.MaxHitPoints; }
            }
            Pawn pawn = comp.parent as Pawn;
            if (pawn != null)
            {
                comp?.AddUnlockedWorkTypes(attribute);
                comp?.AddUnlockedWorkGivers(attribute);
                if (attribute.hediffToAdd != null)
                {
                    pawn.health.AddHediff(attribute.hediffToAdd);
                }
                if (attribute.abilityToAdd != null)
                {
                    if (pawn.abilities is null)
                    {
                        pawn.abilities = new Pawn_AbilityTracker(pawn);
                    }
                    pawn.abilities.GainAbility(attribute.abilityToAdd);
                }
                if (attribute.weaponToAdd != null)
                {
                    if (pawn.equipment == null)
                    {
                        pawn.equipment = new Pawn_EquipmentTracker(pawn);
                    }
                    if (pawn.apparel == null)
                    {
                        pawn.apparel = new Pawn_ApparelTracker(pawn);
                    }
                    if (pawn.equipment?.Primary?.def != null)
                    {
                        pawn.equipment?.DestroyEquipment(pawn.equipment.Primary);

                    }
                    ThingDef stuff = GenStuff.RandomStuffFor(attribute.weaponToAdd);
                    ThingWithComps newEq = (ThingWithComps)ThingMaker.MakeThing(attribute.weaponToAdd, stuff);
                    pawn.equipment.AddEquipment(newEq);
                }
            }
            comp?.RebuildUnlockedWorkGivers();
        }

        public static void AddRandomAttribute(CompMonsterWithAttributes comp, MonsterAttributeCategoryDef attributeCategory, string partsPack)
        {
            MonsterAttributeDef attribute = DefDatabase<MonsterAttributeDef>.AllDefsListForReading.Where(x => x.category == attributeCategory && x.belongsToPartsPacks.Contains(partsPack)).RandomElementByWeight(x => x.commonality);
            AddAttribute(comp, attribute);

        }

        public static void RemoveAttribute(CompMonsterWithAttributes comp, MonsterAttributeDef attribute)
        {
            if (comp?.attributes?.Remove(attribute) != true) return;         
            comp.cachedLeatherColor = Color.white;
            comp.InvalidateDescription();
            foreach (StatModifier statModifier in attribute.statFactors)
            {
                statModifier.stat.Worker.ClearCacheForThing(comp.parent);
            }
            foreach (StatModifier statModifier2 in attribute.statOffsets)
            {
                statModifier2.stat.Worker.ClearCacheForThing(comp.parent);
            }
            Pawn pawn = comp?.parent as Pawn;
            if (pawn != null)
            {
                comp.RemoveUnlockedWorkTypes(attribute);
                comp.RemoveUnlockedWorkGivers(attribute);
                if (attribute.hediffToAdd != null)
                {
                    Hediff hediffToRemove = pawn.health.hediffSet.GetFirstHediffOfDef(attribute.hediffToAdd);
                    if (hediffToRemove != null)
                    {
                        pawn.health.RemoveHediff(hediffToRemove);
                    }
                }
                if (attribute.abilityToAdd != null && pawn.abilities != null)
                {
                    pawn.abilities.RemoveAbility(attribute.abilityToAdd);
                }
                if (attribute.weaponToAdd != null && pawn.equipment?.Primary.def == attribute.weaponToAdd)
                {
                    pawn.equipment?.DestroyEquipment(pawn.equipment.Primary);

                }
            }
            comp?.RebuildUnlockedWorkGivers();
        }

        public static void SpawnRandomMonster(IntVec3 pos, Map map, int powerLevelOverride = -1, bool doPostSpawn = false, bool onlyHostile = true)
        {
            // Choosing the body, which also chooses the ThingDef of the monster
            List<ThingDef> possibleBaseAnimalsWithBodyInBudget = StaticCollections.monsters.Where(x =>
                x.GetCompProperties<CompProperties_MonsterWithAttributes>() is CompProperties_MonsterWithAttributes compProperties &&
                compProperties.forcedBodyAttribute != null &&
                (powerLevelOverride == -1 || compProperties.forcedBodyAttribute.powerLevel <= powerLevelOverride) &&
                (!onlyHostile || compProperties.goManhunterOnSpawn)).ToList();

            if (possibleBaseAnimalsWithBodyInBudget.Count == 0) return;

            ThingDef chosenMonster = possibleBaseAnimalsWithBodyInBudget.RandomElementByWeight(x =>
                x.GetCompProperties<CompProperties_MonsterWithAttributes>() is CompProperties_MonsterWithAttributes compProperties
                    ? compProperties.forcedBodyAttribute.commonality
                    : 0f);

            PawnKindDef chosenMonsterPawnKind = DefDatabase<PawnKindDef>.AllDefsListForReading.Where(x => x.race == chosenMonster).First();
            Faction faction = FactionUtility.DefaultFactionFrom(chosenMonsterPawnKind.defaultFactionDef);
            var pawn = PawnGenerator.GeneratePawn(chosenMonsterPawnKind, faction, map.Tile);
            GenerateAttributes(pawn.MonsterAttributes, powerLevelOverride);

            GenSpawn.Spawn(pawn, pos, map);
            if (doPostSpawn)
            {
                PostPawnSpawn(pawn);
            }
            pawn.ScalingData();
        }

        public static void GenerateAttributes(CompMonsterWithAttributes comp, int powerLevelOverride = -1)
        {
            foreach (var attribute in RollAttributes(comp.Props, powerLevelOverride, comp.attributes))
            {
                AddAttribute(comp, attribute);
            }
            comp.attributesGenerated = true;
            MonsterNameUtility.EnsureName(comp);
        }

        public static List<MonsterAttributeDef> RollAttributes(CompProperties_MonsterWithAttributes props, int powerLevelOverride, List<MonsterAttributeDef> startingAttributes)
        {
            var attributes = new List<MonsterAttributeDef>(startingAttributes);
            HashSet<string> collatedTags = [];

            //Initialize budget from override or monster Props
            int powerLevelBudget = powerLevelOverride == -1
                ? props.powerLevelBudget.RandomInRange
                : powerLevelOverride;

            Add(props.forcedBodyAttribute);

            //Select head attribute
            for (int i = 0; i < props.headAmount; i++)
            {
                TryAddRandom(x => x.category == InternalDefOf.VQEMH_Head);
            }

            //Select leather attribute
            TryAddRandom(x => x.category == InternalDefOf.VQEMH_Leather);

            //Select tail attribute
            for (int i = 0; i < props.tailAmount; i++)
            {
                TryAddRandom(x => x.category == InternalDefOf.VQEMH_Tail);
            }

            //Select wing attribute, if possible (chanceForWings is on the comp Props)
            if (Rand.Chance(props.chanceForWings))
            {
                TryAddRandom(x => x.category == InternalDefOf.VQEMH_Wings);
            }

            //Select essential attachment attributes
            for (int i = 0; i < props.essentialAttachmentAmount; i++)
            {
                TryAddRandom(x => x.category == InternalDefOf.VQEMH_EssentialAttachment);
            }

            //Add the forced attributes if there are any, and respecting the exclusion and prerequisites of the parts added so far
            foreach (var forcedAttribute in props.forcedAttributes)
            {
                if (forcedAttribute.exclusionTags.ContainsAny(collatedTags) || !collatedTags.ContainsAll(forcedAttribute.prerequisiteTags))
                {
                    continue;
                }

                Add(forcedAttribute);
            }

            //Do the rest of the attributes, Attachment and Misc, in a loop, spending the remaining budget
            while (powerLevelBudget > 0 && attributes.Count < props.maxAmountOfAttributes)
            {
                var attachmentCount = attributes.Count(x => x.category == InternalDefOf.VQEMH_Attachment);

                if (!TryAddRandom(x => !attributes.Contains(x) && (x.category == InternalDefOf.VQEMH_Misc ||
                    x.category == InternalDefOf.VQEMH_Attachment && attachmentCount < props.attachmentAmount)))
                {
                    break;
                }
            }

            return attributes;

            bool TryAddRandom(Func<MonsterAttributeDef, bool> predicate)
            {
                var possibleAttributes = DefDatabase<MonsterAttributeDef>.AllDefsListForReading.Where(x =>
                    x.powerLevel <= powerLevelBudget && predicate(x) && props.partsPacks.ContainsAny(x.belongsToPartsPacks)
                    && collatedTags.ContainsNone(x.exclusionTags) && collatedTags.ContainsAll(x.prerequisiteTags)).ToList();
                if (possibleAttributes.Count == 0)
                {
                    return false;
                }
                Add(possibleAttributes.RandomElementByWeight(x => x.commonality));
                return true;
            }

            void Add(MonsterAttributeDef attribute)
            {
                attributes.AddDistinct(attribute);
                collatedTags.AddRange(attribute.attributeTags);
                SpendBudget(ref powerLevelBudget, attribute);
            }
        }
        private static void SpendBudget(ref int budget, MonsterAttributeDef attribute)
        {
            budget = Math.Max(0, budget - attribute.powerLevel);
        }

        public static void PostPawnSpawn(Pawn pawn)
        {
            if (pawn.Spawned && pawn.Faction != null && pawn.Faction != Faction.OfPlayer)
            {
                Lord lord = null;
                if (pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction).Any((Pawn p) => p != pawn))
                {
                    lord = ((Pawn)GenClosest.ClosestThing_Global(pawn.Position, pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction), 99999f, (Thing p) => p != pawn && ((Pawn)p).GetLord() != null))?.GetLord();
                }
                if (lord == null || !lord.CanAddPawn(pawn))
                {
                    lord = LordMaker.MakeNewLord(pawn.Faction, new LordJob_DefendPoint(pawn.Position), Find.CurrentMap);
                }
                if (lord != null && lord.LordJob.CanAutoAddPawns)
                {
                    lord.AddPawn(pawn);
                }
            }
            pawn.Rotation = Rot4.South;
        }

        public static void InheritAttributes(CompMonsterWithAttributes comp, List<MonsterAttributeDef> motherAttributes, List<MonsterAttributeDef> fatherAttributes, List<string> collatedTags, Func<MonsterAttributeDef, bool> predicate, int amount)
        {
            for (int i = 0; i < amount; i++)
            {
                List<MonsterAttributeDef> candidates = motherAttributes.Concat(fatherAttributes).Where(x => predicate(x) && !comp.attributes.Contains(x) && collatedTags.ContainsNone(x.exclusionTags)).Distinct().ToList();

                if (candidates.Count == 0)
                {
                    break;
                }

                MonsterAttributeDef chosen = candidates.RandomElement();

                AddAttribute(comp, chosen);
                collatedTags.AddRange(chosen.attributeTags);
            }
        }

        public static bool ContainsNone<T>(this IEnumerable<T> source, IEnumerable<T> other)
        {
            return !source.Any(x => other.Contains(x));
        }

        public static bool ContainsAll<T>(this IEnumerable<T> source, IEnumerable<T> other)
        {
            return other.All(x => source.Contains(x));
        }

        public static bool ContainsAny<T>(this IEnumerable<T> source, IEnumerable<T> other)
        {
            return source.Any(x => other.Contains(x));
        }


    }
}
