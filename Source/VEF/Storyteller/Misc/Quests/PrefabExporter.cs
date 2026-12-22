using RimWorld;
using Verse;
using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;
using System.Text;
using LudeonTK;

namespace VEF.Storyteller
{
    public static class PrefabExporter
    {
        [DebugAction("KCSG", "Export prefab(s)", false, false, actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void MassExportPrefabs()
        {
            DebugToolsGeneral.GenericRectTool("Export prefab(s)", delegate (CellRect rect)
            {
                Find.WindowStack.Add(new Dialog_NameMassExport(rect));
            }, closeOnComplete: true);
        }

        public static string GeneratePrefabXml(PrefabDef prefabDef, string defName, CellRect cellRect, bool includeRoof = false, bool includeSpace = true, bool skipNaturalTerrain = false)
        {
            var sb = new StringBuilder();
            var indent = "  ";
            sb.AppendLine("<PrefabDef>");
            sb.AppendLine(indent + "<defName>" + defName + "</defName>");
            sb.AppendLine($"{indent}<size>({cellRect.Width},{cellRect.Height})</size>");

            var things = prefabDef.GetThingsList();
            if (things.Count > 0)
            {
                things = things.OrderBy(t => (t.def.building != null && t.def.building.isEdifice) ? 1 : 0).ToList();
                sb.AppendLine(indent + "<things>");
                for (var i = 0; i < things.Count; i++)
                {
                    var thingData = things[i];
                    sb.AppendLine(indent + indent + "<" + thingData.def.defName + ">");
                    if (thingData.rects != null)
                    {
                        sb.AppendLine(indent + indent + indent + "<rects>");
                        foreach (var rect in thingData.rects)
                        {
                            sb.AppendLine($"{indent}{indent}{indent}{indent}<li>{rect}</li>");
                        }
                        sb.AppendLine(indent + indent + indent + "</rects>");
                    }
                    else if (thingData.positions != null)
                    {
                        sb.AppendLine(indent + indent + indent + "<positions>");
                        foreach (var position in thingData.positions)
                        {
                            sb.AppendLine($"{indent}{indent}{indent}{indent}<li>{position}</li>");
                        }
                        sb.AppendLine(indent + indent + indent + "</positions>");
                    }
                    else
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<position>{thingData.position}</position>");
                    }
                    if (thingData.relativeRotation != RotationDirection.None)
                    {
                        sb.AppendLine(indent + indent + indent + "<relativeRotation>" + Enum.GetName(typeof(RotationDirection), thingData.relativeRotation) + "</relativeRotation>");
                    }
                    if (thingData.stuff != null)
                    {
                        sb.AppendLine(indent + indent + indent + "<stuff>" + thingData.stuff.defName + "</stuff>");
                    }
                    if (thingData.quality.HasValue)
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<quality>{thingData.quality}</quality>");
                    }
                    if (thingData.hp != 0)
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<hp>{thingData.hp}</hp>");
                    }
                    if (thingData.stackCountRange != IntRange.One)
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<stackCountRange>{thingData.stackCountRange.min}~{thingData.stackCountRange.max}</stackCountRange>");
                    }
                    if (thingData.colorDef != null)
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<colorDef>{thingData.colorDef}</colorDef>");
                    }
                    if (thingData.color != default(Color))
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<color>{thingData.color}</color>");
                    }
                    sb.AppendLine(indent + indent + "</" + thingData.def.defName + ">");
                }
                sb.AppendLine(indent + "</things>");
            }

            var terrain = prefabDef.GetTerrainList();
            if (terrain != null && terrain.Count > 0)
            {
                sb.AppendLine(indent + "<terrain>");
                foreach (var item in terrain)
                {
                    if (item.def.HasTag("VEF_NullTerrain") || item.def.HasTag("VEF_PrefabBorder")) continue;
                    if (ModsConfig.OdysseyActive && !includeSpace && item.def == TerrainDefOf.Space) continue;
                    if (skipNaturalTerrain && item.def.natural) continue;
                    sb.AppendLine(indent + indent + "<" + item.def.defName + ">");
                    if (item.color != null)
                    {
                        sb.AppendLine($"{indent}{indent}{indent}<color>{item.color}</color>");
                    }
                    sb.AppendLine(indent + indent + indent + "<rects>");
                    foreach (var rect2 in item.rects)
                    {
                        sb.AppendLine($"{indent}{indent}{indent}{indent}<li>{rect2}</li>");
                    }
                    sb.AppendLine(indent + indent + indent + "</rects>");
                    sb.AppendLine(indent + indent + "</" + item.def.defName + ">");
                }
                sb.AppendLine(indent + "</terrain>");
            }

            if (includeRoof)
            {
                var map = Find.CurrentMap;
                var roofDict = new Dictionary<RoofDef, List<IntVec3>>();
                foreach (var cell in cellRect.Cells)
                {
                    var roof = map.roofGrid.RoofAt(cell);
                    if (roof != null)
                    {
                        if (!roofDict.ContainsKey(roof)) roofDict[roof] = new List<IntVec3>();
                        roofDict[roof].Add(cell);
                    }
                }

                if (roofDict.Count > 0)
                {
                    sb.AppendLine(indent + "<modExtensions>");
                    sb.AppendLine(indent + indent + "<li Class=\"VEF.Storyteller.PrefabExtension\">");
                    sb.AppendLine(indent + indent + indent + "<roofs>");
                    foreach (var kvp in roofDict)
                    {
                        sb.AppendLine(indent + indent + indent + indent + "<li>");
                        sb.AppendLine(indent + indent + indent + indent + indent + "<def>" + kvp.Key.defName + "</def>");
                        sb.AppendLine(indent + indent + indent + indent + indent + "<rects>");
                        foreach (var r in cellRect.EnumerateRectanglesCovering(c => kvp.Value.Contains(c)))
                        {
                            sb.AppendLine($"{indent}{indent}{indent}{indent}{indent}{indent}<li>{r.MovedBy(-cellRect.Min)}</li>");
                        }
                        sb.AppendLine(indent + indent + indent + indent + indent + "</rects>");
                        sb.AppendLine(indent + indent + indent + indent + "</li>");
                    }
                    sb.AppendLine(indent + indent + indent + "</roofs>");
                    sb.AppendLine(indent + indent + "</li>");
                    sb.AppendLine(indent + "</modExtensions>");
                }
            }

            sb.AppendLine("</PrefabDef>");
            return sb.ToString();
        }

        private static void EnsureBaseTerrains(PrefabDef prefabDef, CellRect rect, Map map, bool skipNaturalTerrain = false)
        {
            var baseTerrains = new Dictionary<TerrainDef, HashSet<IntVec3>>();
            foreach (var cell in rect.Cells)
            {
                var baseTerrain = GetBaseTerrain(map, cell);
                if (baseTerrain == null || (!baseTerrain.isFoundation && baseTerrain.layerable) || ModsConfig.OdysseyActive && baseTerrain == TerrainDefOf.Space || baseTerrain.HasTag("VEF_NullTerrain") || skipNaturalTerrain && baseTerrain.natural) continue;

                if (!baseTerrains.TryGetValue(baseTerrain, out var cells))
                {
                    cells = new HashSet<IntVec3>();
                    baseTerrains[baseTerrain] = cells;
                }
                cells.Add(cell);
            }

            var terrain = prefabDef.GetTerrainList();
            terrain.RemoveAll(t => t.def.HasTag("VEF_NullTerrain") || t.def.HasTag("VEF_PrefabBorder"));
            foreach (var (terrainDef, cells) in baseTerrains)
            {
                terrain.RemoveAll(t => t.def == terrainDef);

                var prefabTerrainData = new PrefabTerrainData
                {
                    def = terrainDef,
                    rects = new List<CellRect>()
                };
                foreach (var coveringRect in rect.EnumerateRectanglesCovering(c => cells.Contains(c)))
                {
                    prefabTerrainData.rects.Add(coveringRect.MovedBy(-rect.Min));
                }
                terrain.Insert(0, prefabTerrainData);
            }
        }

        private static TerrainDef GetBaseTerrain(Map map, IntVec3 cell)
        {
            var foundation = map.terrainGrid.FoundationAt(cell);
            if (foundation != null)
                return foundation;

            var under = map.terrainGrid.UnderTerrainAt(cell);
            if (under != null)
                return under;

            var terr = map.terrainGrid.TerrainAt(cell);
            if (terr != null)
                return terr;

            return null;
        }

        private class Dialog_NameMassExport : Window
        {
            private string prefix = "NewPrefab";
            private bool includeRoof = true;
            private bool includeSpace = true;
            private bool skipNaturalTerrain;
            private bool hasSpaceTerrain;
            private CellRect rect;
            public override Vector2 InitialSize => new Vector2(300f, hasSpaceTerrain ? 210f : 180f);

            public Dialog_NameMassExport(CellRect rect)
            {
                this.rect = rect;
                doCloseX = true;
                forcePause = true;
                absorbInputAroundWindow = true;

                var map = Find.CurrentMap;
                hasSpaceTerrain = ModsConfig.OdysseyActive && rect.Cells.Any(c => c.GetTerrain(map) == TerrainDefOf.Space || map.terrainGrid.FoundationAt(c) == TerrainDefOf.Space);
            }

            public override void DoWindowContents(Rect inRect)
            {
                var listing = new Listing_Standard();
                listing.Begin(inRect);
                listing.Label("Prefix:");
                prefix = listing.TextEntry(prefix);
                listing.CheckboxLabeled("Include roof", ref includeRoof);
                listing.CheckboxLabeled("Skip natural terrain", ref skipNaturalTerrain);
                if (hasSpaceTerrain)
                {
                    listing.CheckboxLabeled("Include space terrain", ref includeSpace);
                }
                if (listing.ButtonText("Accept"))
                {
                    MassExport(rect, prefix, includeRoof, includeSpace, skipNaturalTerrain);
                    Close();
                }
                listing.End();
            }

            private void MassExport(CellRect rect, string prefix, bool includeRoof, bool includeSpace, bool skipNaturalTerrain)
            {
                var currentMap = Find.CurrentMap;
                var list = new List<CellRect>();
                var width = rect.maxX - rect.minX + 1;
                var height = rect.maxZ - rect.minZ + 1;
                var separatorX = new HashSet<int>();
                for (var x = rect.minX; x <= rect.maxX; x++)
                {
                    var borderCount = 0;
                    for (var z = rect.minZ; z <= rect.maxZ; z++)
                    {
                        var terrain = new IntVec3(x, 0, z).GetTerrain(currentMap);
                        if (terrain != null && terrain.HasTag("VEF_PrefabBorder"))
                        {
                            borderCount++;
                        }
                    }
                    if (borderCount >= Math.Max(3, (int)(height * 0.5f)))
                    {
                        separatorX.Add(x);
                    }
                }
                var separatorZ = new HashSet<int>();
                for (var z = rect.minZ; z <= rect.maxZ; z++)
                {
                    var borderCount = 0;
                    for (var x = rect.minX; x <= rect.maxX; x++)
                    {
                        var terrain = new IntVec3(x, 0, z).GetTerrain(currentMap);
                        if (terrain != null && terrain.HasTag("VEF_PrefabBorder"))
                        {
                            borderCount++;
                        }
                    }
                    if (borderCount >= Math.Max(3, (int)(width * 0.5f)))
                    {
                        separatorZ.Add(z);
                    }
                }
                var xIntervals = new List<(int min, int max)>();
                var startX = -1;
                for (var x = rect.minX; x <= rect.maxX; x++)
                {
                    if (separatorX.Contains(x))
                    {
                        if (startX != -1)
                        {
                            xIntervals.Add((startX, x - 1));
                            startX = -1;
                        }
                    }
                    else if (startX == -1)
                    {
                        startX = x;
                    }
                }
                if (startX != -1)
                {
                    xIntervals.Add((startX, rect.maxX));
                }
                var zIntervals = new List<(int min, int max)>();
                var startZ = -1;
                for (var z = rect.minZ; z <= rect.maxZ; z++)
                {
                    if (separatorZ.Contains(z))
                    {
                        if (startZ != -1)
                        {
                            zIntervals.Add((startZ, z - 1));
                            startZ = -1;
                        }
                    }
                    else if (startZ == -1)
                    {
                        startZ = z;
                    }
                }
                if (startZ != -1)
                {
                    zIntervals.Add((startZ, rect.maxZ));
                }
                for (var i = 0; i < zIntervals.Count; i++)
                {
                    var zInt = zIntervals[i];
                    for (var k = 0; k < xIntervals.Count; k++)
                    {
                        var xInt = xIntervals[k];
                        var subRect = CellRect.FromLimits(xInt.min, zInt.min, xInt.max, zInt.max);
                        if (subRect.Width >= 2 && subRect.Height >= 2)
                        {
                            list.Add(subRect);
                        }
                    }
                }
                list = list.OrderByDescending((CellRect r) => r.maxZ).ThenBy((CellRect r) => r.minX).ToList();
                var sb = new StringBuilder();
                for (var j = 0; j < list.Count; j++)
                {
                    var prefabDef = PrefabUtility.CreatePrefab(list[j], true, true);
                    EnsureBaseTerrains(prefabDef, list[j], currentMap, skipNaturalTerrain);
                    var defName = list.Count == 1 ? prefix : $"{prefix}_{j + 1}";
                    var value = GeneratePrefabXml(prefabDef, defName, list[j], includeRoof, includeSpace, skipNaturalTerrain);
                    sb.AppendLine(value);
                    PrefabReflection.SetDebugBuffer(prefabDef);
                }
                GUIUtility.systemCopyBuffer = sb.ToString();
                Messages.Message($"Copied {list.Count} prefabs to clipboard.", MessageTypeDefOf.NeutralEvent, historical: false);
            }
        }
    }
}
