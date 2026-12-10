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
            if (comp?.attributes?.Contains(attribute) == true) return;
            comp?.attributes?.Add(attribute);
            comp?.AddUnlockedWorkTypes(attribute);
            comp?.AddUnlockedWorkGivers(attribute);
            comp?.cachedLeatherColor = Color.white;
            comp?.InvalidateDescription();
            Pawn pawn = comp?.parent as Pawn;
            if (pawn != null)
            {
                foreach (StatModifier statModifier in attribute.statFactors)
                {
                    statModifier.stat.Worker.ClearCacheForThing(pawn);

                }
                foreach (StatModifier statModifier2 in attribute.statOffsets)
                {
                    statModifier2.stat.Worker.ClearCacheForThing(pawn);
                }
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

            comp.RemoveUnlockedWorkTypes(attribute);
            comp.RemoveUnlockedWorkGivers(attribute);
            comp.cachedLeatherColor = Color.white;
            comp.InvalidateDescription();
            Pawn pawn = comp?.parent as Pawn;
            if (pawn != null)
            {
                foreach (StatModifier statModifier in attribute.statFactors)
                {
                    statModifier.stat.Worker.ClearCacheForThing(pawn);
                }
                foreach (StatModifier statModifier2 in attribute.statOffsets)
                {
                    statModifier2.stat.Worker.ClearCacheForThing(pawn);
                }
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

        public static void SpawnRandomMonster(IntVec3 pos, Map map, int powerLevelOverride = -1, bool doPostSpawn = false, Pawn existingPawn = null, bool onlyHostile = true)
        {
            HashSet<string> collatedTags = new HashSet<string>();
            CompMonsterWithAttributes comp;
            Pawn pawn = null;

            // Choosing the body, which also chooses the ThingDef of the monster
            if (existingPawn is null)
            {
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
                pawn = PawnGenerator.GeneratePawn(chosenMonsterPawnKind, faction, map.Tile);

                comp = pawn.MonsterAttributes;
                comp.attributesGenerated = true;
            }
            else
            {
                comp = existingPawn.MonsterAttributes;
            }


            //Initialize budget from override or monster Props
            int powerLevelBudget = powerLevelOverride == -1
                ? comp.Props.powerLevelBudget.RandomInRange
                : powerLevelOverride;

            if (comp.Props.forcedBodyAttribute != null && !comp.attributes.Contains(comp.Props.forcedBodyAttribute))
            {
                AddAttribute(comp, comp.Props.forcedBodyAttribute);

            }
            collatedTags.AddRange(comp.Props.forcedBodyAttribute.attributeTags);
            SpendBudget(ref powerLevelBudget, comp.Props.forcedBodyAttribute);



            //Select head attribute
            for (int i = 0; i < comp.Props.headAmount; i++)
            {
                List<MonsterAttributeDef> possibleHeadsInBudget = GetPossibleAttributes(comp, collatedTags, powerLevelBudget, x => x.category == InternalDefOf.VQEMH_Head);
                if (possibleHeadsInBudget.Count > 0)
                {
                    MonsterAttributeDef chosenHead = possibleHeadsInBudget.RandomElementByWeight(x => x.commonality);
                    AddAttribute(comp, chosenHead);
                    collatedTags.AddRange(chosenHead.attributeTags);
                    SpendBudget(ref powerLevelBudget, chosenHead);
                }
            }

            //Select leather attribute
            List<MonsterAttributeDef> possibleLeathersInBudget = GetPossibleAttributes(comp, collatedTags, powerLevelBudget, x => x.category == InternalDefOf.VQEMH_Leather);
            if (possibleLeathersInBudget.Count > 0)
            {
                MonsterAttributeDef chosenLeather = possibleLeathersInBudget.RandomElementByWeight(x => x.commonality);
                AddAttribute(comp, chosenLeather);
                collatedTags.AddRange(chosenLeather.attributeTags);
                SpendBudget(ref powerLevelBudget, chosenLeather);
            }

            //Select tail attribute
            for (int i = 0; i < comp.Props.tailAmount; i++)
            {
                List<MonsterAttributeDef> possibleTailsInBudget = GetPossibleAttributes(comp, collatedTags, powerLevelBudget, x => x.category == InternalDefOf.VQEMH_Tail);
                if (possibleTailsInBudget.Count > 0)
                {
                    MonsterAttributeDef chosenTail = possibleTailsInBudget.RandomElementByWeight(x => x.commonality);
                    AddAttribute(comp, chosenTail);
                    collatedTags.AddRange(chosenTail.attributeTags);
                    SpendBudget(ref powerLevelBudget, chosenTail);
                }
            }

            //Select wing attribute, if possible (chanceForWings is on the comp Props)
            if (Rand.Chance(comp.Props.chanceForWings))
            {
                List<MonsterAttributeDef> possibleWingsInBudget = GetPossibleAttributes(comp, collatedTags, powerLevelBudget, x => x.category == InternalDefOf.VQEMH_Wings);
                if (possibleWingsInBudget.Count > 0)
                {
                    MonsterAttributeDef chosenWing = possibleWingsInBudget.RandomElementByWeight(x => x.commonality);
                    AddAttribute(comp, chosenWing);
                    collatedTags.AddRange(chosenWing.attributeTags);
                    SpendBudget(ref powerLevelBudget, chosenWing);
                }
            }

            //Select essential attachment attributes
            for (int i = 0; i < comp.Props.essentialAttachmentAmount; i++)
            {
                List<MonsterAttributeDef> possibleEssentialAttachmentInBudget = GetPossibleAttributes(comp, collatedTags, powerLevelBudget, x => x.category == InternalDefOf.VQEMH_EssentialAttachment);
                if (possibleEssentialAttachmentInBudget.Count > 0)
                {
                    MonsterAttributeDef chosenEssentialAttachment = possibleEssentialAttachmentInBudget.RandomElementByWeight(x => x.commonality);
                    AddAttribute(comp, chosenEssentialAttachment);
                    collatedTags.AddRange(chosenEssentialAttachment.attributeTags);
                    SpendBudget(ref powerLevelBudget, chosenEssentialAttachment);
                }
            }

            //Add the forced attributes if there are any, and respecting the exclusion and prerequisites of the parts added so far
            foreach (MonsterAttributeDef forcedAttribute in comp.Props.forcedAttributes)
            {
                if (forcedAttribute.exclusionTags.ContainsAny(collatedTags))
                    continue;

                if (!collatedTags.ContainsAll(forcedAttribute.prerequisiteTags))
                    continue;

                AddAttribute(comp, forcedAttribute);
                collatedTags.AddRange(forcedAttribute.attributeTags);
                SpendBudget(ref powerLevelBudget, forcedAttribute);
            }

            //Do the rest of the attributes, Attachment and Misc, in a loop, spending the remaining budget
            while (powerLevelBudget > 0 && comp.attributes.Count < comp.Props.maxAmountOfAttributes)
            {
                int attachmentCount = comp.attributes.Count(x => x.category == InternalDefOf.VQEMH_Attachment);

                List<MonsterAttributeDef> possibleMiscsInBudget = GetPossibleAttributes(comp, collatedTags, powerLevelBudget, x =>
                    x.category == InternalDefOf.VQEMH_Misc ||
                    (x.category == InternalDefOf.VQEMH_Attachment && attachmentCount < comp.Props.attachmentAmount), true);

                if (possibleMiscsInBudget.Count > 0)
                {
                    MonsterAttributeDef chosenMisc = possibleMiscsInBudget.RandomElementByWeight(x => x.commonality);
                    AddAttribute(comp, chosenMisc);
                    collatedTags.AddRange(chosenMisc.attributeTags);
                    SpendBudget(ref powerLevelBudget, chosenMisc);
                }
                else
                {
                    break;
                }
            }

            MonsterNameUtility.EnsureName(comp);

            if (existingPawn is null)
            {
                GenSpawn.Spawn(pawn, pos, map);
                if (doPostSpawn)
                {
                    PostPawnSpawn(pawn);
                }
                pawn.ScalingData();
               
            }
            else
            {
                existingPawn.ScalingData();
             
            }
        }

        private static List<MonsterAttributeDef> GetPossibleAttributes(CompMonsterWithAttributes comp, HashSet<string> collatedTags, int powerLevelBudget,
            Func<MonsterAttributeDef, bool> categoryPredicate, bool excludeExisting = false)
        {
            return DefDatabase<MonsterAttributeDef>.AllDefsListForReading.Where(x => (!excludeExisting || !comp.attributes.Contains(x))
            && x.powerLevel <= powerLevelBudget && categoryPredicate(x) && comp.Props.partsPacks.ContainsAny(x.belongsToPartsPacks)
            && collatedTags.ContainsNone(x.exclusionTags) && collatedTags.ContainsAll(x.prerequisiteTags)).ToList();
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
