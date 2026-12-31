using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using RimWorld;
using RimWorld.Planet;
using Unity.Jobs;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Noise;
using Verse.Sound;
using static HarmonyLib.Code;
using static PipeSystem.ProcessDef;

namespace PipeSystem
{
    public interface IFactoryExposedThingHolder
    {
        ThingOwner GetInnerContainer();
    }

    public class Process : IExposable, ILoadReferenceable
    {
        private List<ThingAndResourceOwner> ingredientsOwners;  // Process ingredients
        private ThingWithComps parent;                          // Parent thing
        private ProcessDef def;                                 // Process def
        public int tickLeft;                                   // Ticks left before produce
        private int currentResult = 0;                          // Currently handled result, in case one of them fails to spawn
		private int unplacedResultCount;
        public bool pickUpReady;                               // Is it ready to pick-up
        private float progress;                                 // Progress percent

        private bool suspended;                                 // Is process suspended
        private bool spawning;                                  // Should spawn as item?

        public int targetCount;                                // Number of time this process should repeat
        private int processCount;                               // Number of time this process repeated
        private float ruinedPercent;                            // Ruining (due to temp) percent
        public int ticksOrQualityTicks;
        public int cachedInitialTicks;

        public bool forceQualityOut = false;
        public QualityCategory qualityToForce;
        public QualityCategory qualityToOutput;
        public QualityCategory currentQuality;
        public BillRepeatModeDef repeatMode = BillRepeatModeDefOf.RepeatCount;
        public bool outputFactoryHopperIncorrect = false;
        public bool outputFactoryHopperTooFull = false;
        public bool interruptedByGillRot = false;

        private string id;                                      // Process ID

        private List<FloatMenuOption> qualitySelections;

        private List<IntVec3> adjCells;
        private List<CompResource> resultsCompResources;
        private List<CompResource> ingredientsCompResources;
        private List<FloatMenuOption> options;
        private AdvancedProcessorsManager advancedProcessorsManager;
        public CompAdvancedResourceProcessor advancedProcessor;
        protected Sustainer workingSoundSustainer;
        private Effecter effecter;
        public CompResource cachedBuildingCompResource;

        public bool IsRunning => ShouldDoNow() && !MissingIngredients;

        private List<Thing> GetThingsAndContainedItems(IntVec3 pos, Map map)
        {
            List<Thing> thingsOnCell = pos.GetThingList(map);
            if (thingsOnCell == null) return new List<Thing>();

            List<Thing> allThings = new List<Thing>(thingsOnCell);
            for (int i = 0; i < thingsOnCell.Count; i++)
            {
                var thing = thingsOnCell[i];
                if (thing is IFactoryExposedThingHolder container)
                {
                    var inner = container.GetInnerContainer();
                    if (inner != null)
                    {
                        allThings.AddRange(inner.ToList());
                    }
                }
            }
            return allThings;
        }

        /// <summary>
        /// Any missing ingredients? Loop over ingredientsOwners.
        /// </summary>
        public bool MissingIngredients
        {
            get
            {
                var missingStuff = false;
                for (int i = 0; i < ingredientsOwners.Count; i++)
                {
                    if (ingredientsOwners[i].Require)
                    {
                        missingStuff = true;
                        break;
                    }
                }
                return missingStuff;
            }
        }

        /// <summary>
        /// Cache the building's CompResource
        /// </summary>
        public CompResource BuildingCompResource
        {
            get
            {
                if (cachedBuildingCompResource is null)
                {
                    cachedBuildingCompResource = advancedProcessor.parent.TryGetComp<CompResource>();
                }
                return cachedBuildingCompResource;
            }
        }

        /// <summary>
        /// Color slighly red when shouldn't do now
        /// </summary>
        private Color BaseColor
        {
            get
            {
                if (ShouldDoNow())
                {
                    return Color.white;
                }
                return new Color(1f, 0.7f, 0.7f, 0.7f);
            }
        }

        /// <summary>
        /// Repeat text forever or Nx
        /// </summary>
        public string RepeatInfoText
        {
            get
            {
                if (repeatMode == BillRepeatModeDefOf.Forever)
                {
                    return "Forever".Translate();
                }
                if (repeatMode == BillRepeatModeDefOf.TargetCount)
                {
                    return ProcessUtility.CountResults(this) + "/" + targetCount;
                }
                return $"{targetCount - processCount}x";
            }
        }

        /// <summary>
        /// Repeat label Forever, Do X times or Do Until X
        /// </summary>
        public string RepeatLabel
        {
            get
            {
                if (repeatMode == BillRepeatModeDefOf.Forever)
                {
                    return BillRepeatModeDefOf.Forever.LabelCap;
                }
                if (repeatMode == BillRepeatModeDefOf.TargetCount)
                {
                    return BillRepeatModeDefOf.TargetCount.LabelCap;
                }
                return BillRepeatModeDefOf.RepeatCount.LabelCap;
            }
        }

        /// <summary>
        /// Repeat options, Forever, Do X times or Do Until X
        /// </summary>
        public List<FloatMenuOption> Options
        {
            get
            {
                if (options == null)
                {
                    options = new List<FloatMenuOption>
                    {
                        new FloatMenuOption(BillRepeatModeDefOf.RepeatCount.LabelCap, delegate
                        {
                            processCount = 0;
                            targetCount = 1;
                            repeatMode = BillRepeatModeDefOf.RepeatCount;
                            advancedProcessor.ProcessStack.Notify_ProcessChange();
                        }),
                        new FloatMenuOption(BillRepeatModeDefOf.TargetCount.LabelCap, delegate
                        {
                            processCount = ProcessUtility.CountResults(this);
                            targetCount = 1;
                            repeatMode = BillRepeatModeDefOf.TargetCount;
                            advancedProcessor.ProcessStack.Notify_ProcessChange();
                        }),
                        new FloatMenuOption(BillRepeatModeDefOf.Forever.LabelCap, delegate
                        {
                            processCount = 0;
                            targetCount = -1;
                            repeatMode = BillRepeatModeDefOf.Forever;
                            advancedProcessor.ProcessStack.Notify_ProcessChange();
                        })
                    };
                }
                return options;
            }
        }

        /// <summary>
        /// Ruined
        /// </summary>
        public bool RuinedByTemp => ruinedPercent >= 1f;

        public ProcessDef Def => def;
        public bool PickUpReady => pickUpReady;
        public float Progress
        {
            get
            {

                return progress;
            }
            set
            {
                progress = value;
            }
        }

        public int TickLeft => tickLeft;
        public List<ThingAndResourceOwner> IngredientsOwners => ingredientsOwners;
        public float RuinedPercent => ruinedPercent;

        public Process()
        { }

        private Process(ThingWithComps parent)
        {
            // Constructor used through ExposeData
            this.parent = parent;
        }

        public Process(ProcessDef processDef, ThingWithComps parent, QualityCategory forcedQuality = QualityCategory.Normal)
        {
            this.parent = parent;
            def = processDef;

            ticksOrQualityTicks = (def.ticksQuality.NullOrEmpty() ? def.ticks : def.ticksQuality[(int)forcedQuality]);
            cachedInitialTicks = ticksOrQualityTicks;

            CompAdvancedResourceProcessor comp = CachedCompAdvancedProcessor.GetFor(parent);
            if (comp != null)
            {
                ticksOrQualityTicks = (int)(ticksOrQualityTicks / comp.GetNotInRoomRoleFactor(parent));
                ticksOrQualityTicks = (int)(ticksOrQualityTicks / comp.overclockMultiplier);
            }

            tickLeft = def.isFactoryProcess ? (int)(GetFactoryAcceleration() * ticksOrQualityTicks) : ticksOrQualityTicks;

            progress = 0f;
            ruinedPercent = 0f;

            var map = parent.Map;
            id = $"Process_{parent.Map.uniqueID}_{def.defName}_{CachedAdvancedProcessorsManager.GetFor(map).ProcessIDsManager.GetNextProcessID(map)}";
            spawning = true;
            qualityToOutput = def.ticksQuality.NullOrEmpty() ? def.quality : QualityCategory.Normal;

        }


        /// <summary>
        /// Not implemented at the moment
        /// </summary>
        public float FactorIfAcceleratingProcess()
        {
            if (Def.isTemperatureAcceleratingProcess && advancedProcessor.parent.Map != null)
            {
                float currentTempInMap = advancedProcessor.parent.Position.GetTemperature(advancedProcessor.parent.Map);

                if ((currentTempInMap > Def.minAccelerationTemp) && (currentTempInMap < Def.maxAccelerationTemp))
                {
                    return Def.accelerationFactor;
                }
            }
            return 1f;
        }

        /// <summary>
        /// Accelerates or decelerates factory processes according to precepts
        /// </summary>
        public float GetFactoryAcceleration()
        {
            if (Current.Game.World.factionManager.OfPlayer.ideos.GetPrecept(PSDefOf.VME_AutomationEfficiency_Increased) != null)
            {
                return 0.75f;
            }
            if (Current.Game.World.factionManager.OfPlayer.ideos.GetPrecept(PSDefOf.VME_AutomationEfficiency_Decreased) != null)
            {
                return 1.5f;
            }
            return 1f;
        }

		/// <summary>
		/// Save things
		/// </summary>
		public void ExposeData()
		{
			Scribe_Defs.Look(ref def, "process");

			Scribe_Values.Look(ref id, "id");
			Scribe_Values.Look(ref tickLeft, "tickLeft");
			Scribe_Values.Look(ref currentResult, "currentResult");
			Scribe_Values.Look(ref unplacedResultCount, "unplacedResultCount");
			Scribe_Values.Look(ref progress, "progress");
			Scribe_Values.Look(ref spawning, "spawning");
			Scribe_Values.Look(ref suspended, "suspended");
			Scribe_Values.Look(ref targetCount, "targetCount");
			Scribe_Values.Look(ref pickUpReady, "pickUpReady");
			Scribe_Values.Look(ref processCount, "processCount");
			Scribe_Values.Look(ref ruinedPercent, "ruinedPercent", 0f);
			Scribe_Values.Look(ref ticksOrQualityTicks, "ticksOrQualityTicks");
			Scribe_Values.Look(ref cachedInitialTicks, "cachedInitialTicks");

			Scribe_Values.Look(ref qualityToOutput, "qualityToOutput");
			Scribe_Values.Look(ref forceQualityOut, "forceQualityOut");
			Scribe_Values.Look(ref qualityToForce, "qualityToForce");
			Scribe_Defs.Look(ref repeatMode, "repeatMode");
			Scribe_Values.Look(ref outputFactoryHopperIncorrect, "outputFactoryHopperIncorrect");
			Scribe_Values.Look(ref outputFactoryHopperTooFull, "outputFactoryHopperTooFull");
			Scribe_Values.Look(ref interruptedByGillRot, "interruptedByGillRot");

			Scribe_Collections.Look(ref ingredientsOwners, "thingOwnerList", LookMode.Deep);

		}

        public string GetUniqueLoadID() => id;

        public override string ToString() => GetUniqueLoadID();

        /// <summary>
        /// Not suspended, doing forever or didn't reached target count
        /// </summary>
        /// <returns>Should be done</returns>
        public bool ShouldDoNow()
        {
            if (suspended)
                return false;
            if (repeatMode == BillRepeatModeDefOf.Forever)
            {
                if (Def.onlyGrabAndOutputToFactoryHoppers && !Def.autoInputSlots.NullOrEmpty() && !Def.ingredients.NullOrEmpty())
                {
                    return AreIngredientsInInputHoppers();
                }
                return true;
            }
            if (repeatMode == BillRepeatModeDefOf.TargetCount)
            {
                return ProcessUtility.CountResults(this) < targetCount;
            }
            return processCount < targetCount;
        }

        /// <summary>
        /// Never started, nothing loaded and no pawn bringing anything: the stack can move to
        /// another bill without losing anything.
        /// </summary>
        public bool IsIdle
        {
            get
            {
                if (tickLeft != ticksOrQualityTicks || progress > 0f)
                    return false;
                for (int i = 0; i < ingredientsOwners.Count; i++)
                {
                    var owner = ingredientsOwners[i];
                    if (owner.Count > 0 || owner.BeingFilled)
                        return false;
                }
                return true;
            }
        }

        /// <summary>
        /// Every ingredient still needed has some unforbidden thing of its kind on the map.
        /// Pipe net ingredients are not judged here and count as available.
        /// </summary>
        public bool IngredientsOnMap(Map map)
        {
            for (int i = 0; i < ingredientsOwners.Count; i++)
            {
                var owner = ingredientsOwners[i];
                if (!owner.Require)
                    continue;
                if (owner.ThingDef != null)
                {
                    if (!AnyOnMap(owner.ThingDef, map))
                        return false;
                }
                else if (owner.ThingCategoryDef != null)
                {
                    if (!owner.ThingCategoryDef.DescendantThingDefs.Any(d => AnyOnMap(d, map)))
                        return false;
                }
            }
            return true;
        }

        private static bool AnyOnMap(ThingDef thingDef, Map map)
        {
            var things = map.listerThings.ThingsOfDef(thingDef);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].Spawned && !things[i].IsForbidden(Faction.OfPlayer))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Setup ingredientsOwners
        /// </summary>
        public void Setup()
        {
            ingredientsOwners = new List<ThingAndResourceOwner>();
            for (int i = 0; i < def.ingredients.Count; i++)
            {
                var requirement = def.ingredients[i];
                if (requirement.nutritionGetter)
                {
                    if (requirement.thing?.IsNutritionGivingIngestible == false)
                    {
                        ingredientsOwners.Add(new ThingAndResourceOwner(requirement.thing, requirement.pipeNet, 1, requirement.thingCategory));
                    }
                    else
                    {
                        ingredientsOwners.Add(new ThingAndResourceOwner(requirement.thing, requirement.pipeNet, (int)(requirement.countNeeded / requirement.thing.GetStatValueAbstract(StatDefOf.Nutrition)), requirement.thingCategory));
                    }
                }
                else
                {
                    ingredientsOwners.Add(new ThingAndResourceOwner(requirement.thing, requirement.pipeNet, (int)requirement.countNeeded, requirement.thingCategory));
                }
            }
            targetCount = 1;
        }

        /// <summary>
        /// Only used for the glower at the moment
        /// </summary>
        public void Notify_Started()
        {
            Notify_Glower();
        }

        /// <summary>
        /// Only used for the glower at the moment
        /// </summary>
        public void Notify_Ended()
        {
            Notify_Glower();
            if (def.sustainerWhenWorking && def.sustainerDef != null)
            {
                Notify_StopWorkingSound();
            }
            if (def.effecterWhenWorking && def.effecterDef != null)
            {
                Notify_StopEffecter();
            }
            if (def.historyEventWhenFinished != null)
            {
                Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def.historyEventWhenFinished));
            }
        }

        /// <summary>
        /// Toggle CompGlowerOnProcess on or off
        /// </summary>
        public void Notify_Glower()
        {
            CompGlowerOnProcess compGlower = advancedProcessor.parent.TryGetComp<CompGlowerOnProcess>();
            compGlower?.UpdateLit(advancedProcessor.parent.Map);
        }

        /// <summary>
        /// Toggle sustainer on
        /// </summary>
        public void Notify_StartWorkingSound()
        {
            if (workingSoundSustainer is null)
            {
                SoundInfo info = SoundInfo.InMap(advancedProcessor.parent, MaintenanceType.PerTickRare);
                workingSoundSustainer = def.sustainerDef.TrySpawnSustainer(info);
            }
        }
        /// <summary>
        /// Toggle sustainer off
        /// </summary>
        public void Notify_StopWorkingSound()
        {
            if (workingSoundSustainer != null)
            {
                workingSoundSustainer.End();
                workingSoundSustainer = null;
            }
        }

        /// <summary>
        /// Toggle effecter on
        /// </summary>
        public void Notify_StartEffecter()
        {
            if (effecter is null)
            {
                effecter = Def.effecterDef.SpawnAttached(this.parent, this.parent.Map);
            }
        }
        /// <summary>
        /// Toggle effecter off
        /// </summary>
        public void Notify_StopEffecter()
        {
            if (effecter != null)
            {
                effecter.ForceEnd();
                effecter.Cleanup();
            }
        }

        /// <summary>
        /// Manage the temperature ruining mechanic
        /// </summary>
        /// <param name="ticks">Number of ticks that passed</param>
        public void TryRuin(int ticks)
        {
            if (def.temperatureRuinable)
            {
                var ambient = parent.AmbientTemperature;
                if (ambient > def.maxSafeTemperature)
                {
                    ruinedPercent += (ambient - def.maxSafeTemperature) * def.progressPerDegreePerTick * ticks;
                }
                else if (ambient < def.minSafeTemperature)
                {
                    ruinedPercent -= (ambient - def.minSafeTemperature) * def.progressPerDegreePerTick * ticks;
                }

                if (ruinedPercent >= 1f)
                {
                    ruinedPercent = 1f;
                    Messages.Message(Def.noProperTempDestroyed.Translate(def.minSafeTemperature, def.maxSafeTemperature), parent, MessageTypeDefOf.NegativeEvent, true);
                    ResetProcess(false);
                }
                else if (ruinedPercent < 0f)
                {
                    ruinedPercent = 0f;
                }
            }
        }

        /// <summary>
        /// Manage ingredientsOwners, ticksLeft and process result
        /// </summary>
        /// <param name="ticks">ticks passed</param>
        public void Tick(int ticks)
        {
            

            if (suspended)
            {
                return;
            }

            if (def.stopProcessUnderGillRot && advancedProcessor.parent.Map?.gameConditionManager?.GetActiveCondition(GameConditionDefOf.GillRot) != null)
            {
                interruptedByGillRot = true;
                return;
            }
            interruptedByGillRot = false;

            if (!def.worksInSpace && ProcessUtility.InSpace(advancedProcessor))
            {
                return;
            }
           
            // Try filling owners from their comps
            for (int i = 0; i < ingredientsOwners.Count; i++)
            {
                var owner = ingredientsOwners[i];
                if (!owner.Require)
                    continue;
               
                var associatedComp = ingredientsCompResources[i];
                if (owner.PipeNetDef != null && associatedComp != null)
                {
                    owner.AddFromNet(associatedComp.PipeNet);
                }
               
                if (Def.considerBuildingCompResource)
                {
                    ThingDef resourceThingDef = BuildingCompResource?.PipeNet?.def?.linkToRefuelables?.FirstOrFallback()?.thing;
                    if (owner.ThingDef != null && resourceThingDef == owner.ThingDef)
                    {
                        owner.AddFromNetDirect(BuildingCompResource.PipeNet);
                    }
                }
               
                // Set awaiting
                if (!Def.autoGrabFromHoppers || Def.autoInputSlots.NullOrEmpty())
                {
                    advancedProcessorsManager.SetAwaitingIngredients(advancedProcessor);
                }
                else
                {
                    CheckInputSlots(ingredientsOwners[i]);
                }
            }
            // Continue only if we have all ingredients
            if (MissingIngredients)
                return;
            // We are active for ticks
            if (tickLeft > 0 && !RuinedByTemp)
            {

                TryRuin(ticks);
                tickLeft -= ticks;

                if (def.sustainerWhenWorking && def.sustainerDef != null)
                {
                    Notify_StartWorkingSound();
                }
                if (def.effecterWhenWorking && def.effecterDef != null)
                {
                    Notify_StartEffecter();
                }
                if (def.sustainerWhenWorking && workingSoundSustainer != null)
                {
                    if (!workingSoundSustainer.Ended)
                    {
                        workingSoundSustainer.Maintain();
                    }
                }
                if (effecter != null)
                {
                    effecter.EffectTick(this.parent, this.parent);
                }
            }
            // Set progress (for the bar)

            progress = Math.Min(1f - (tickLeft / (float)ticksOrQualityTicks), 1);

            // Set current quality

            if (!def.ticksQuality.NullOrEmpty() && !forceQualityOut)
            {
                int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                if (ticksDone > def.ticksQuality[(int)QualityCategory.Masterwork])
                {
                    currentQuality = QualityCategory.Masterwork;
                }
                else if (ticksDone > def.ticksQuality[(int)QualityCategory.Excellent])
                {
                    currentQuality = QualityCategory.Excellent;
                }
                else if (ticksDone > def.ticksQuality[(int)QualityCategory.Good])
                {
                    currentQuality = QualityCategory.Good;
                }
                else if (ticksDone > def.ticksQuality[(int)QualityCategory.Normal])
                {
                    currentQuality = QualityCategory.Normal;
                }
                else if (ticksDone > def.ticksQuality[(int)QualityCategory.Poor])
                {
                    currentQuality = QualityCategory.Poor;
                }
                else if (ticksDone > def.ticksQuality[(int)QualityCategory.Awful])
                {
                    currentQuality = QualityCategory.Awful;
                }

            }

            // Check if processor should produce this tick
            if (tickLeft <= 0)
            {
                if (def.results.NullOrEmpty())
                {
                    ResetProcess();
                    Notify_Ended();
                }
                else
                {
                    if (def.autoExtract)
                    {
                        if (def.onlyGrabAndOutputToFactoryHoppers)
                        {
                            if (FactoryHopperDetected())
                            {
                                outputFactoryHopperIncorrect = false;
                                SpawnOrPushToNet(this.parent.InteractionCell, out _);
                            }
                            else
                            {
                                outputFactoryHopperIncorrect = true;
                                tickLeft = 1;
                            }
                        }
                        else { SpawnOrPushToNet(IntVec3.Invalid, out _); }
                    }
                    else
                    {
                        pickUpReady = true;
                        advancedProcessorsManager.PickupReady(advancedProcessor);
                    }
                }

                
            }
        }

        /// <summary>
        /// Returns true if a factory hopper is detected on the interaction cell
        /// </summary>
        public bool FactoryHopperDetected()
        {
            List<Thing> hoppers = this.parent.InteractionCell.GetThingList(this.parent.Map);
            foreach (Thing hopper in hoppers)
            {
                FactoryHopperExtension extension = hopper.def.GetModExtension<FactoryHopperExtension>();
                if (extension != null && extension.isfactoryHopper)
                {
                    Building_Storage storage = hopper as Building_Storage;
                    if (storage?.GetStoreSettings().AllowedToAccept(def.results[0].thing) == true)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Returns true if a factory hoppers is detected on the input cell
        /// </summary>
        public bool InputFactoryHopperDetected(IntVec3 inputTile)
        {
            List<Thing> hoppers = inputTile.GetThingList(this.parent.Map);
            foreach (Thing hopper in hoppers)
            {
                FactoryHopperExtension extension = hopper.def.GetModExtension<FactoryHopperExtension>();
                if (extension != null && extension.isfactoryHopper)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks the defined input slots for ingredients to acquire
        /// </summary>
        /// <param name="ingredientsOwner">ingredientsOwner</param>
        public void CheckInputSlots(ThingAndResourceOwner ingredientsOwner)
        {
            if (parent.Map is null)
                return;

            if (Def.ingredients.NullOrEmpty())
            {
                Notify_Started();
                return;
            }

            foreach (IntVec3 slot in Def.autoInputSlots)
            {
                IntVec3 pos = parent.Position + slot.RotatedBy(parent.Rotation);

                if (!pos.InBounds(parent.Map))
                {
                    continue;
                }

                if (def.onlyGrabAndOutputToFactoryHoppers && !InputFactoryHopperDetected(pos))
                {
                    continue;
                }

                List<Thing> thingList = GetThingsAndContainedItems(pos, parent.Map);
                for (int j = 0; j < thingList.Count; j++)
                {
                    Thing thingToCheck = thingList[j];

                    foreach (ProcessDef.Ingredient ingredient in Def.ingredients)
                    {
                        if (ingredient.thingCategory != null)
                        {
                            if (thingToCheck.def.IsWithinCategory(ingredient.thingCategory) &&
                            !ingredient.disallowedThingDefs.Contains(thingToCheck.def) &&
                            (!ingredient.onlySmeltable || thingToCheck.Smeltable) &&
                            (!ingredient.onlyFreshCorpses || (thingToCheck.TryGetComp<CompRottable>()?.Stage == RotStage.Fresh)) &&
                            (!Def.disallowMixing || (GetLastStoredIngredient() is null || (GetLastStoredIngredient() is ThingDef stored && thingToCheck.def == stored)))
                            )
                            {
                                ingredientsOwner.BeingFilled = true;
                                advancedProcessorsManager.AddIngredient(advancedProcessor, thingToCheck);
                            }
                        }
                        else
                        {
                            if (thingToCheck.def == ingredient.thing &&
                              (!ingredient.onlySmeltable || thingToCheck.Smeltable) &&
                            (!ingredient.onlyFreshCorpses || (thingToCheck.TryGetComp<CompRottable>()?.Stage == RotStage.Fresh))

                            )
                            {
                                ingredientsOwner.BeingFilled = true;
                                advancedProcessorsManager.AddIngredient(advancedProcessor, thingToCheck);
                            }
                        }
                    }
                }
            }

            if (!ingredientsOwner.Require)
            {
                Notify_Started();
            }
        }


        /// <summary>
        /// Get comps and general setup that happen after each reload
        /// </summary>
        public void PostSpawnSetup()
        {
            // Get the result(s) resultsCompResources(s)
            var comps = parent.GetComps<CompResource>().ToList();
            resultsCompResources = new List<CompResource>();
            for (int i = 0; i < def.results.Count; i++)
            {
                var result = def.results[i];
                if (result.pipeNet != null)
                {
                    for (int j = 0; j < comps.Count; j++)
                    {
                        var comp = comps[j];
                        if (comp.Props.pipeNet == result.pipeNet)
                        {
                            resultsCompResources.Add(comp);
                            break;
                        }
                    }
                }
            }
            // Get map comp
            advancedProcessorsManager = CachedAdvancedProcessorsManager.GetFor(parent.Map);
            // Get processor comp
            advancedProcessor = CachedCompAdvancedProcessor.GetFor(parent);
            // Get others comps
            ingredientsCompResources = new List<CompResource>();
            for (int i = 0; i < def.ingredients.Count; i++)
            {
                var requirement = def.ingredients[i];
                if (requirement.pipeNet != null)
                {
                    for (int j = 0; j < comps.Count; j++)
                    {
                        var comp = comps[j];
                        if (comp.Props.pipeNet == requirement.pipeNet)
                        {
                            ingredientsCompResources.Add(comp);
                            break;
                        }
                    }
                }
                else
                {
                    ingredientsCompResources.Add(null);
                }
            }
            // Get adjacent cells for spawning
            adjCells = GenAdj.CellsAdjacent8Way(parent).ToList();
        }

		/// <summary>
		/// Create and spawn thing, or increase existing thing stacksize, or push to net
		/// </summary>
		/// <param name="spawnPos">Spawning position if needed</param>
		/// <param name="outThings">Empty if pushed to net</param>
		/// <param name="extractor">Pawn extracint result</param>
		public void SpawnOrPushToNet(IntVec3 spawnPos, out List<Thing> outThings, Pawn extractor = null)
		{
			// Thing created, in case it's not pushed to net
			outThings = new List<Thing>();
			for (; currentResult < def.results.Count; currentResult++)
			{
				var result = def.results[currentResult];
				var resComp = resultsCompResources.Find(c => c.Props.pipeNet == result.pipeNet);
				var success = false;
				// If it can directly go into the net
				if (result.pipeNet != null && resComp != null && resComp.PipeNet is PipeNet net && net.connectors.Count > 1)
				{
					var count = unplacedResultCount > 0 ? unplacedResultCount : result.GetCount(this);
					// Available storage, store it
					if (net.AvailableCapacity > count)
					{
						net.DistributeAmongStorage(count, out _);
						success = true;
					}
					// No storage but converters
					else if (net.ThingConvertersMaxOutput >= count)
					{
						net.DistributeAmongConverters(count, false);
						success = true;
					}
					// No storage/converter, try refuel connected things
					else if (net.RefillableAmount >= count)
					{
						net.DistributeAmongRefillables(count, false);
						success = true;
					}
					if (success)
					{
						unplacedResultCount = 0;
					}
				}

				// If can't go into net and should/can spawn
				// Bypass ground setting if thing can't be put in net
				if (!success && spawning && result.GetOutput(this) is ThingDef output && (extractor != null || advancedProcessor.outputOnGround || result.pipeNet == null))
				{
					var map = parent.Map;
					// If defined outputCellOffset
					if (result.outputCellOffset != IntVec3.Invalid && SpawnResultAt(result, parent.Position + (result.outputCellOffset.RotatedBy(parent.Rotation)), map, ref outThings)) { continue; }
					if (Def.spawnOnInteractionCell)
					{
						spawnPos = parent.InteractionCell;
					}

					// Try spawning at spawnPos
					if (spawnPos != IntVec3.Invalid && SpawnResultAt(result, spawnPos, map, ref outThings)) { continue; }

					// If invalid or couldn't, find an adj cell, but only if maxOutputCount is not defined
					if (def.maxOutputCount == 0)
					{
						for (int j = 0; j < adjCells.Count; j++)
						{
							if (SpawnResultAt(result, adjCells[j], map, ref outThings))
							{
								success = true;
								break;
							}
						}
					}
					else { return; }
				}

				// Nothing was spawned, try again later
				if (!success)
				{
					tickLeft = 1;
					return;
				}
			}

			this.parent.Map.resourceCounter.UpdateResourceCounts();
			ResetProcess();
			Notify_Ended();
		}

        /// <summary>
        /// Spawn result at cell
        /// </summary>
        /// <param name="result">Result to spawn</param>
        /// <param name="cell">Cell to spawn at</param>
        /// <param name="map">Map to spawn in</param>
        /// <param name="outThings">List of results things</param>
        /// <returns>True if spawned, false otherwise</returns>
        private bool SpawnResultAt(ProcessDef.Result result, IntVec3 cell, Map map, ref List<Thing> outThings)
        {
            if (TrySpawnAtCell(result, cell, map, out Thing outThing))
            {
                outThings.Add(outThing);
                return true;
            }
            return false;
        }

		/// <summary>
		/// Try spawn result as item on cell.
		/// </summary>
		/// <param name="result">ProcessDef result</param>
		/// <param name="cell">Spawn cell</param>
		/// <param name="map">Map</param>
		/// <param name="outThing">Thing spawned or null</param>
		/// <returns>True if spawned, false if not</returns>
		private bool TrySpawnAtCell(ProcessDef.Result result, IntVec3 cell, Map map, out Thing outThing)
		{
			outThing = null;

			if (!cell.Walkable(map))
			{
				return false;
			}

			var output = result.GetOutput(this);
			int count = unplacedResultCount > 0 ? unplacedResultCount : result.GetCount(this);

			// Build the finished output first so stacking checks see its real quality
			Thing newThing;
			if (Def.useFirstIngredientAsOutputStuff)
			{
				newThing = ThingMaker.MakeThing(output, advancedProcessor.cachedIngredients.FirstOrDefault(c => c.thingDef.stuffProps?.CanMake(output) is true)?.thingDef);
			}
			else { newThing = ThingMaker.MakeThing(output); }
			newThing.stackCount = count;
			ApplyIngredientsAndQuality(newThing);

			if (!Def.useFirstIngredientAsOutputStuff)
			{
				// Try find thing of the same def that the output can actually stack with
				Thing thing = null;
				List<Thing> thingList = cell.GetThingList(map);
				for (int i = 0; i < thingList.Count; i++)
				{
					if (thingList[i].def == output && thingList[i].CanStackWith(newThing))
					{
						thing = thingList[i];
						break;
					}
				}

				if (thing != null)
				{
					// If adding would go past stack limit
					if (!def.onlyGrabAndOutputToFactoryHoppers)
					{
						if ((thing.stackCount + count) > thing.def.stackLimit)
						{
							return false;
						}

					}
					else if (def.maxOutputCount > 0 && thing.stackCount > def.maxOutputCount)
					{
						outputFactoryHopperTooFull = true;
						tickLeft = 1;
						return false;
					}
					outputFactoryHopperTooFull = false;

					// We found some, merging with vanilla stacking
					thing.TryAbsorbStack(newThing, true);

					if (newThing.stackCount > 0)
					{
						unplacedResultCount = newThing.stackCount;
						return false;
					}

					outThing = thing;
					ClearIngredientsAndForcedQuality();
					unplacedResultCount = 0;
					return true;
				}
			}

			// We didn't find any we can stack with, placing the new thing
			Thing placedThing;
			if (Def.onlyGrabAndOutputToFactoryHoppers)
			{
				if (!GenPlace.TryPlaceThing(newThing, cell, map, ThingPlaceMode.Direct, out placedThing))
				{
					unplacedResultCount = newThing.stackCount;
					return false;
				}
			}
			else
            {
                if (!GenPlace.TryPlaceThing(newThing, cell, map, ThingPlaceMode.Near, out placedThing))
                {
                    unplacedResultCount = newThing.stackCount;
                    return false;
                }
            }

			// Near may have merged it into a nearby stack
			outThing = placedThing ?? newThing;
			ClearIngredientsAndForcedQuality();
			unplacedResultCount = 0;
			return true;
		}

        /// <summary>
        /// Handle ingredients lists and quality
        /// </summary>
        /// <param name="outThing">process output item</param>
        public void HandleIngredientsAndQuality(Thing outThing)
        {
            ApplyIngredientsAndQuality(outThing);
            ClearIngredientsAndForcedQuality();
        }

        /// <summary>
        /// Set ingredients and quality on an output without clearing process state
        /// </summary>
        /// <param name="outThing">process output item</param>
        private void ApplyIngredientsAndQuality(Thing outThing)
        {
            if (Def.useIngredients)
            {
                if (outThing.TryGetComp<CompIngredients>() != null)
                {
                    CompIngredients compingredients = outThing.TryGetComp<CompIngredients>();

                    foreach (CachedIngredient ingredientInput in advancedProcessor.cachedIngredients)
                    {
                        if (!compingredients.ingredients.Contains(ingredientInput.thingDef))
                        {
                            compingredients.ingredients.Add(ingredientInput.thingDef);
                        }
                    }
                }
            }
            if (Def.stopAtQuality)
            {
                CompQuality compQuality = (outThing as ThingWithComps)?.compQuality;
                if (compQuality != null)
                {
                    if (forceQualityOut)
                    {

                        compQuality.SetQuality(qualityToForce, null);
                    }
                    else
                    {

                        compQuality.SetQuality(qualityToOutput, null);
                    }
                }
            }
        }

        /// <summary>
        /// Clear forced quality and cached ingredients after an output is placed
        /// </summary>
        private void ClearIngredientsAndForcedQuality()
        {
            if (Def.stopAtQuality)
            {
                forceQualityOut = false;
            }
            advancedProcessor.cachedIngredients.Clear();
        }

        /// <summary>
        /// Reset ingredients owners
        /// </summary>
        /// <param name="finished">Process finished normaly?</param>
        public void ResetOwners(bool finished)
        {
            ResetOwnersOn(finished, parent.Map);
        }

        /// <summary>
        /// Reset ingredients owners, refunding items on the given map
        /// </summary>
        /// <param name="finished">Process finished normaly?</param>
        /// <param name="map">Map to refund items on. Can't be parent.Map while the parent is despawning, as it's already null</param>
        private void ResetOwnersOn(bool finished, Map map)
        {
            if (!finished && !def.destroyIngredientsDirectly && !(def.destroyIngredientsOnStart && tickLeft < ticksOrQualityTicks))
            {
                // Refund ingredients
                for (int i = 0; i < ingredientsOwners.Count; i++)
                {
                    var owner = ingredientsOwners[i];
                    var linkedComp = ingredientsCompResources[i];
                    var toRefund = owner.Count;
                    // Refund in net if possible
                    if (linkedComp != null)
                    {
                        if (!parent.Spawned)
                        {
                            toRefund = RefundToAdjacentNets(linkedComp, toRefund);
                        }
                        else if (linkedComp.PipeNet is PipeNet net && net.AvailableCapacity >= toRefund)
                        {
                            net.DistributeAmongStorage(toRefund, out _);
                            toRefund = 0;
                        }
                    }
                    // Refund as item
                    if (toRefund > 0 && owner.ThingDef is ThingDef def)
                    {
                        var thing = ThingMaker.MakeThing(def);
                        thing.stackCount = toRefund;
                        GenPlace.TryPlaceThing(thing, adjCells.RandomElement(), map, ThingPlaceMode.Near);
                    }
                    // Reset owner
                    owner.Reset();
                }
            }
            else
            {
                // No refund
                for (int i = 0; i < ingredientsOwners.Count; i++)
                    ingredientsOwners[i].Reset();
            }
        }

        /// <summary>
        /// Refund resource to the nets next to the despawned parent. The parent's own comp can't be used for it: depending on
        /// the order of comps, its net may have already been destroyed and rebuilt (possibly as several nets) without the parent.
        /// </summary>
        /// <param name="linkedComp">Parent's comp for the resource to refund</param>
        /// <param name="amount">Amount to refund</param>
        /// <returns>Amount that didn't fit in any net</returns>
        private int RefundToAdjacentNets(CompResource linkedComp, int amount)
        {
            if (amount <= 0)
                return 0;

            var nets = linkedComp.PipeNetManager.GetAdjacentNets(parent, linkedComp.Props.pipeNet);
            for (var i = 0; i < nets.Count && amount > 0; i++)
            {
                // If the net wasn't rebuilt yet it still has the parent's own storages, anything put there would be lost
                var storages = new List<CompResourceStorage>();
                var capacity = 0f;
                foreach (var storage in nets[i].storages)
                {
                    if (storage.parent != parent)
                    {
                        storages.Add(storage);
                        capacity += storage.AmountCanAccept;
                    }
                }

                var toStore = Mathf.Min(amount, Mathf.FloorToInt(capacity));
                if (toStore > 0)
                {
                    nets[i].DistributeAmongStorage(toStore, out _, storages, false);
                    amount -= toStore;
                }
            }
            return amount;
        }

		/// <summary>
		/// Refund ingredients and reset the process when the parent was despawned
		/// </summary>
		/// <param name="map">Map the parent was despawned from</param>
		public void Notify_ParentDeSpawned(Map map)
		{
			ResetOwnersOn(false, map);  // Refund first, ResetProcess would use the parent's map, which is null now
			ResetProcess(false);
		}

		/// <summary>
		/// Reset all thingAndResourceOwner
		/// </summary>
		/// <param name="finished">Process finished normaly?</param>
		public void ResetProcess(bool finished = true)
		{
			ResetOwners(finished);  // Reset ingredients owners
			if (finished)
			{
				tickLeft = ticksOrQualityTicks;
			}
			else
			{
				tickLeft = cachedInitialTicks;   // Reset ticks
			}

			pickUpReady = false;    // Reset pickup status
			ruinedPercent = 0;      // Reset ruining status
			progress = 0;           // Reset progress
			currentResult = 0;      // Reset currently processed result
			unplacedResultCount = 0;


			// If finished normaly, increment process count, produce wastepack
			if (finished)
			{
				if (repeatMode != BillRepeatModeDefOf.TargetCount) {
					if (targetCount - processCount == 0) targetCount++;
				}
				// Prevent going into negative
				advancedProcessor.ProduceWastepack(Def.wastePackToProduce); // Create wastepack
				processCount++;                                             // Increment process count
			}
			// Notify process ended to the stack
			advancedProcessor.ProcessStack.Notify_ProcessEnded();
		}

        /// <summary>
        /// Get ThingAndResourceOwner matching thingDef
        /// </summary>
        /// <param name="thingDef"></param>
        /// <returns></returns>
        public ThingAndResourceOwner GetOwnerFor(ThingDef thingDef)
        {
            for (int i = 0; i < ingredientsOwners.Count; i++)
            {
                var owner = ingredientsOwners[i];
                if (owner.ThingDef == thingDef)
                    return owner;
            }

            return null;
        }

        /// <summary>
        /// Get ThingAndResourceOwner matching ThingCategoryDef
        /// </summary>
        /// <param name="thingcategoryDef"></param>
        /// <returns></returns>
        public ThingAndResourceOwner GetOwnerForCategory(List<ThingCategoryDef> thingcategoryDefs)
        {
            for (int i = 0; i < ingredientsOwners.Count; i++)
            {
                var owner = ingredientsOwners[i];
                List<ThingCategoryDef> allRootAndChildCategories = ProcessUtility.AllChildrenCategories(owner.ThingCategoryDef);
                if (thingcategoryDefs.Intersect(allRootAndChildCategories).Any())
                    return owner;
            }

            return null;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="width"></param>
        /// <param name="index"></param>
        /// <returns></returns>
        public Rect DoInterface(float x, float y, float width, int index)
        {
            var rect = new Rect(x, y, width, 53f);
            var color = (GUI.color = BaseColor);
            Text.Font = GameFont.Small;
            // Draw background
            if (index % 2 == 0) Widgets.DrawAltRect(rect);
            Widgets.BeginGroup(rect);
            var stack = advancedProcessor.ProcessStack;
            // Process isn't the first, we can move it up
            var processIndex = stack.IndexOf(this);
            if (processIndex > 0)
            {
                var upRect = new Rect(0f, 0f, 24f, 24f);
                if (Widgets.ButtonImage(upRect, TexButton.ReorderUp, color))
                {
                    stack.Reorder(this, -1);
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                }
                TooltipHandler.TipRegionByKey(upRect, "ReorderBillUpTip");
            }
            // Process isn't the last, we can move it down
            if (processIndex < stack.Processes.Count - 1)
            {
                var downRect = new Rect(0f, 24f, 24f, 24f);
                if (Widgets.ButtonImage(downRect, TexButton.ReorderDown, color))
                {
                    stack.Reorder(this, 1);
                    SoundDefOf.Tick_Low.PlayOneShotOnCamera();
                }
                TooltipHandler.TipRegionByKey(downRect, "ReorderBillDownTip");
            }
            GUI.color = color;
            // Process label

            string qualityString = def.ticksQuality.NullOrEmpty() ? " " : " (" + qualityToOutput.GetLabel().CapitalizeFirst() + ") ";
            Widgets.Label(new Rect(28f, 0f, rect.width - 48f - 40f, rect.height + 5f), def.LabelCap + qualityString + "(" + ((int)((cachedInitialTicks / advancedProcessor.overclockMultiplier) / advancedProcessor.GetNotInRoomRoleFactor(parent))).ToStringTicksToPeriod() + ")");
            // Config
            var baseRect = rect.AtZero();
            GUI.color = new Color(1f, 1f, 1f, 0.65f);
            Widgets.Label(new Rect(28f, 32f, 100f, 30f), RepeatInfoText);
            GUI.color = color;

            var widgetRow = new WidgetRow(baseRect.xMax, baseRect.y + 29f, UIDirection.LeftThenUp);
            /*if (widgetRow.ButtonText("Details".Translate() + "..."))
            {
                // Find.WindowStack.Add(GetBillDialog());
            }*/
            if (widgetRow.ButtonText(RepeatLabel.PadRight(20)))
            {
                Find.WindowStack.Add(new FloatMenu(Options));
            }
            if (widgetRow.ButtonIcon(TexButton.Plus))
            {
                // Forever, click plus put it in count
                if (targetCount == -1)
                {
                    repeatMode = BillRepeatModeDefOf.RepeatCount;
                    processCount = 0;
                    targetCount = 1;
                }
                else if (targetCount > -1)
                {
                    targetCount += GenUI.CurrentAdjustmentMultiplier();
                }
                SoundDefOf.DragSlider.PlayOneShotOnCamera();
                advancedProcessor.ProcessStack.Notify_ProcessChange();
            }
            if (widgetRow.ButtonIcon(TexButton.Minus))
            {
                // Forever, click minus put it in count
                if (targetCount == -1)
                {
                    repeatMode = BillRepeatModeDefOf.RepeatCount;
                    processCount = 0;
                    targetCount = 1;
                }
                else if (targetCount > -1)
                {
                    targetCount = Mathf.Max(0, targetCount - GenUI.CurrentAdjustmentMultiplier());
                }
                SoundDefOf.DragSlider.PlayOneShotOnCamera();
                advancedProcessor.ProcessStack.Notify_ProcessChange();
            }
            // Delete process
            var deleteRect = new Rect(rect.width - 24f, 0f, 24f, 24f);
            if (Widgets.ButtonImage(deleteRect, TexButton.Delete, color, color * GenUI.SubtleMouseoverColor))
            {
                ResetProcess(false);
                stack.Delete(this);
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            TooltipHandler.TipRegionByKey(deleteRect, "DeleteBillTip");
            // Suspend
            var suspendRect = new Rect(rect.width - 24f - 24f, 0f, 24f, 24f);
            if (Widgets.ButtonImage(suspendRect, TexButton.Suspend, color))
            {
                suspended = !suspended;
                if (suspended)
                {
                    Notify_StopWorkingSound();
                }
                if (!suspended && def.sustainerWhenWorking && def.sustainerDef != null)
                {
                    Notify_StartWorkingSound();
                }
                SoundDefOf.Click.PlayOneShotOnCamera();
                advancedProcessor.ProcessStack.Notify_ProcessChange();
            }
            TooltipHandler.TipRegionByKey(suspendRect, "SuspendBillTip");
            // QualitySelector
            if (!def.ticksQuality.NullOrEmpty())
            {
                var qualitySelectorRect = new Rect(rect.width - 24f - 24f - 24f, 0f, 24f, 24f);
                if (Widgets.ButtonImage(qualitySelectorRect, MaterialCreator.QualitySelect, color))
                {
                    Find.WindowStack.Add(new FloatMenu(QualitySelections));
                }
                TooltipHandler.TipRegionByKey(qualitySelectorRect, "PipeSystem_QualitySelector");
            }

            Widgets.EndGroup();
            // Draw suspended
            if (suspended)
            {
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleCenter;
                var suspendedRect = new Rect(rect.x + rect.width / 2f - 70f, rect.y + rect.height / 2f - 20f, 140f, 40f);
                GUI.DrawTexture(suspendedRect, TexUI.GrayTextBG);
                Widgets.Label(suspendedRect, "SuspendedCaps".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            return rect;
        }

        /// <summary>
        /// QualitySelections
        /// </summary>
        public List<FloatMenuOption> QualitySelections
        {
            get
            {
                if (qualitySelections == null)
                {
                    qualitySelections = new List<FloatMenuOption>
                    {
                        new FloatMenuOption(QualityCategory.Awful.GetLabel().CapitalizeFirst(), () => {
                            int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Awful]-ticksDone;
                            qualityToOutput =QualityCategory.Awful;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Awful];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f),
                        new FloatMenuOption(QualityCategory.Poor.GetLabel().CapitalizeFirst(), () => {
                            int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Poor]-ticksDone;
                            qualityToOutput =QualityCategory.Poor;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Poor];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f),
                        new FloatMenuOption(QualityCategory.Normal.GetLabel().CapitalizeFirst(), () => {
                           int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Normal]-ticksDone;
                            qualityToOutput =QualityCategory.Normal;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Normal];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f),
                        new FloatMenuOption(QualityCategory.Good.GetLabel().CapitalizeFirst(), () => {
                            int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Good]-ticksDone;
                            qualityToOutput =QualityCategory.Good;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Good];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f),
                        new FloatMenuOption(QualityCategory.Excellent.GetLabel().CapitalizeFirst(), () => {
                            int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Excellent]-ticksDone;
                            qualityToOutput =QualityCategory.Excellent;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Excellent];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f),
                        new FloatMenuOption(QualityCategory.Masterwork.GetLabel().CapitalizeFirst(), () => {
                            int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Masterwork]-ticksDone;
                            qualityToOutput =QualityCategory.Masterwork;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Masterwork];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f),
                        new FloatMenuOption(QualityCategory.Legendary.GetLabel().CapitalizeFirst(), () => {
                            int ticksDone = def.ticksQuality[(int)qualityToOutput] - tickLeft;
                            tickLeft = def.ticksQuality[(int)QualityCategory.Legendary]-ticksDone;
                            qualityToOutput =QualityCategory.Legendary;
                            ticksOrQualityTicks=def.ticksQuality[(int)QualityCategory.Legendary];
                            cachedInitialTicks = ticksOrQualityTicks;
                        }, extraPartWidth: 24f)
                    };
                }
                return qualitySelections;
            }
        }


        /// <summary>
        /// Do simple process progress interface in rect
        /// </summary>
        /// <param name="rect"></param>
        public void DoSimpleProgressInterface(Rect rect)
        {
            Widgets.DrawHighlight(rect);

            Text.Anchor = TextAnchor.MiddleCenter;
            var labelRect = new Rect(rect.x + 6f, rect.y, rect.width - 30f, 24f);
            Widgets.Label(labelRect, $"{def.LabelCap} ({Progress.ToStringPercent()})");
            Text.Anchor = TextAnchor.UpperLeft;
            var deleteRect = new Rect(rect.x + rect.width - 24f, rect.y, 24f, 24f);
            if (Widgets.ButtonImage(deleteRect, TexButton.Delete, Color.white, Color.white * GenUI.SubtleMouseoverColor))
            {
                ResetProcess(false);
                advancedProcessor.ProcessStack.Delete(this);

                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            TooltipHandler.TipRegionByKey(deleteRect, "PipeSystem_CancelCurrentProcess");
        }

        public ThingDef GetLastStoredIngredient()
        {
            var ingredientsOwners = IngredientsOwners;
            if (ingredientsOwners != null)
            {
                for (int i = 0; i < ingredientsOwners.Count; i++)
                {
                    var owner = ingredientsOwners[i];
                    if (owner.lastThingStored != null && owner.Count > 0)
                    {
                        return owner.lastThingStored;
                    }
                }
            }
            return null;
        }

        public ThingDef GetStuffOfLastStoredIngredient()
        {
            var ingredientsOwners = IngredientsOwners;
            if (ingredientsOwners != null)
            {
                for (int i = 0; i < ingredientsOwners.Count; i++)
                {
                    var owner = ingredientsOwners[i];
                    if (owner.stuffOfLastThingStored != null && owner.Count > 0)
                    {
                        return owner.stuffOfLastThingStored;
                    }
                }
            }
            return null;
        }

        public void Notify_OverclockChange(float originalOverclockValue)
        {
            tickLeft = (int)(tickLeft * originalOverclockValue / advancedProcessor.overclockMultiplier);
            ticksOrQualityTicks = (int)(ticksOrQualityTicks * originalOverclockValue / advancedProcessor.overclockMultiplier);

        }

        public bool AreIngredientsInInputHoppers()
        {
            if (parent.Map is null)
                return false;

            foreach (ProcessDef.Ingredient ingredient in Def.ingredients)
            {
                bool foundThisIngredient = false;
                for (int i = 0; i < ingredientsOwners.Count; i++)
                {
                    var associatedComp = ingredientsCompResources[i];
                    if (ingredientsOwners[i].PipeNetDef != null && associatedComp != null)
                    {
                        foundThisIngredient = true;
                        break;
                    }

                    if (Def.considerBuildingCompResource)
                    {
                        ThingDef resourceThingDef = BuildingCompResource?.PipeNet?.def?.linkToRefuelables?.FirstOrFallback()?.thing;
                        if (ingredientsOwners[i].ThingDef != null && resourceThingDef == ingredientsOwners[i].ThingDef)
                        {
                            foundThisIngredient = true;
                            break;
                        }
                    }
                }
                   
                foreach (IntVec3 slot in Def.autoInputSlots)
                {
                    IntVec3 pos = parent.Position + slot.RotatedBy(parent.Rotation);

                    if (!pos.InBounds(parent.Map))
                        continue;

                    if (!InputFactoryHopperDetected(pos))
                        continue;

                    List<Thing> thingList = GetThingsAndContainedItems(pos, parent.Map);

                    for (int j = 0; j < thingList.Count; j++)
                    {
                        Thing thingToCheck = thingList[j];

                        bool matches;

                        if (ingredient.thingCategory != null)
                        {
                            matches =
                                thingToCheck.def.IsWithinCategory(ingredient.thingCategory) &&
                                !ingredient.disallowedThingDefs.Contains(thingToCheck.def) &&
                                (!ingredient.onlySmeltable || thingToCheck.Smeltable) &&
                                (!ingredient.onlyFreshCorpses || thingToCheck.TryGetComp<CompRottable>()?.Stage == RotStage.Fresh) &&
                                (!Def.disallowMixing || GetLastStoredIngredient() is null ||
                                 (GetLastStoredIngredient() is ThingDef stored && thingToCheck.def == stored));
                        }
                        else
                        {
                            matches =
                                thingToCheck.def == ingredient.thing &&
                                (!ingredient.onlySmeltable || thingToCheck.Smeltable) &&
                                (!ingredient.onlyFreshCorpses || thingToCheck.TryGetComp<CompRottable>()?.Stage == RotStage.Fresh);
                        }

                        if (matches)
                        {
                            foundThisIngredient = true;
                            break;
                        }
                    }

                    if (foundThisIngredient)
                        break;
                }

                // If we finished searching all hoppers and didn't find this ingredient
                if (!foundThisIngredient)
                    return false;
            }

            // All ingredients were found
            return true;
        }

    }
}
