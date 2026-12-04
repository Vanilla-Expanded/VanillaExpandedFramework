
using RimWorld;
using Verse;

namespace VEF.AnimalBehaviours
{
    class CompDraftable : ThingComp
    {
        public CompProperties_Draftable Props
        {
            get
            {
                return (CompProperties_Draftable)this.props;
            }
        }

        public override void CompTickInterval(int delta)
        {
            if (parent.IsHashIntervalTick(Props.checkingInterval, delta))
            {
                Pawn pawn = this.parent as Pawn;
                if (Props.conditionalOnTrainability && (!ModsConfig.OdysseyActive || pawn.training?.HasLearned(InternalDefOf.VEF_Beastmastery) != true))
                {
                    StaticCollectionsClass.RemoveDraftableAnimalFromList(pawn);
                    if (Props.makeNonFleeingToo)
                    {
                        StaticCollectionsClass.RemoveNotFleeingAnimalFromList(pawn);
                    }
                    if (Props.canHandleWeapons)
                    {
                        StaticCollectionsClass.RemoveCanEquipWeaponsAnimalFromList(pawn);
                    }
                }
                else
                {
                   
                    if (pawn.drafter == null) { pawn.drafter = new Pawn_DraftController(pawn); }
                    if (pawn.equipment == null) { pawn.equipment = new Pawn_EquipmentTracker(pawn); }
                    if (pawn.workSettings == null) { pawn.workSettings = new Pawn_WorkSettings(pawn); pawn.workSettings.EnableAndInitialize(); }
                    StaticCollectionsClass.AddDraftableAnimalToList(pawn);
                    if (Props.makeNonFleeingToo)
                    {
                        StaticCollectionsClass.AddNotFleeingAnimalToList(pawn);
                    }
                    if (Props.canHandleWeapons)
                    {
                        StaticCollectionsClass.AddCanEquipWeaponsAnimalToList(pawn);
                    }
                }
            }
        }

       

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            Pawn pawn = this.parent as Pawn;
            if(!Props.conditionalOnTrainability || (ModsConfig.OdysseyActive && pawn.training?.HasLearned(InternalDefOf.VEF_Beastmastery) == true))
            {
                StaticCollectionsClass.AddDraftableAnimalToList(pawn);
                if (Props.makeNonFleeingToo)
                {
                    StaticCollectionsClass.AddNotFleeingAnimalToList(pawn);
                }
                if (Props.canHandleWeapons)
                {
                    StaticCollectionsClass.AddCanEquipWeaponsAnimalToList(pawn);
                }
            }
            

        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            Pawn pawn = this.parent as Pawn;
            StaticCollectionsClass.RemoveDraftableAnimalFromList(pawn);
            if (Props.makeNonFleeingToo)
            {
                StaticCollectionsClass.RemoveNotFleeingAnimalFromList(pawn);
            }
            if (Props.canHandleWeapons)
            {
                StaticCollectionsClass.RemoveCanEquipWeaponsAnimalFromList(pawn);
            }
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            Pawn pawn = this.parent as Pawn;
            StaticCollectionsClass.RemoveDraftableAnimalFromList(pawn);
            if (Props.makeNonFleeingToo)
            {
                StaticCollectionsClass.RemoveNotFleeingAnimalFromList(pawn);
            }
            if (Props.canHandleWeapons)
            {
                StaticCollectionsClass.RemoveCanEquipWeaponsAnimalFromList(pawn);
            }
        }

       
    }
}
