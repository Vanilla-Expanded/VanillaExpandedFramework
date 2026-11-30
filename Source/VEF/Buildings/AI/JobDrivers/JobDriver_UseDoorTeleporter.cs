using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;

namespace VEF.Buildings
{
    public class JobDriver_UseDoorTeleporter : JobDriver
    {
		public IntVec3 targetCell = IntVec3.Invalid;
        public DoorTeleporter Origin => this.job.targetA.Thing as DoorTeleporter;
        public DoorTeleporter Dest => this.job.globalTarget.Thing as DoorTeleporter;
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        public override string GetReport() =>
            JobUtility.GetResolvedJobReportRaw(this.job.def.reportString, this.Origin.Name, this.Origin, this.Dest.Name, this.Dest, null, null);

		protected override IEnumerable<Toil> MakeNewToils()
		{
			this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
			this.AddEndCondition(() => this.Dest is null || !this.Dest.Spawned || this.Dest.Destroyed ? JobCondition.Incompletable : JobCondition.Ongoing);
			yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
			Toil wait = Toils_General.Wait(16, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A).WithEffect(EffecterDefOf.Skip_Entry, TargetIndex.A);
			wait.AddPreTickAction(() =>
			{
				Origin.DoTeleportEffects(this.pawn, this.ticksLeftThisToil, this.job.globalTarget.Map, ref targetCell, Dest);
			});
			yield return wait;
			yield return Toils_General.DoAtomic(() =>
			{
				var map = job.globalTarget.Map;
				if (targetCell == default || targetCell.IsValid is false || !targetCell.InBounds(map) || !targetCell.Standable(map))
				{
					CellFinder.TryFindRandomSpawnCellForPawnNear(Dest.Position, map, out targetCell, 3);
				}
				Origin.Teleport(pawn, map, targetCell);
			});
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref targetCell, nameof(targetCell), IntVec3.Invalid);
		}
    }
}
