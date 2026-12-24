using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;

using ACE.DatLoader.FileTypes;
using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A landblock: a square of land, 192 by 192, with its 64 land cells, its indoor cells, and the buildings and objects the dat files place on it.
    /// </summary>
    public sealed class Landblock
    {
        public const int SideCellCount = LandDefs.BlockSide;
        public const int SideVertexCount = LandDefs.BlockSide + 1;

        private const float RoadWidth = 5.0f;
        private const float TileLength = 24.0f;

        // which kinds of terrain are water
        private static readonly byte[] surfChar =
        {
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            1, 1, 1, 1, 1, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0
        };

        public readonly PhysicsWorld World;
        public readonly uint Id;

        public readonly CellLandblock Dat;

        /// <summary>
        /// What the dat files place on the landblock. Null when there is nothing.
        /// </summary>
        public readonly LandblockInfo Info;

        /// <summary>
        /// The land coordinate of the south-west cell.
        /// </summary>
        public readonly Vector2 BlockCoord;

        public readonly float MinZ;
        public readonly float MaxZ;

        public WaterType WaterType { get; private set; }

        /// <summary>
        /// The 81 corners of the land cells, by x * 9 + y.
        /// </summary>
        public readonly Vector3[] Vertices = new Vector3[SideVertexCount * SideVertexCount];

        /// <summary>
        /// The 128 triangles of the terrain, two for each land cell.
        /// </summary>
        public readonly Polygon[] Polygons = new Polygon[SideCellCount * SideCellCount * 2];

        /// <summary>
        /// The 64 land cells, by x * 8 + y.
        /// </summary>
        public readonly LandCell[] LandCells = new LandCell[SideCellCount * SideCellCount];

        public readonly List<BuildingObj> Buildings = new List<BuildingObj>();

        /// <summary>
        /// The objects the dat places outdoors.
        /// </summary>
        public readonly List<PhysicsObj> StaticObjects = new List<PhysicsObj>();

        /// <summary>
        /// The trees, rocks and so on that the terrain grows.
        /// </summary>
        public readonly List<PhysicsObj> Scenery = new List<PhysicsObj>();

        /// <summary>
        /// The objects in the landblock that do not come from the dat files.
        /// </summary>
        public List<PhysicsObj> ServerObjects { get; private set; } = new List<PhysicsObj>();

        // The static objects with an animation or a script of their own, in a client's world. Null in a server's.
        // Objects are only added, and from any thread: an indoor cell brings its own when it is first asked for.
        private readonly List<PhysicsObj> animatedObjects;

        // the indoor cells that are loaded, by the low half of their id
        private readonly ConcurrentDictionary<uint, EnvCell> envCells = new ConcurrentDictionary<uint, EnvCell>();
        private readonly Lock envCellLock = new Lock();

        // Under the lock: how many indoor cells are being loaded, one from within another, and the objects of them that reached for a cell that was not there
        private int envCellsLoading;
        private List<PhysicsObj> incompleteStatics;

        private List<Landblock> adjacents;
        private List<EnvCell> allEnvCells;
        private bool? isDungeon;

        /// <summary>
        /// Builds the terrain. Buildings and objects follow in <see cref="PostInit"/>.
        /// </summary>
        public Landblock(PhysicsWorld world, CellLandblock landblock)
        {
            World = world;
            Dat = landblock;
            Id = landblock.Id;

            if (!world.IsServer)
                animatedObjects = new List<PhysicsObj>();

            ConstructVertices();
            ConstructPolygons();
            CalcWater();

            if (landblock.HasObjects)
                Info = world.Data.CellDat.ReadFromDat<LandblockInfo>(Id - 1);

            BlockCoord = LandDefs.BlockIdToLcoord(Id).Value;

            var minHeight = byte.MaxValue;
            var maxHeight = byte.MinValue;

            foreach (var height in Dat.Height)
            {
                if (height < minHeight) minHeight = height;
                if (height > maxHeight) maxHeight = height;
            }

            MinZ = world.Data.LandHeightTable[minHeight];
            MaxZ = world.Data.LandHeightTable[maxHeight];
        }

        /// <summary>
        /// Makes the buildings, the objects and the scenery. The world calls it once, when the landblock can be found:
        /// placing an object looks up cells, this landblock's among them.
        /// </summary>
        public void PostInit()
        {
            InitBuildings();
            InitStaticObjs();

            if (World.UseSceneFiles)
                GetLandScenes();

            if (!World.IsServer)
                RecalcCrossCellsAround();
        }

        // retail works the static objects of every landblock it holds out again each time it takes its landblocks (LScape::grab_visible_cells).
        // Here the landblocks around one that arrives do it: only their objects can have reached for its cells
        private void RecalcCrossCellsAround()
        {
            var blockX = (int)(Id >> 24);
            var blockY = (int)((Id >> 16) & 0xFF);

            for (var x = blockX - 1; x <= blockX + 1; x++)
            {
                for (var y = blockY - 1; y <= blockY + 1; y++)
                {
                    if (x < 0 || y < 0 || x > 0xFF || y > 0xFF || x == blockX && y == blockY)
                        continue;

                    World.FindLandblock(((uint)x << 24) | ((uint)y << 16) | 0xFFFF)?.RecalcCrossCells();
                }
            }
        }

        // the static objects that reached for a cell that was not there: the ones the dat places outdoors and in the indoor cells that are loaded, and the scenery
        private void RecalcCrossCells()
        {
            RecalcCrossCells(StaticObjects);
            RecalcCrossCells(Scenery);

            foreach (var cell in envCells.Values)
                RecalcCrossCells(cell.StaticObjects);
        }

        private static void RecalcCrossCells(List<PhysicsObj> objects)
        {
            if (objects == null)
                return;

            foreach (var obj in objects)
            {
                if (obj.HasMissingCells)
                    obj.CalcCrossCellsStatic();
            }
        }

        /// <summary>
        /// Moves the static objects of the landblock that have an animation or a script of their own on to the time of the world:
        /// the objects the dat places outdoors and in the indoor cells that are loaded, and the scenery.<para />
        /// The physics does not do this by itself. A client that draws calls it once a frame, after
        /// <see cref="PhysicsWorld.UpdateObjects"/>, for each landblock it draws: an object takes a step when a thirtieth of a second
        /// has passed since its last. In a server's world it does nothing.
        /// </summary>
        public void AnimateStaticObjects()
        {
            if (animatedObjects == null)
                return;

            for (var i = 0; ; i++)
            {
                PhysicsObj obj;

                // the lock is not held while the object takes its step: the step tells the host of hooks
                lock (animatedObjects)
                {
                    if (i >= animatedObjects.Count)
                        return;

                    obj = animatedObjects[i];
                }

                obj.AnimateStaticObject();
            }
        }

        // retail: CPhysics::AddStaticAnimatingObject. Retail has one list for the world and takes an object off it when it is destroyed.
        // Here a landblock keeps its own, which goes with the landblock.
        internal void AddIfAnimated(PhysicsObj obj)
        {
            if (animatedObjects == null || (obj.State & (PhysicsState.HasDefaultAnim | PhysicsState.HasDefaultScript)) == 0)
                return;

            lock (animatedObjects)
                animatedObjects.Add(obj);
        }

        private void ConstructVertices()
        {
            var heightTable = World.Data.LandHeightTable;

            for (var x = 0; x < SideVertexCount; x++)
            {
                var cellX = x * LandDefs.CellLength;

                for (var y = 0; y < SideVertexCount; y++)
                {
                    var cellY = y * LandDefs.CellLength;

                    var vertexIdx = x * SideVertexCount + y;

                    Vertices[vertexIdx] = new Vector3(cellX, cellY, heightTable[Dat.Height[vertexIdx]]);
                }
            }
        }

        private void ConstructPolygons()
        {
            var lcoord = LandDefs.BlockIdToLcoord(Id).Value;

            var polyNum = 1;
            var seedA = (uint)((int)lcoord.X * LandDefs.VertexPerCell * 214614067);
            var seedB = (uint)((int)lcoord.X * LandDefs.VertexPerCell * 1109124029);

            for (var x = 0; x < SideCellCount; x++)
            {
                var lcoordX = lcoord.X + x;
                var originY = 1;
                var originX = polyNum;

                for (var y = 0; y < SideCellCount; y++)
                {
                    var lcoordY = (int)lcoord.Y + y;
                    var magicB = seedB;
                    var magicA = seedA + 1813693831;

                    // which way the cell's square is cut in two
                    var splitDir = (uint)(((int)lcoord.Y * LandDefs.VertexPerCell + y) * magicA - magicB - 1369149221);

                    var cellIdx = x * SideCellCount + y;
                    var vertIdx = x * SideVertexCount + y;
                    var firstPoly = (x * SideCellCount + y) * 2;
                    var nextVertIdx = (x + 1) * SideVertexCount + y;

                    var cell = new LandCell(this, (uint)LandDefs.LcoordToGid(lcoordX, lcoordY));

                    cell.Pos.Frame.Origin.X = originX * LandDefs.HalfSquareLength;
                    cell.Pos.Frame.Origin.Y = originY * LandDefs.HalfSquareLength;

                    if (splitDir * 2.3283064e-10 < 0.5f)
                    {
                        cell.Polygons[0] = AddPolygon(firstPoly, vertIdx, nextVertIdx, vertIdx + 1);
                        cell.Polygons[1] = AddPolygon(firstPoly + 1, nextVertIdx + 1, vertIdx + 1, nextVertIdx);
                    }
                    else
                    {
                        cell.Polygons[0] = AddPolygon(firstPoly, vertIdx, nextVertIdx, nextVertIdx + 1);
                        cell.Polygons[1] = AddPolygon(firstPoly + 1, vertIdx, nextVertIdx + 1, vertIdx + 1);
                    }

                    LandCells[cellIdx] = cell;

                    originY += 2;
                }

                seedB += 1109124029 * (uint)LandDefs.VertexPerCell;
                seedA += 214614067 * (uint)LandDefs.VertexPerCell;
                polyNum += 2;
            }
        }

        private Polygon AddPolygon(int polyIdx, int v0, int v1, int v2)
        {
            var polygon = new Polygon(polyIdx, new[] { Vertices[v0], Vertices[v1], Vertices[v2] }, CullMode.Landblock);

            Polygons[polyIdx] = polygon;

            return polygon;
        }

        private void CalcWater()
        {
            var hasWater = false;
            var waterblock = true;

            for (var x = 0; x < SideCellCount; x++)
            {
                for (var y = 0; y < SideCellCount; y++)
                {
                    CalcCellWater(x, y, out var cellHasWater, out var cellFullyFlooded);

                    var cell = LandCells[x * SideCellCount + y];

                    if (cellHasWater)
                    {
                        hasWater = true;

                        if (cellFullyFlooded)
                            cell.WaterType = WaterType.EntirelyWater;
                        else
                        {
                            cell.WaterType = WaterType.PartiallyWater;
                            waterblock = false;
                        }
                    }
                    else
                    {
                        cell.WaterType = WaterType.NotWater;
                        waterblock = false;
                    }
                }
            }

            WaterType = hasWater ? waterblock ? WaterType.EntirelyWater : WaterType.PartiallyWater : WaterType.NotWater;
        }

        private void CalcCellWater(int x, int y, out bool cellHasWater, out bool cellFullyFlooded)
        {
            cellHasWater = false;
            cellFullyFlooded = true;

            for (var vx = x; vx <= x + 1; vx++)
            {
                for (var vy = y; vy <= y + 1; vy++)
                {
                    var terrainIdx = vx * SideVertexCount + vy;

                    if (surfChar[Dat.Terrain[terrainIdx] >> 2 & 0x1F] == 1)
                        cellHasWater = true;
                    else
                        cellFullyFlooded = false;
                }
            }
        }

        /// <param name="blockCellId">The land cell the point is in.</param>
        public float CalcWaterDepth(uint blockCellId, Vector3 point)
        {
            var cellId = ((int)blockCellId & 0xFFFF) - 1;

            var cellX = cellId / 8;
            var cellY = cellId % 8;

            var terrainIdx = cellX * LandDefs.VertexDim + cellY;

            if (point.X % 24.0f >= 12.0f)
                terrainIdx += 9;

            if (point.Y % 24.0f >= 12.0f)
                terrainIdx++;

            if (surfChar[Dat.Terrain[terrainIdx] >> 2 & 0x1F] != 0)
                return 0.44999999f;

            return 0.1f;
        }

        /// <summary>
        /// The height of the terrain under a point, or the point's own height where there is none.
        /// </summary>
        public float GetZ(Vector3 point)
        {
            var cell = GetCell(point);

            if (cell == null)
                return point.Z;

            var walkable = cell.FindTerrainPoly(point);

            if (walkable == null)
                return point.Z;

            var adjZ = point.Z;

            if (Math.Abs(walkable.Plane.Normal.Z) > PhysicsGlobals.Epsilon)
                adjZ = (point.Dot2D(walkable.Plane.Normal) + walkable.Plane.D) / walkable.Plane.Normal.Z * -1;

            return adjZ;
        }

        /// <summary>
        /// The land cell under a point of this landblock.
        /// </summary>
        public LandCell GetCell(Vector3 point)
        {
            if (point.X < 0 || point.Y < 0 || point.X > 192 || point.Y > 192)
                return null;

            var cellX = (int)point.X / 24;
            var cellY = (int)point.Y / 24;

            var blockCellId = (Id & 0xFFFF0000) | (uint)(cellX * 8 + cellY) + 1;

            return (LandCell)World.GetLandCell(blockCellId);
        }

        /// <summary>
        /// The land cell of that id, or null when it belongs to another landblock.
        /// </summary>
        public LandCell GetLandCell(uint cellId)
        {
            var lcoord = LandDefs.GidToLcoord(cellId);

            if (lcoord == null)
                return null;

            var idx = ((int)lcoord.Value.Y & 7) + ((int)lcoord.Value.X & 7) * SideCellCount;

            return LandCells[idx].Id == cellId ? LandCells[idx] : null;
        }

        /// <summary>
        /// The indoor cell of that id, read from the dat when it is asked for the first time.
        /// </summary>
        public EnvCell GetEnvCell(uint blockCellId)
        {
            var cellId = blockCellId & 0xFFFF;

            if (envCells.TryGetValue(cellId, out var cell))
                return cell;

            lock (envCellLock)
            {
                if (envCells.TryGetValue(cellId, out cell))
                    return cell;

                cell = new EnvCell(World, this, World.Data.CellDat.ReadFromDat<DatLoader.FileTypes.EnvCell>(blockCellId));

                envCells.TryAdd(cellId, cell);

                envCellsLoading++;
                try
                {
                    cell.PostInit();

                    if (envCellsLoading == 1)
                        RecalcIncompleteStatics();
                }
                finally
                {
                    envCellsLoading--;
                }
            }

            return cell;
        }

        internal void AddIncompleteStatic(PhysicsObj obj)
        {
            (incompleteStatics ??= new List<PhysicsObj>()).Add(obj);
        }

        // A cell loads the ones that can be seen from it, and those place their objects before it knows its own neighbours.
        // So an object that reached for a cell that was not there looks again once all of them are. retail: CEnvCell::init_static_objects
        private void RecalcIncompleteStatics()
        {
            if (incompleteStatics == null)
                return;

            // looking for cells can load one, which adds to the list
            for (var i = 0; i < incompleteStatics.Count; i++)
                incompleteStatics[i].CalcCrossCellsStatic();

            incompleteStatics = null;
        }

        /// <summary>
        /// Every indoor cell of the landblock, loading the ones not yet loaded.
        /// </summary>
        public List<EnvCell> GetEnvCells()
        {
            if (allEnvCells != null)
                return allEnvCells;

            var cells = new List<EnvCell>();

            if (Info != null)
            {
                var cellId = Id & 0xFFFF0000 | 0x100;

                for (var i = 0; i < Info.NumCells; i++)
                {
                    var envCell = (EnvCell)World.GetLandCell(cellId++);

                    if (envCell == null)
                        break;

                    cells.Add(envCell);
                }
            }

            allEnvCells = cells;

            return allEnvCells;
        }

        /// <summary>
        /// The id of the indoor cell of this landblock that holds a point, or 0 when none does. Cells can overlap: it is the first
        /// one in the order of the ids. A host uses it to give a place in a dungeon the cell that it is in.
        /// </summary>
        public uint FindEnvCell(Vector3 point)
        {
            foreach (var cell in GetEnvCells())
            {
                if (cell.PointInCell(point))
                    return cell.Id;
            }

            return 0;
        }

        private void InitBuildings()
        {
            if (Info == null)
                return;

            foreach (var info in Info.Buildings)
            {
                var building = BuildingObj.MakeBuilding(World, info.ModelId, info.Portals, info.NumLeaves);

                if (building == null)
                    continue;

                // the cell is looked for with an adjusted copy; the building keeps the dat's frame
                var frame = info.Frame.ToWorldFrame();

                var position = new WorldPosition(Id, frame);
                LandDefs.AdjustToOutside(ref position);

                var cell = GetLandCell(position.Cell);

                if (cell == null)
                    continue;

                position.Frame = frame;

                building.SetInitialFrame(position.Frame);

                // the shell is the first part, and it stands where the building stands
                building.Position = position;
                building.PartArray.Parts[0].UseOwnerPosition();

                building.AddToCell(cell);

                Buildings.Add(building);
            }
        }

        private void InitStaticObjs()
        {
            if (Info == null)
                return;

            foreach (var info in Info.Objects)
            {
                var obj = PhysicsObj.MakeObject(World, info.Id, 0, false);

                if (obj == null)
                    continue;

                obj.DatObject = true;

                // the cell is looked for with an adjusted copy; the object keeps the dat's frame
                var frame = info.Frame.ToWorldFrame();

                var position = new WorldPosition(Id, frame);
                LandDefs.AdjustToOutside(ref position);

                var cell = GetLandCell(position.Cell);

                if (cell == null)
                {
                    obj.DestroyObject();
                    continue;
                }

                obj.AddObjToCell(cell, frame);

                StaticObjects.Add(obj);
                AddIfAnimated(obj);
            }

            foreach (var kvp in Info.RestrictionTables)
            {
                var lcoord = LandDefs.GidToLcoord(kvp.Key);

                if (lcoord == null)
                    continue;

                var idx = ((int)lcoord.Value.Y & 7) + ((int)lcoord.Value.X & 7) * SideCellCount;

                LandCells[idx].RestrictionObj = kvp.Value;
            }
        }

        private void GetLandScenes()
        {
            var region = World.Data.PortalDat.RegionDesc;

            var blockX = (Id >> 24) * 8;
            var blockY = (Id >> 16 & 0xFF) * 8;

            for (uint i = 0; i < Dat.Terrain.Count; i++)
            {
                var terrain = Dat.Terrain[(int)i];

                var terrainType = terrain >> 2 & 0x1F;
                var sceneType = terrain >> 11;

                // a terrain word that names what the region does not have gets no scenery
                var terrainTypes = region.TerrainInfo.TerrainTypes;

                if (terrainType >= terrainTypes.Count || sceneType >= terrainTypes[terrainType].SceneTypes.Count)
                    continue;

                var sceneInfo = terrainTypes[terrainType].SceneTypes[sceneType];

                if (sceneInfo >= (uint)region.SceneInfo.SceneTypes.Count)
                    continue;

                var scenes = region.SceneInfo.SceneTypes[(int)sceneInfo].Scenes;

                if (scenes.Count == 0)
                    continue;

                var cellX = i / LandDefs.VertexDim;
                var cellY = i % LandDefs.VertexDim;

                var globalCellX = (uint)(cellX + blockX);
                var globalCellY = (uint)(cellY + blockY);

                var cellMat = globalCellY * (712977289 * globalCellX + 1813693831) - 1109124029 * globalCellX + 2139937281;
                var offset = cellMat * 2.3283064e-10;
                var sceneIdx = (int)(scenes.Count * offset);

                if (sceneIdx >= scenes.Count)
                    sceneIdx = 0;

                var scene = World.Data.PortalDat.ReadFromDat<Scene>(scenes[sceneIdx]);

                var cellXMat = -1109124029 * globalCellX;
                var cellYMat = 1813693831 * globalCellY;
                cellMat = 1360117743 * globalCellX * globalCellY + 1888038839;

                for (uint j = 0; j < scene.Objects.Count; j++)
                {
                    var obj = scene.Objects[(int)j];

                    var noise = (uint)(cellXMat + cellYMat - cellMat * (23399 + j)) * 2.3283064e-10;

                    if (noise < obj.Freq && obj.WeenieObj == 0)
                    {
                        var position = ScenePlacement.Displace(obj, globalCellX, globalCellY, j);

                        var lx = cellX * LandDefs.CellLength + position.X;
                        var ly = cellY * LandDefs.CellLength + position.Y;
                        var loc = new Vector3(lx, ly, position.Z);

                        if (lx < 0 || ly < 0 || lx >= LandDefs.BlockLength || ly >= LandDefs.BlockLength || OnRoad(loc))
                            continue;

                        var pos = new WorldPosition(Id, WorldFrame.Identity);
                        pos.Frame.Origin = loc;

                        // the cell is looked for with an adjusted copy; the point stays as it was worked out
                        var cellId = Id;
                        var adjusted = loc;
                        LandDefs.AdjustToOutside(ref cellId, ref adjusted);

                        var cell = GetLandCell(cellId);

                        if (cell == null || cell.HasBuilding)
                            continue;

                        var walkable = cell.FindTerrainPoly(pos.Frame.Origin);

                        if (walkable == null)
                            continue;

                        if (!ScenePlacement.CheckSlope(obj, walkable.Plane.Normal.Z))
                            continue;

                        walkable.Plane.SetHeight(ref pos.Frame.Origin);

                        if (obj.Align != 0)
                            pos.Frame = ScenePlacement.ObjAlign(obj, walkable.Plane, pos.Frame.Origin);
                        else
                            pos.Frame = ScenePlacement.RotateObj(obj, globalCellX, globalCellY, j, pos.Frame.Origin);

                        var physicsObj = PhysicsObj.MakeObject(World, obj.ObjId, 0, false);

                        if (physicsObj == null)
                            continue;

                        physicsObj.DatObject = true;
                        physicsObj.SetInitialFrame(pos.Frame);

                        if (!physicsObj.ObjWithinBlock())
                        {
                            physicsObj.DestroyObject();
                            continue;
                        }

                        physicsObj.AddObjToCell(cell, pos.Frame);

                        // the size is set after the object is in its cells, so those were found at full size
                        var scale = ScenePlacement.ScaleObj(obj, globalCellX, globalCellY, j);
                        physicsObj.SetScaleStatic(scale);

                        Scenery.Add(physicsObj);
                        AddIfAnimated(physicsObj);
                    }
                }
            }
        }

        /// <summary>
        /// Whether a point of the landblock lies on a road.
        /// </summary>
        public bool OnRoad(Vector3 obj)
        {
            int x = (int)(obj.X / TileLength);
            int y = (int)(obj.Y / TileLength);

            float rMin = RoadWidth;
            float rMax = TileLength - RoadWidth;

            int x0 = x;
            int x1 = x0 + 1;
            int y0 = y;
            int y1 = y0 + 1;

            uint r0 = GetRoad(x0, y0);
            uint r1 = GetRoad(x0, y1);
            uint r2 = GetRoad(x1, y0);
            uint r3 = GetRoad(x1, y1);

            if (r0 == 0 && r1 == 0 && r2 == 0 && r3 == 0)
                return false;

            float dx = obj.X - x * TileLength;
            float dy = obj.Y - y * TileLength;

            if (r0 > 0)
            {
                if (r1 > 0)
                {
                    if (r2 > 0)
                    {
                        if (r3 > 0)
                            return true;
                        else
                            return (dx < rMin || dy < rMin);
                    }
                    else
                    {
                        if (r3 > 0)
                            return (dx < rMin || dy > rMax);
                        else
                            return (dx < rMin);
                    }
                }
                else
                {
                    if (r2 > 0)
                    {
                        if (r3 > 0)
                            return (dx > rMax || dy < rMin);
                        else
                            return (dy < rMin);
                    }
                    else
                    {
                        if (r3 > 0)
                            return (Math.Abs(dx - dy) < rMin);
                        else
                            return (dx + dy < rMin);
                    }
                }
            }
            else
            {
                if (r1 > 0)
                {
                    if (r2 > 0)
                    {
                        if (r3 > 0)
                            return (dx > rMax || dy > rMax);
                        else
                            return (Math.Abs(dx + dy - TileLength) < rMin);
                    }
                    else
                    {
                        if (r3 > 0)
                            return (dy > rMax);
                        else
                            return (TileLength + dx - dy < rMin);
                    }
                }
                else
                {
                    if (r2 > 0)
                    {
                        if (r3 > 0)
                            return (dx > rMax);
                        else
                            return (TileLength - dx + dy < rMin);
                    }
                    else
                    {
                        if (r3 > 0)
                            return (TileLength * 2f - dx - dy < rMin);
                        else
                            return false;
                    }
                }
            }
        }

        private uint GetRoad(int x, int y)
        {
            return (uint)(Dat.Terrain[x * 9 + y] & 3);
        }

        public bool AddServerObject(PhysicsObj obj)
        {
            if (ServerObjects.Contains(obj))
                return false;

            ServerObjects.Add(obj);
            return true;
        }

        public bool RemoveServerObject(PhysicsObj obj)
        {
            return ServerObjects.Remove(obj);
        }

        /// <summary>
        /// Puts the objects in the order in which they are to be sent to a client.
        /// </summary>
        public void SortObjects()
        {
            ServerObjects = ServerObjects.OrderBy(obj => obj.Order).ToList();
        }

        public List<Landblock> Adjacents => adjacents;

        public void SetAdjacents(IEnumerable<Landblock> landblocks)
        {
            if (adjacents == null)
                adjacents = new List<Landblock>();
            else
                adjacents.Clear();

            adjacents.AddRange(landblocks);
        }

        public List<PhysicsObj> GetServerObjects(bool includeAdjacents)
        {
            var results = new List<PhysicsObj>(ServerObjects);

            if (includeAdjacents)
            {
                foreach (var adjacent in adjacents)
                    results.AddRange(adjacent.ServerObjects);
            }

            return results;
        }

        /// <summary>
        /// Takes the landblock out of the world, when it is unloaded. It is not used again after that.<para />
        /// The objects that reach into its cells forget those cells (retail: CLandBlock::release_objs). Its own static objects and buildings
        /// leave the world, and with it the cells of the landblocks around (CLandBlock::Destroy, CEnvCell::Destroy): there they would hold on
        /// to this landblock, and the one that comes back would add them a second time. It also lets go of its neighbours, which retail does not keep.
        /// </summary>
        public void ReleaseShadowObjs()
        {
            foreach (var cell in LandCells)
                cell.ReleaseShadowObjs();

            foreach (var cell in envCells.Values)
                cell.ReleaseShadowObjs();

            DestroyStaticObjects(StaticObjects);
            DestroyStaticObjects(Scenery);

            foreach (var cell in envCells.Values)
                DestroyStaticObjects(cell.StaticObjects);

            foreach (var building in Buildings)
                building.Remove();

            Buildings.Clear();

            adjacents?.Clear();
        }

        // retail: CLandBlock::destroy_static_objects
        private static void DestroyStaticObjects(List<PhysicsObj> objects)
        {
            if (objects == null)
                return;

            foreach (var obj in objects)
                obj.LeaveWorld();

            objects.Clear();
        }

        /// <summary>
        /// Whether the landblock has indoor cells and no buildings.
        /// </summary>
        public bool HasDungeon => Info != null && Info.NumCells > 0 && Info.Buildings != null && Info.Buildings.Count == 0;

        /// <summary>
        /// Whether the landblock is a dungeon: flat land at height 0 that only holds indoor cells.
        /// </summary>
        public bool IsDungeon
        {
            get
            {
                if (isDungeon == null)
                    isDungeon = CalcIsDungeon();

                return isDungeon.Value;
            }
        }

        private bool CalcIsDungeon()
        {
            if (BlockCoord.X < 64 && BlockCoord.Y > 1976)
                return false;

            foreach (var height in Dat.Height)
            {
                if (height != 0)
                    return false;
            }

            return HasDungeon;
        }

        public override string ToString()
        {
            return $"{Id:X8}";
        }
    }
}
