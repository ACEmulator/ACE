using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Physics.Common;

using OldAdjustCell = global::ACE.Server.Physics.Util.AdjustCell;
using OldEnvCell = global::ACE.Server.Physics.Common.EnvCell;
using OldLandCell = global::ACE.Server.Physics.Common.LandCell;
using OldLScape = global::ACE.Server.Physics.Common.LScape;
using OldPolygon = global::ACE.Server.Physics.Polygon;
using OldSortCell = global::ACE.Server.Physics.Common.SortCell;
using EnvCell = global::ACE.Physics.Common.EnvCell;
using LandCell = global::ACE.Physics.Common.LandCell;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The library's landblocks against those of ACE.Server's physics, for a sample of the cell dat:
    /// the same terrain, the same cells, and the same buildings, placed objects and scenery in the same cells.
    /// </summary>
    [TestClass]
    public class LandscapeTests
    {
        private const int QueriesPerLandblock = 60;
        private const int QueriesPerCell = 6;

        [TestMethod]
        public void APlaceIndoors_IsInTheCellTheServerFinds()
        {
            var world = Worlds.Require();
            var inputs = new Inputs(37);

            var landblocks = 0;
            var inACell = 0;
            var inNone = 0;

            foreach (var sample in Worlds.Samples().Where(s => s.Cells > 0).OrderByDescending(s => s.Cells).Take(24))
            {
                var expected = OldAdjustCell.Get(sample.Id >> 16);
                var landblock = world.GetLandblock(sample.Id);
                var cells = landblock.GetEnvCells();

                SameBits.Assert(expected.EnvCells.Count, cells.Count, $"landblock {sample.Id:X8} indoor cells");

                landblocks++;

                for (var i = 0; i < 400; i++)
                {
                    // around a cell, where cells meet and overlap, and now and then anywhere
                    var near = cells[inputs.Int(cells.Count)].Pos.Frame.Origin;
                    var point = inputs.Chance(8) ? inputs.Vector(-50.0f, 250.0f) : near + inputs.Vector(-8.0f, 8.0f);

                    var expectedCell = expected.GetCell(point);
                    var actualCell = landblock.FindEnvCell(point);

                    SameBits.Assert(expectedCell ?? 0, actualCell, $"landblock {sample.Id:X8}, the cell of {point}");

                    if (actualCell != 0)
                        inACell++;
                    else
                        inNone++;
                }
            }

            Assert.IsGreaterThan(10, landblocks);
            Assert.IsGreaterThan(500, inACell);
            Assert.IsGreaterThan(500, inNone);
        }

        [TestMethod]
        public void Terrain_IsBuiltAndAnswersAsTheServers()
        {
            var world = Worlds.Require();
            var inputs = new Inputs(31);

            var water = 0;

            foreach (var sample in Worlds.Samples())
            {
                var expected = Worlds.OldLandblock(sample.Id);
                var actual = world.GetLandblock(sample.Id);
                var what = $"landblock {sample.Id:X8}";

                SameBits.Assert(expected.ID, actual.Id, what + " id");
                SameBits.Assert((int)expected.WaterType, (int)actual.WaterType, what + " water");
                SameBits.Assert(expected.MinZ, actual.MinZ, what + " lowest");
                SameBits.Assert(expected.MaxZ, actual.MaxZ, what + " highest");
                SameBits.Assert(expected.BlockCoord.X, actual.BlockCoord.X, what + " block x");
                SameBits.Assert(expected.BlockCoord.Y, actual.BlockCoord.Y, what + " block y");

                if (actual.WaterType != WaterType.NotWater)
                    water++;

                SameBits.Assert(expected.VertexArray.Vertices.Count, actual.Vertices.Length, what + " vertices");

                for (var i = 0; i < actual.Vertices.Length; i++)
                    SameBits.Assert(expected.VertexArray.Vertices[i].Origin, actual.Vertices[i], $"{what} vertex {i}");

                SameBits.Assert(expected.Polygons.Count, actual.Polygons.Length, what + " polygons");

                for (var i = 0; i < actual.Polygons.Length; i++)
                    SameObjects.Assert(expected.Polygons[i], actual.Polygons[i], $"{what} polygon {i}");

                for (var i = 0; i < actual.LandCells.Length; i++)
                {
                    var expectedCell = (OldLandCell)expected.LandCells[i];
                    var actualCell = actual.LandCells[i];
                    var cellWhat = $"{what} cell {i}";

                    SameBits.Assert(expectedCell.ID, actualCell.Id, cellWhat + " id");
                    SameBits.Assert((int)expectedCell.WaterType, (int)actualCell.WaterType, cellWhat + " water");
                    SameBits.Assert(expectedCell.Pos, actualCell.Pos, cellWhat + " position");
                    SameBits.Assert(expectedCell.SeenOutside, actualCell.SeenOutside, cellWhat + " seen outside");
                    SameBits.Assert(expectedCell.RestrictionObj, actualCell.RestrictionObj, cellWhat + " restriction");

                    // a cell's two polygons are two of the landblock's
                    for (var j = 0; j < 2; j++)
                        SameBits.Assert(expected.Polygons.IndexOf(expectedCell.Polygons[j]), Array.IndexOf(actual.Polygons, actualCell.Polygons[j]), $"{cellWhat} polygon {j}");
                }

                for (var i = 0; i < QueriesPerLandblock; i++)
                {
                    // some of the points are on an edge of the landblock or of a cell
                    var point = new Vector3(inputs.Chance(8) ? inputs.Int(9) * 24.0f : inputs.Plain(0.0f, 192.0f), inputs.Chance(8) ? inputs.Int(9) * 24.0f : inputs.Plain(0.0f, 192.0f), inputs.Plain(-20.0f, 300.0f));
                    var pointWhat = $"{what} at {point}";

                    SameBits.Assert(expected.GetZ(point), actual.GetZ(point), pointWhat + " ground height");

                    // a point on the far edge of the landblock is past the last road cell: the server's physics throws, and so does the library
                    SameBits.Assert(Answer(() => expected.OnRoad(point)), Answer(() => actual.OnRoad(point)), pointWhat + " on a road");

                    var cellIndex = inputs.Int(64);
                    var expectedCell = (OldLandCell)expected.LandCells[cellIndex];
                    var actualCell = actual.LandCells[cellIndex];

                    SameBits.Assert(expectedCell.point_in_cell(point), actualCell.PointInCell(point), $"{pointWhat} in cell {cellIndex}");
                    SameBits.Assert(expectedCell.get_water_depth(point), actualCell.GetWaterDepth(point), $"{pointWhat} water depth in cell {cellIndex}");

                    OldPolygon expectedWalkable = null;
                    expectedCell.find_terrain_poly(point, ref expectedWalkable);

                    var actualWalkable = actualCell.FindTerrainPoly(point);

                    SameBits.Assert(expectedWalkable == null ? -1 : expected.Polygons.IndexOf(expectedWalkable), actualWalkable == null ? -1 : Array.IndexOf(actual.Polygons, actualWalkable), $"{pointWhat} terrain polygon of cell {cellIndex}");
                }
            }

            Console.WriteLine($"{Worlds.Samples().Count} landblocks, {water} with water");

            Assert.IsGreaterThan(0, water);
        }

        private static string Answer(Func<bool> question)
        {
            try
            {
                return question().ToString();
            }
            catch (Exception ex) when (ex is ArgumentOutOfRangeException || ex is IndexOutOfRangeException)
            {
                return "out of range";
            }
        }

        [TestMethod]
        public void BuildingsObjectsAndScenery_ArePlacedAsTheServers()
        {
            var world = Worlds.Require();

            int buildings = 0, statics = 0, scenery = 0, shadows = 0;

            foreach (var sample in Worlds.Samples())
            {
                var expected = Worlds.OldLandblock(sample.Id);
                var actual = world.GetLandblock(sample.Id);
                var what = $"landblock {sample.Id:X8}";

                SameBits.Assert(expected.Buildings.Count, actual.Buildings.Count, what + " buildings");

                for (var i = 0; i < expected.Buildings.Count; i++)
                {
                    var expectedBuilding = expected.Buildings[i];
                    var actualBuilding = actual.Buildings[i];
                    var buildingWhat = $"{what} building {i}";

                    SameObjects.Assert(expectedBuilding, actualBuilding, buildingWhat);
                    SameBits.Assert(expectedBuilding.NumLeaves, actualBuilding.NumLeaves, buildingWhat + " leaves");
                    SameBits.Assert(expectedBuilding.Portals.Count, actualBuilding.Portals.Count, buildingWhat + " portals");

                    for (var j = 0; j < expectedBuilding.Portals.Count; j++)
                    {
                        SameBits.Assert(expectedBuilding.Portals[j].OtherCellId, actualBuilding.Portals[j].OtherCellId, $"{buildingWhat} portal {j} cell");
                        SameBits.Assert(expectedBuilding.Portals[j].OtherPortalId, actualBuilding.Portals[j].OtherPortalId, $"{buildingWhat} portal {j} portal");
                        SameBits.Assert(expectedBuilding.Portals[j].ExactMatch, actualBuilding.Portals[j].ExactMatch, $"{buildingWhat} portal {j} exact match");
                        SameBits.Assert(expectedBuilding.Portals[j].PortalSide, actualBuilding.Portals[j].PortalSide, $"{buildingWhat} portal {j} side");
                    }

                    var expectedCells = string.Join(" ", expectedBuilding.get_building_cells().Select(c => c.ID.ToString("X8")));
                    var actualCells = string.Join(" ", actualBuilding.GetBuildingCells().Select(c => c.Id.ToString("X8")));

                    SameBits.Assert(expectedCells, actualCells, buildingWhat + " cells");
                }

                SameObjects.Assert(expected.StaticObjects, actual.StaticObjects, what + " placed object");
                SameObjects.Assert(expected.Scenery, actual.Scenery, what + " scenery");

                buildings += actual.Buildings.Count;
                statics += actual.StaticObjects.Count;
                scenery += actual.Scenery.Count;

                for (var i = 0; i < actual.LandCells.Length; i++)
                {
                    var expectedCell = (OldSortCell)expected.LandCells[i];
                    var actualCell = actual.LandCells[i];

                    SameBits.Assert(expectedCell.has_building(), actualCell.HasBuilding, $"{what} cell {i} has a building");
                    SameObjects.AssertContents(expectedCell, actualCell, $"{what} cell {i}");

                    shadows += actualCell.ShadowObjectList.Count;
                }
            }

            Console.WriteLine($"{buildings} buildings, {statics} placed objects, {scenery} scenery objects, {shadows} entries of objects in outdoor cells");

            Assert.IsGreaterThan(100, buildings);
            Assert.IsGreaterThan(1000, statics);
            Assert.IsGreaterThan(1000, scenery);
        }

        [TestMethod]
        public void IndoorCells_AreBuiltAndAnswersAsTheServers()
        {
            var world = Worlds.Require();
            var inputs = new Inputs(33);

            int cells = 0, statics = 0, visible = 0, seenOutside = 0, repeatedVisible = 0;

            foreach (var sample in Worlds.Samples().Where(s => s.Cells > 0))
            {
                for (var i = 0; i < sample.Cells; i++)
                {
                    var cellId = (sample.Id & 0xFFFF0000) | (uint)(0x100 + i);
                    var what = $"cell {cellId:X8}";

                    var expected = (OldEnvCell)OldLScape.get_landcell(cellId);
                    var actual = (EnvCell)world.GetLandCell(cellId);

                    SameBits.Assert(expected != null, actual != null, what + " is there");

                    if (expected == null)
                        continue;

                    cells++;

                    SameBits.Assert(expected.ID, actual.Id, what + " id");
                    SameBits.Assert((uint)expected.Flags, (uint)actual.Flags, what + " flags");
                    SameBits.Assert(expected.EnvironmentID, actual.EnvironmentId, what + " environment");
                    SameBits.Assert(expected.CellStructureID, actual.CellStructureId, what + " structure");
                    SameBits.Assert(expected.CellStructure != null, actual.CellStructure != null, what + " has a structure");
                    SameBits.Assert(expected.Pos, actual.Pos, what + " position");
                    SameBits.Assert(expected.SeenOutside, actual.SeenOutside, what + " seen outside");
                    SameBits.Assert(expected.RestrictionObj, actual.RestrictionObj, what + " restriction");
                    SameBits.Assert((int)expected.WaterType, (int)actual.WaterType, what + " water");
                    SameBits.Assert(expected.Portals.Count, actual.Portals.Count, what + " portals");

                    if (actual.SeenOutside)
                        seenOutside++;

                    var expectedVisible = string.Join(" ", expected.VisibleCells.Values.Select(c => c.ID.ToString("X8")));
                    var actualVisible = string.Join(" ", actual.VisibleCells.ToArray().Select(c => c.Id.ToString("X8")));

                    SameBits.Assert(expectedVisible, actualVisible, what + " visible cells");

                    visible += actual.VisibleCellCount;

                    if (actual.VisibleCellIds.Distinct().Count() != actual.VisibleCellIds.Count)
                        repeatedVisible++;

                    SameObjects.Assert(expected.StaticObjects, actual.StaticObjects, what + " placed object");
                    SameObjects.AssertContents(expected, actual, what);

                    statics += actual.StaticObjects == null ? 0 : actual.StaticObjects.Count;

                    if (actual.CellStructure == null)
                        continue;

                    for (var j = 0; j < QueriesPerCell; j++)
                    {
                        // points around the cell, in the landblock's space; most are inside it or one of its neighbours
                        var point = actual.Pos.Frame.LocalToGlobal(inputs.PlainVector(-8.0f, 8.0f));
                        var pointWhat = $"{what} at {point}";

                        SameBits.Assert(expected.point_in_cell(point), actual.PointInCell(point), pointWhat + " in the cell");

                        var searchCells = inputs.Chance(2);

                        var expectedChild = expected.find_visible_child_cell(point, searchCells);
                        var actualChild = actual.FindVisibleChildCell(point, searchCells);

                        SameBits.Assert(expectedChild == null ? 0 : expectedChild.ID, actualChild == null ? 0 : actualChild.Id, $"{pointWhat} visible child cell (search {searchCells})");
                    }
                }
            }

            Console.WriteLine($"{cells} indoor cells, {seenOutside} seen from outside, {visible} entries of visible cells, {statics} placed objects");
            Console.WriteLine($"{repeatedVisible} cells name a visible cell more than once");

            Assert.IsGreaterThan(1000, cells);
            Assert.IsGreaterThan(100, statics);
        }

        /// <summary>
        /// Rooms load one another, and an object can reach into one that is not there yet. Whichever room is asked for first,
        /// the objects end up in the rooms that the server's are in after a second look (Worlds.LoadRooms).
        /// </summary>
        [TestMethod]
        [DataRow(PhysicsRole.Server, false)]
        [DataRow(PhysicsRole.Server, true)]
        [DataRow(PhysicsRole.Client, false)]
        public void RoomObjects_AreInEveryRoomTheyReach(PhysicsRole role, bool lastRoomFirst)
        {
            var world = new PhysicsWorld(DatFiles.Require(), role);
            var inSeveral = 0;

            foreach (var sample in Worlds.Samples().Where(s => s.Cells > 0))
            {
                var firstRoom = (sample.Id & 0xFFFF0000) | 0x100;

                string Rooms(IEnumerable<uint> cells) => string.Join(" ", cells.Where(id => id >= firstRoom && id < sample.Id).Order().Select(id => id.ToString("X8")));

                for (var i = 0; i < sample.Cells; i++)
                    world.GetLandCell(firstRoom + (uint)(lastRoomFirst ? sample.Cells - 1 - i : i));

                for (var i = 0; i < sample.Cells; i++)
                {
                    var expected = ((OldEnvCell)OldLScape.get_landcell(firstRoom + (uint)i)).StaticObjects;
                    var actual = ((EnvCell)world.GetLandCell(firstRoom + (uint)i)).StaticObjects;

                    SameBits.Assert(expected.Count, actual.Count, $"cell {firstRoom + i:X8} placed objects");

                    for (var j = 0; j < expected.Count; j++)
                    {
                        Assert.IsFalse(actual[j].HasMissingCells, Worlds.Describe(actual[j]));
                        SameBits.Assert(Rooms(expected[j].ShadowObjects.Keys), Rooms(actual[j].ShadowObjects.Select(s => s.Cell.Id)), $"{Worlds.Describe(actual[j])} rooms it reaches into");

                        if (actual[j].ShadowObjects.Count > 1)
                            inSeveral++;
                    }
                }
            }

            Assert.IsGreaterThan(1000, inSeveral);
        }
    }
}
