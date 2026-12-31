using System.Collections.Generic;
using System.Linq;
using Verse;

namespace PipeSystem
{
    public class PipeNetManager : MapComponent
    {
        public const int PipeNetTickInterval = 100;

        // Cache wanting refill for performance
        public HashSet<Thing> wantRefill = new HashSet<Thing>();
        // All map nets
        public List<PipeNet> pipeNets = new List<PipeNet>();
        // To avoid getting List Count
        private int pipeNetsCount = 0;
        // Valve that link even when off
        public BoolGrid valveGrid;
        // Net needing the no storage alerts
        public List<PipeNet> noStorage = new List<PipeNet>();
        // Thing currently being replaced through ReplaceThing, its replacement, and the nets the replacement joins
        private Thing replacedThing;
        private Thing replacementThing;
        private readonly Dictionary<PipeNetDef, PipeNet> replacementNets = new();

        public PipeNetManager(Map map) : base(map)
        {
            valveGrid = new BoolGrid(map);
        }

        /// <summary>
        /// We draw resources grid if wanted.
        /// </summary>
        public override void MapComponentUpdate()
        {
            base.MapComponentUpdate();
            if (PipeSystemDebug.drawResourcesNetGrid && Current.ProgramState == ProgramState.Playing && Find.CurrentMap == map)
            {
                int num = 0;
                foreach (var net in pipeNets)
                {
                    foreach (var cell in net.networkGrid.ActiveCells)
                    {
                        CellRenderer.RenderCell(cell, num * 0.44f);
                    }
                    ++num;
                }
            }
        }

        /// <summary>
        /// Ticking all net from here.
        /// </summary>
        public override void MapComponentTick()
        {
            base.MapComponentTick();
            for (int i = 0; i < pipeNetsCount; i++)
            {
                var net = pipeNets[i];
                var tick = Find.TickManager.TicksGame;

                if (net.NextTick <= tick)
                {
                    net.PipeSystemTick();
                    net.NextTick = tick + PipeNetTickInterval;
                }
            }
        }

        /// <summary>
        /// Get all the things adjacent cardinal to the given thing.
        /// </summary>
        /// <param name="thing"></param>
        /// <returns>List of things adjacent</returns>
        private List<Thing> NeighbourThingsCardinal(Thing thing)
        {
            List<Thing> things = new List<Thing>();
            var adjCells = GenAdjFast.AdjacentCellsCardinal(thing);
            for (int i = 0; i < adjCells.Count; i++)
            {
                var adj = adjCells[i];
                if (adj.InBounds(map))
                {
                    var thingsAt = map.thingGrid.ThingsListAt(adj);
                    for (int o = 0; o < thingsAt.Count; o++)
                    {
                        var t = thingsAt[o];
                        if (!things.Contains(t))
                            things.Add(t);
                    }
                }
            }

            return things;
        }

        /// <summary>
        /// Get all the things adjacent cardinal to the given thing, as well as on the same tile (including self).
        /// </summary>
        /// <param name="thing"></param>
        /// <returns>List of things adjacent and on the same tile</returns>
        private List<Thing> NeighbourThingsCardinalAndSameInside(Thing thing)
        {
            var things = NeighbourThingsCardinal(thing);
        
            var rect = thing.OccupiedRect();
            for (var z = rect.minZ; z <= rect.maxZ; z++)
            {
                for (var x = rect.minX; x <= rect.maxX; x++)
                {
                    var cell = new IntVec3(x, 0, z);
                    if (cell.InBounds(map))
                    {
                        var thingsAt = map.thingGrid.ThingsListAt(cell);
                        for (int i = 0; i < thingsAt.Count; i++)
                        {
                            var t = thingsAt[i];
                            if (!things.Contains(t))
                                things.Add(t);
                        }
                    }
                }
            }
        
            return things;
        }

        /// <summary>
        /// Get all the nets of the given resource that a thing touches. Also works for a thing that was just despawned from this map.
        /// </summary>
        /// <param name="thing">Thing to look around</param>
        /// <param name="pipeNet">Resource the nets need to manage</param>
        /// <returns>List of nets, without the duplicates</returns>
        internal List<PipeNet> GetAdjacentNets(Thing thing, PipeNetDef pipeNet)
        {
            var nets = new List<PipeNet>();
            foreach (var other in NeighbourThingsCardinalAndSameInside(thing))
            {
                if (other == thing || other is not ThingWithComps thingWithComps)
                    continue;

                foreach (var comp in thingWithComps.GetComps<CompResource>())
                {
                    if (comp.TransmitResourceNow
                        && comp.Props.pipeNet == pipeNet
                        && comp.PipeNet is { } net
                        && !nets.Contains(net))
                    {
                        nets.Add(net);
                    }
                }
            }
            return nets;
        }

        /// <summary>
        /// Destroy a spawned thing and spawn another one in its place, keeping the PipeNet(s) the old thing was part of.
        /// Destroying a connector normally destroys its whole net and rebuilds it from the neighbours, which is slow on large nets.
        /// Since the replacement takes the same cells, the net layout doesn't change, so its comps join the old nets directly.
        /// Falls back to a normal destroy and spawn if the replacement has a different size, or doesn't transmit every resource the old thing did.
        /// </summary>
        /// <param name="oldThing">Spawned thing to destroy, on this manager's map</param>
        /// <param name="newThing">Unspawned thing to spawn at the old thing's position and rotation</param>
        /// <param name="mode">Destroy mode used for the old thing</param>
        /// <returns>The spawned replacement</returns>
        public Thing ReplaceThing(Thing oldThing, Thing newThing, DestroyMode mode = DestroyMode.Vanish)
        {
            var position = oldThing.Position;
            var rotation = oldThing.Rotation;

            if (replacedThing != null || !CanKeepNets(oldThing, newThing))
            {
                oldThing.Destroy(mode);
                return GenSpawn.Spawn(newThing, position, map, rotation);
            }

            replacedThing = oldThing;
            replacementThing = newThing;
            try
            {
                oldThing.Destroy(mode);
                return GenSpawn.Spawn(newThing, position, map, rotation);
            }
            finally
            {
                replacedThing = null;
                replacementThing = null;
                replacementNets.Clear();
                pipeNetsCount = pipeNets.Count;
            }
        }

        /// <summary>
        /// Check if the replacement can join the nets of the old thing, and store those nets in replacementNets.
        /// </summary>
        private bool CanKeepNets(Thing oldThing, Thing newThing)
        {
            replacementNets.Clear();
            if (oldThing.Map != map || oldThing.def.size != newThing.def.size
                || oldThing is not ThingWithComps oldWithComps || newThing is not ThingWithComps newWithComps)
                return false;

            foreach (var oldComp in oldWithComps.GetComps<CompResource>())
            {
                if (oldComp.PipeNet is null or { Destroyed: true })
                    continue;

                var replacementTransmits = false;
                foreach (var newComp in newWithComps.GetComps<CompResource>())
                {
                    if (newComp.Props.pipeNet == oldComp.Props.pipeNet && newComp.TransmitResourceNow)
                    {
                        replacementTransmits = true;
                        break;
                    }
                }
                // The net may need to split without this connector, so it has to be rebuilt
                if (!replacementTransmits)
                {
                    replacementNets.Clear();
                    return false;
                }

                replacementNets[oldComp.Props.pipeNet] = oldComp.PipeNet;
            }
            return true;
        }

        /// <summary>
        /// Register a comp. If no adjacent PipeNet are found, a new one is created.
        /// Else it's added to an existing one, and merging PipeNet if necessary.
        /// </summary>
        /// <param name="comp"></param>
        public void RegisterConnector(CompResource comp)
        {
            // Thing replaced through ReplaceThing: join the net the old thing was part of
            if (replacementThing != null
                && comp.parent == replacementThing
                && replacementNets.TryGetValue(comp.Props.pipeNet, out var keptNet)
                && !keptNet.Destroyed)
            {
                keptNet.RegisterComp(comp);
                return;
            }

            // Check if any other comp from the same parent is already registered
            for (var i = 0; i < comp.parent.AllComps.Count; i++)
            {
                if (comp.parent.AllComps[i] is CompResource other
                    && other != comp
                    && other.PipeNet is { Destroyed: false }
                    && other.Props.pipeNet == comp.Props.pipeNet)
                {
                    other.PipeNet.RegisterComp(comp);
                    return;
                }
            }

            // Get all thing around
            List<Thing> things = NeighbourThingsCardinalAndSameInside(comp.parent);
            // Loop through all of them, trying to find PipeNet(s) of the right resource
            List<PipeNet> foundNets = new List<PipeNet>();
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is ThingWithComps thing)
                {
                    var comps = thing.GetComps<CompResource>();
                    foreach (var compR in comps)
                    {
                        if (compR != null
                            && compR != comp
                            && compR.TransmitResourceNow
                            && compR.Props.pipeNet == comp.Props.pipeNet
                            && compR.PipeNet is { Destroyed: false } p
                            && !foundNets.Contains(p))
                        {
                            foundNets.Add(p);
                        }
                    }
                }
            }

            // If no PipeNet are adjacent, we create a new one
            if (foundNets.Count == 0)
            {
                pipeNets.Add(PipeNetMaker.MakePipeNet(new List<CompResource> { comp }, map, comp.Props.pipeNet));
                pipeNetsCount++;
                PipeSystemDebug.Message($"Creating new net");
            }
            // We found only one, register the comp to it
            else if (foundNets.Count == 1)
            {
                foundNets[0].RegisterComp(comp);
                PipeSystemDebug.Message($"Adding comp to existing net");
            }
            // We found multiple, we keep the first add the comp to it and merge the others
            else if (foundNets.Count > 1)
            {
                foundNets[0].RegisterComp(comp);
                for (int i = 0; i < foundNets.Count - 1; i++)
                {
                    foundNets[0].Merge(foundNets[i + 1]);
                }
                PipeSystemDebug.Message($"Merged {foundNets.Count} networks");
                pipeNetsCount = pipeNets.Count;
            }
            PipeSystemDebug.Message($"Network(s) number: {pipeNets.Count}");
        }

        /// <summary>
        /// Unregister a comp. We remove it from it's net, and recreate PipeNet(s) if needed.
        /// </summary>
        /// <param name="comp"></param>
        public void UnregisterConnector(CompResource comp)
        {
            if (comp.PipeNet is null or { Destroyed: true })
                return;

            // Thing replaced through ReplaceThing: the replacement takes the same cells, so the net layout doesn't change.
            // Only remove the comp from its net, instead of destroying the net and rebuilding it.
            if (replacedThing != null && comp.parent == replacedThing)
            {
                var net = comp.PipeNet;
                net.UnregisterComp(comp);
                comp.PipeNet = null;
                // The net destroys itself when its last connector is removed
                pipeNetsCount = pipeNets.Count;
                return;
            }

            // Get all thing around
            List<Thing> things = NeighbourThingsCardinalAndSameInside(comp.parent);
            // Loop through all of them, trying to find PipeNet(s) of the right resource
            List<CompResource> foundConnectors = new List<CompResource>();
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is ThingWithComps thing)
                {
                    var comps = thing.GetComps<CompResource>();
                    foreach (var compR in comps)
                    {
                        if (compR != null
                            && compR != comp
                            && compR.TransmitResourceNow
                            && compR.Props.pipeNet == comp.Props.pipeNet
                            && !foundConnectors.Contains(compR))
                        {
                            foundConnectors.Add(compR);
                        }
                    }
                }
            }

            // Grab (and set to 0) the overflow from the network
            var overflow = comp.PipeNet.OverflowAmount;
            comp.PipeNet.OverflowAmount = 0;
            // Destroy the PipeNet
            comp.PipeNet.Destroy();
            pipeNetsCount--;
            // Grab a remaining connector to push the overflow to, if any
            var remainingConnector = foundConnectors.FirstOrDefault();
            // Recreate PipeNet(s) based on neigbours connectors
            CreatePipeSystemNets(foundConnectors, comp.Props.pipeNet);
            // If we've had any overflow, try distributing it to the newly created new (or a random net, if none)
            if (overflow > 0)
                (remainingConnector?.PipeNet ?? pipeNets.FirstOrDefault(x => x.def == comp.Props.pipeNet))?.DistributeToOverflow(overflow, true);

            PipeSystemDebug.Message($"Network(s) number: {pipeNets.Count}");
        }

        /// <summary>
        /// Create PipeNet(s) from a list of connectors
        /// </summary>
        /// <param name="connectors"></param>
        /// <param name="pipeNet"></param>
        public void CreatePipeSystemNets(List<CompResource> connectors, PipeNetDef pipeNet)
        {
            while (connectors.Any())
            {
                pipeNets.Add(CreatePipeNetFrom(connectors.First(), pipeNet, out var treated));
                pipeNetsCount++;
                // remove things we've seen from the list
                foreach (var connector in treated)
                    connectors.Remove(connector);
            }
        }

        /// <summary>
        /// Create PipeNet from a root connector
        /// </summary>
        /// <param name="rootComp">Root resouce comp</param>
        /// <param name="pipeNet">Pipe net definition</param>
        /// <param name="treated">Out net connectors</param>
        /// <returns>PipeNet</returns>
        public PipeNet CreatePipeNetFrom(CompResource rootComp, PipeNetDef pipeNet, out HashSet<CompResource> treated)
        {
            Queue<CompResource> queue = new Queue<CompResource>();
            HashSet<CompResource> newNet = new HashSet<CompResource>();
            treated = new HashSet<CompResource>();

            if (rootComp.TransmitResourceNow)
            {
                queue.Enqueue(rootComp);
                treated.Add(rootComp);
                // While queue isn't empty
                while (queue.Count != 0)
                {
                    CompResource current = queue.Dequeue();
                    newNet.Add(current);
                    // Get neigbours things
                    var things = NeighbourThingsCardinalAndSameInside(current.parent);
                    for (int i = 0; i < things.Count; i++)
                    {
                        var thing = things[i];
                        if (thing is ThingWithComps tWC)
                        {
                            var comps = tWC.GetComps<CompResource>();
                            foreach (var comp in comps)
                            {
                                if (comp.Props.pipeNet == pipeNet && treated.Add(comp))
                                {
                                    if (comp.TransmitResourceNow)
                                    {
                                        queue.Enqueue(comp);
                                    }
                                }
                            }
                        }
                    }
                }
                // Return the new network
                return PipeNetMaker.MakePipeNet(newNet, map, rootComp.Props.pipeNet);
            }
            else
            {
                treated.Add(rootComp);
                return PipeNetMaker.MakePipeNet(new List<CompResource> { rootComp }, map, rootComp.Props.pipeNet);
            }
        }

        /// <summary>
        /// Search the registered nets to find one of the right resource at a cell.
        /// </summary>
        /// <param name="cell">Cell we are looking for</param>
        /// <param name="resource">Resource the net need to manage</param>
        /// <returns>The PipeNet found or null</returns>
        public PipeNet GetPipeNetAt(IntVec3 cell, PipeNetDef resource)
        {
            for (int i = 0; i < pipeNetsCount; i++)
            {
                PipeNet pipeNet = pipeNets[i];
                if (pipeNet.def == resource && (pipeNet.networkGrid[cell] || valveGrid[cell]))
                    return pipeNet;
            }
            return null;
        }

        /// <summary>
        /// Register a valve
        /// </summary>
        /// <param name="pipeValve"></param>
        public void RegisterValve(CompPipeValve pipeValve)
        {
            if (pipeValve.Props.alwaysLinkToPipes)
            {
                foreach (var c in pipeValve.parent.OccupiedRect())
                {
                    valveGrid.Set(c, true);
                }
            }
        }

        /// <summary>
        /// Unregister a valve
        /// </summary>
        /// <param name="pipeValve"></param>
        public void UnregisterValve(CompPipeValve pipeValve)
        {
            if (pipeValve.Props.alwaysLinkToPipes)
            {
                foreach (var c in pipeValve.parent.OccupiedRect())
                {
                    valveGrid.Set(c, false);
                }
            }
        }

        /// <summary>
        /// Cache storage that want to be refilled for quicker job scanner
        /// </summary>
        public void UpdateRefillableWith(Thing thing)
        {
            if (!wantRefill.Add(thing))
                wantRefill.Remove(thing);
        }
    }
}
