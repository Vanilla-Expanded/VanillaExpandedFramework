using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace VEF.Monsters
{
    public class JobGiver_DoMonsterWork : JobGiver_Work
    {
        public override float GetPriority(Pawn pawn)
        {
            return 9f;
        }

        private bool PawnCanUseWorkGiverOverride(Pawn pawn, WorkGiver giver)
        {

            if (giver.ShouldSkip(pawn))
            {
                return false;
            }

            if (giver.MissingRequiredCapacity(pawn) != null)
            {
                return false;
            }

            return true;
        }

        public override ThinkResult TryIssueJobPackage(Pawn pawn, JobIssueParams jobParams)
        {
            CompMonsterWithAttributes comp = pawn.MonsterAttributes;
            if (comp == null || comp.cachedUnlockedWorkGivers.Count == 0)
            {
                return ThinkResult.NoJob;
            }

            if (pawn.workSettings == null)
            {
                pawn.workSettings = new Pawn_WorkSettings(pawn);
                pawn.workSettings.EnableAndInitialize();
            }

            List<WorkGiver> list = comp.cachedUnlockedWorkGivers;

            int num = -999;
            TargetInfo bestTargetOfLastPriority = TargetInfo.Invalid;
            WorkGiver_Scanner scannerWhoProvidedTarget = null;
            for (int j = 0; j < list.Count; j++)
            {
                WorkGiver workGiver = list[j];
                if (workGiver.def.priorityInType != num && bestTargetOfLastPriority.IsValid)
                {
                    break;
                }
                if (!PawnCanUseWorkGiverOverride(pawn, workGiver))
                {
                    continue;
                }
                try
                {

                    Job job2 = workGiver.NonScanJob(pawn);
                    if (job2 != null)
                    {
                        if (pawn.jobs.debugLog)
                        {
                            pawn.jobs.DebugLogEvent($"JobGiver_Work produced non-scan Job {job2.ToStringSafe()} from {workGiver}");
                        }
                        return new ThinkResult(job2, this, list[j].def.tagToGive);
                    }
                    WorkGiver_Scanner scanner;
                    IntVec3 pawnPosition;
                    float closestDistSquared;
                    float bestPriority;
                    bool prioritized;
                    bool allowUnreachable;
                    Danger maxPathDanger;
                    if ((scanner = workGiver as WorkGiver_Scanner) != null)
                    {
                        if (scanner.def.scanThings)
                        {

                            IEnumerable<Thing> enumerable = scanner.PotentialWorkThingsGlobal(pawn);

                            bool flag = pawn.carryTracker?.CarriedThing != null && scanner.PotentialWorkThingRequest.Accepts(pawn.carryTracker.CarriedThing) && Validator(pawn.carryTracker.CarriedThing);
                            Thing thing;
                            if (scanner.Prioritized)
                            {
                                IEnumerable<Thing> searchSet = enumerable ?? pawn.Map.listerThings.ThingsMatching(scanner.PotentialWorkThingRequest);
                                thing = ((!scanner.AllowUnreachable) ? GenClosest.ClosestThing_Global_Reachable(pawn.Position, pawn.Map, searchSet, scanner.PathEndMode, TraverseParms.For(pawn, scanner.MaxPathDanger(pawn)), 9999f, Validator, (Thing x) => scanner.GetPriority(pawn, x)) : GenClosest.ClosestThing_Global(pawn.Position, searchSet, 99999f, Validator, (Thing x) => scanner.GetPriority(pawn, x)));
                                if (flag)
                                {
                                    if (thing != null)
                                    {
                                        float num2 = scanner.GetPriority(pawn, pawn.carryTracker.CarriedThing);
                                        float num3 = scanner.GetPriority(pawn, thing);
                                        if (num2 >= num3)
                                        {
                                            thing = pawn.carryTracker.CarriedThing;
                                        }
                                    }
                                    else
                                    {
                                        thing = pawn.carryTracker.CarriedThing;
                                    }
                                }
                            }
                            else if (flag)
                            {
                                thing = pawn.carryTracker.CarriedThing;
                            }
                            else if (scanner.AllowUnreachable)
                            {
                                IEnumerable<Thing> searchSet2 = enumerable ?? pawn.Map.listerThings.ThingsMatching(scanner.PotentialWorkThingRequest);
                                thing = GenClosest.ClosestThing_Global(pawn.Position, searchSet2, 99999f, Validator);
                            }
                            else
                            {


                                thing = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, scanner.PotentialWorkThingRequest, scanner.PathEndMode, TraverseParms.For(pawn, scanner.MaxPathDanger(pawn)),
                                    9999f, Validator, enumerable, 0, scanner.MaxRegionsToScanBeforeGlobalSearch, enumerable != null);

                            }
                            if (thing != null)
                            {
                                bestTargetOfLastPriority = thing;
                                scannerWhoProvidedTarget = scanner;
                            }

                        }
                        if (scanner.def.scanCells)
                        {

                            pawnPosition = pawn.Position;
                            closestDistSquared = 99999f;
                            bestPriority = float.MinValue;
                            prioritized = scanner.Prioritized;
                            allowUnreachable = scanner.AllowUnreachable;
                            maxPathDanger = scanner.MaxPathDanger(pawn);
                            IEnumerable<IntVec3> enumerable2 = scanner.PotentialWorkCellsGlobal(pawn);
                            if (enumerable2 is IList<IntVec3> list2)
                            {
                                for (int k = 0; k < list2.Count; k++)
                                {
                                    ProcessCell(list2[k]);
                                }
                            }
                            else
                            {
                                foreach (IntVec3 item in enumerable2)
                                {
                                    ProcessCell(item);
                                }
                            }
                        }
                    }
                    void ProcessCell(IntVec3 c)
                    {

                        bool flag2 = false;
                        float num4 = (c - pawnPosition).LengthHorizontalSquared;
                        float num5 = 0f;
                        if (prioritized)
                        {
                            if (!c.IsForbidden(pawn) && scanner.HasJobOnCell(pawn, c))
                            {
                                if (!allowUnreachable && !pawn.CanReach(c, scanner.PathEndMode, maxPathDanger))
                                {
                                    return;
                                }
                                num5 = scanner.GetPriority(pawn, c);
                                if (num5 > bestPriority || (num5 == bestPriority && num4 < closestDistSquared))
                                {
                                    flag2 = true;
                                }
                            }
                        }
                        else if (num4 < closestDistSquared && !c.IsForbidden(pawn) && scanner.HasJobOnCell(pawn, c))
                        {
                            if (!allowUnreachable && !pawn.CanReach(c, scanner.PathEndMode, maxPathDanger))
                            {
                                return;
                            }
                            flag2 = true;
                        }
                        if (flag2)
                        {
                            bestTargetOfLastPriority = new TargetInfo(c, pawn.Map);
                            scannerWhoProvidedTarget = scanner;
                            closestDistSquared = num4;
                            bestPriority = num5;
                        }
                    }
                    bool Validator(Thing t)
                    {
                        return t.Spawned && t.Map == pawn.Map && !t.IsForbidden(pawn) && scanner.HasJobOnThing(pawn, t);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(string.Concat(pawn, " threw exception in WorkGiver ", workGiver.def.defName, ": ", ex.ToString()));
                }
                finally
                {
                }

                if (bestTargetOfLastPriority.IsValid)
                {
                    Job job3 = ((!bestTargetOfLastPriority.HasThing) ? scannerWhoProvidedTarget.JobOnCell(pawn, bestTargetOfLastPriority.Cell) : scannerWhoProvidedTarget.JobOnThing(pawn, bestTargetOfLastPriority.Thing));

                    if (job3 != null)
                    {
                        if (bestTargetOfLastPriority.HasThing && (!bestTargetOfLastPriority.Thing.Spawned || bestTargetOfLastPriority.Thing.Map != pawn.Map))
                        {
                            continue;
                        }

                        job3.workGiverDef = scannerWhoProvidedTarget.def;
                        return new ThinkResult(job3, this, list[j].def.tagToGive);
                    }
                    Log.ErrorOnce(string.Concat(scannerWhoProvidedTarget, " provided target ", bestTargetOfLastPriority, " but yielded no actual job for pawn ", pawn, ". The CanGiveJob and JobOnX methods may not be synchronized."), 6112651);
                }
                num = workGiver.def.priorityInType;
            }
            return ThinkResult.NoJob;
        }
    }
}
