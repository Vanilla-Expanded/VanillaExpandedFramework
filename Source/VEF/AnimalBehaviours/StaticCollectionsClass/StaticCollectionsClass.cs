
using Verse;
using System;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using VEF.CacheClearing;


namespace VEF.AnimalBehaviours
{
    [StaticConstructorOnStartup]
    public static class StaticCollectionsClass
    {

        //This static class stores lists of animals and pawns for different things.

        // A list of animals that will only spawn on maps with rivers
        public static List<ThingDef> riverAnimals = new List<ThingDef>();

        // A list of animals that will only spawn on maps with coasts
        public static List<ThingDef> coastAnimals = new List<ThingDef>();

        // A list of animals that don't have taming decay
        public static HashSet<ThingDef> notamingdecay_animals = new HashSet<ThingDef>();

        // A list of animals for ComLastStand    
        public static IDictionary<Thing, float> lastStand_animals = new Dictionary<Thing, float>();

        // A list of animals disabled from quests. Loaded once from XML lists in this class' constructor
        [NoCacheClearing]
        public static HashSet<PawnKindDef> questDisabledAnimals = new HashSet<PawnKindDef>();

        // An integer with the current number of animal control hubs built
        public static int numberOfAnimalControlHubsBuilt = 0;   

        public static bool IsAbilityUserAnimal(this Pawn pawn)
        {
            return pawn.abilityUsingAnimal && pawn.Faction?.IsPlayer==true && pawn.MentalState is null;
        }

        public static bool IsLastStandAnimal(this Pawn pawn)
        {
            return lastStand_animals.ContainsKey(pawn);
        }

        public static float LastStandAnimalRate(this Pawn pawn)
        {
            return lastStand_animals[pawn];
        }

        public static bool TryGetLastStandAnimalRate(this Pawn pawn, out float rate)
        {
            return lastStand_animals.TryGetValue(pawn, out rate);
        }

        public static bool IsDraftableControllableAnimal(this Pawn pawn)
        {
            return pawn.draftableAnimal && pawn.Faction != null && pawn.Faction.IsPlayer && pawn.MentalState is null;
        }
        public static void AddDraftableAnimalToList(Pawn pawn)
        {
            pawn?.draftableAnimal = true;          
        }

        public static void RemoveDraftableAnimalFromList(Pawn pawn)
        {
            pawn?.draftableAnimal = false;          
        }

        public static void AddCanEquipWeaponsAnimalToList(Pawn pawn)
        {
            pawn?.weaponWieldingAnimal = true;
        }

        public static void RemoveCanEquipWeaponsAnimalFromList(Pawn pawn)
        {
            pawn?.weaponWieldingAnimal = false;
        }

        public static void AddLastStandAnimalToList(Thing thing, float rate)
        {

            if (!lastStand_animals.ContainsKey(thing))
            {
                lastStand_animals.Add(thing,rate);
                
            }
        }

        public static void RemoveLastStandAnimalFromList(Thing thing)
        {
            if (lastStand_animals.ContainsKey(thing))
            {
                lastStand_animals.Remove(thing);
            }

        }

        public static void AddAbilityUsingAnimalToList(Pawn pawn)
        {
            pawn?.abilityUsingAnimal = true;
        }

        public static void RemoveAbilityUsingFromList(Pawn pawn)
        {
            pawn?.abilityUsingAnimal = false;
        }

        public static void AddNoDiseasesAnimalToList(Pawn pawn)
        {
            pawn?.noDiseaseAnimal = true;
        }

        public static void RemoveNoDiseasesAnimalFromList(Pawn pawn)
        {
            pawn?.noDiseaseAnimal = false;
        }

        public static void AddFloatingAnimalToList(Pawn pawn)
        {
            pawn?.floatingAnimal = true;           
        }

        public static void RemoveFloatingAnimalFromList(Pawn pawn)
        {
            pawn?.floatingAnimal = false;
        }

        public static void AddWaterstridingPawnToList(Pawn pawn)
        {
            pawn?.waterStridingAnimal = true;           
        }

        public static void RemoveWaterstridingPawnFromList(Pawn pawn)
        {
            pawn?.waterStridingAnimal = false;
        }

        public static void AddNoTamingDecayAnimalToList(ThingDef thing)
        {

            if (!notamingdecay_animals.Contains(thing))
            {
                notamingdecay_animals.Add(thing);
            }
        }

        public static void RemoveNoTamingDecayAnimalFromList(ThingDef thing)
        {
            if (notamingdecay_animals.Contains(thing))
            {
                notamingdecay_animals.Remove(thing);
            }

        }

        public static bool IsNoTamingDecayAnimal(this ThingDef pawn)
        {
            return notamingdecay_animals.Contains(pawn);
        }

        public static void AddNoFilthAnimalToList(Pawn pawn)
        {
            pawn?.noFilthAnimal = true;
        }

        public static void RemoveNoFilthAnimalFromList(Pawn pawn)
        {
            pawn?.noFilthAnimal = false;
        }

        public static void AddNotFleeingAnimalToList(Pawn pawn)
        {
            pawn?.notFleeingAnimal = true;
        }

        public static void RemoveNotFleeingAnimalFromList(Pawn pawn)
        {
            pawn?.notFleeingAnimal = false;
        }

        public static void AddWeirdEaterAnimalToList(Pawn pawn)
        {
            pawn?.weirdEaterAnimal = true;
        }

        public static void RemoveWeirdEaterAnimalFromList(Pawn pawn)
        {
            pawn?.weirdEaterAnimal = false;
        }

        public static void AddControlHubBuilt()
        {
            numberOfAnimalControlHubsBuilt++;
        }

        public static void RemoveControlHubBuilt()
        {
            if (numberOfAnimalControlHubsBuilt > 0)
            {
                numberOfAnimalControlHubsBuilt--;
            }

        }


        static StaticCollectionsClass()
        {
            ClearCaches.clearCacheTypes.Add(typeof(StaticCollectionsClass));
            
            HashSet<AnimalsDisabledFromQuestsDef> allUnaffectedLists = DefDatabase<AnimalsDisabledFromQuestsDef>.AllDefsListForReading.ToHashSet();
            foreach (AnimalsDisabledFromQuestsDef individualList in allUnaffectedLists)
            {
                questDisabledAnimals.AddRange(individualList.disabledFromQuestsPawns);
            }

            List<RiverNeedingAnimalDef> riverAnimalsTotal = DefDatabase<RiverNeedingAnimalDef>.AllDefsListForReading;
            foreach (RiverNeedingAnimalDef individualList in riverAnimalsTotal)
            {
                foreach (ThingDef animal in individualList.riverNeedingAnimals)
                {
                    riverAnimals.Add(animal);
                }
            }

            List<CoastNeedingAnimalDef> coastAnimalsTotal = DefDatabase<CoastNeedingAnimalDef>.AllDefsListForReading;
            foreach (CoastNeedingAnimalDef individualList in coastAnimalsTotal)
            {
                foreach (ThingDef animal in individualList.coastNeedingAnimals)
                {
                    coastAnimals.Add(animal);
                }
            }

        }




    }
}
