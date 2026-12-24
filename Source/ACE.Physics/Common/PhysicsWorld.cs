using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

using ACE.DatLoader.Entity;
using ACE.DatLoader.FileTypes;

namespace ACE.Physics.Common
{
    /// <summary>
    /// One world of physics: its landblocks, its objects and its clock.
    /// A server has one. A client has one for each session. The geometry from the dat files is shared between them.
    /// </summary>
    public class PhysicsWorld
    {
        private readonly ConcurrentDictionary<uint, Landblock> landblocks = new ConcurrentDictionary<uint, Landblock>();
        private readonly ConcurrentDictionary<uint, PhysicsObj> objects = new ConcurrentDictionary<uint, PhysicsObj>();
        private readonly Lock landblockLock = new Lock();

        private double lastUpdate;

        public PhysicsWorld(PhysicsData data, PhysicsRole role = PhysicsRole.Server)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Role = role;
        }

        public PhysicsRole Role { get; }

        /// <summary>
        /// Whether the world is a server's: it keeps for every object who sees it and what it sees (<see cref="ObjectMaint"/>).
        /// </summary>
        public bool IsServer => Role == PhysicsRole.Server;

        /// <summary>
        /// In a client's world, the object of the client's own character. Objects far from it rest.
        /// </summary>
        public PhysicsObj PlayerObject { get; set; }

        public PhysicsData Data { get; }

        /// <summary>
        /// The time of the world, in seconds. The host moves it forward.
        /// </summary>
        public double CurrentTime { get; set; }

        /// <summary>
        /// The time of the world at which <see cref="UpdateObjects"/> last moved the objects on.
        /// A host that needs the places before a step asks this whether the next call will step.
        /// </summary>
        public double LastUpdate => lastUpdate;

        /// <summary>
        /// Whether landblocks grow their scenery: the trees and rocks that the terrain places.
        /// </summary>
        public bool UseSceneFiles { get; set; } = true;

        /// <summary>
        /// Whether every object keeps the places of its parts up to date.
        /// A host that draws needs that. Without it only the objects with a collision tree do, which is all that collisions need.
        /// </summary>
        public bool UpdateAllParts { get; set; }

        /// <summary>
        /// Told of what an animation frame or a script asks for and the physics does not do: a sound, a particle effect, a light,
        /// a fade. For a frame it is called at the end of the update that played the frame, once for each such request and in the
        /// frame's order. For a script, when the hook is due.<para />
        /// Null when nothing is drawn or heard, as on a server. A client's world plays scripts only for objects made while it is set.
        /// </summary>
        public Action<PhysicsObj, AnimationHook> AnimationHookSink { get; set; }

        /// <summary>
        /// Whether an object that is not known yet becomes visible only within <see cref="InitialClampDist"/>.
        /// </summary>
        public bool InitialClamp { get; set; } = true;

        /// <summary>
        /// The distance of <see cref="InitialClamp"/>, in metres on the ground.
        /// </summary>
        public float InitialClampDist
        {
            get => initialClampDist;
            set
            {
                initialClampDist = value;
                InitialClampDistSq = value * value;
            }
        }

        public float InitialClampDistSq { get; private set; } = 112.5f * 112.5f;

        private float initialClampDist = 112.5f;

        // One lock for the tables of every object: two objects' tables are kept as each other's inverse. A thread that holds it may take it again.
        internal readonly ReaderWriterLockSlim VisibilityLock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);

        /// <summary>
        /// Gives the landblock of an id that the world does not hold. Set by a host that keeps the landblocks itself:
        /// it makes them with <see cref="CreateLandblock"/> and answers from its own table.
        /// Left unset, the world loads and keeps the landblocks that are asked for.<para />
        /// Such a host calls <see cref="Landblock.ReleaseShadowObjs"/> on a landblock that it drops, and names the neighbours of the ones around it
        /// again (<see cref="Landblock.SetAdjacents"/>): otherwise the landblock stays in memory.
        /// </summary>
        public Func<uint, Landblock> LandblockSource { get; set; }

        /// <summary>
        /// Gives the landblock of an id when the host holds it, and null when it does not. It must not load one.
        /// Set by a client's host that keeps the landblocks itself (<see cref="LandblockSource"/>): the box of an object then enters
        /// the cells of the landblocks around its own that are held. Left unset by such a host, it keeps to its own landblock.
        /// </summary>
        public Func<uint, Landblock> HeldLandblockSource { get; set; }

        public int LandblockCount => landblocks.Count;

        public int ObjectCount => objects.Count;

        /// <summary>
        /// A client's frame: moves every object of the world on to the time of the world, when a thirtieth of a second has passed since
        /// the last time. A client calls this and not <see cref="PhysicsObj.UpdateObject"/> frame by frame: the physics is made for steps
        /// of that length, and with steps half as long an object at the top of a jump stays there.
        /// </summary>
        /// <returns>Whether the objects were updated.</returns>
        public bool UpdateObjects()
        {
            // retail: CPhysics::UseTime
            var quantum = CurrentTime - lastUpdate;

            if (quantum < 0.0)
            {
                lastUpdate = CurrentTime;
                return false;
            }

            if (quantum < PhysicsGlobals.MinQuantum)
                return false;

            foreach (var entry in objects)
                entry.Value.UpdateObject();

            lastUpdate = CurrentTime;

            return true;
        }

        /// <summary>
        /// Makes the landblock of an id from the dat files without keeping it. The caller owns it,
        /// and calls <see cref="Landblock.PostInit"/> once <see cref="LandblockSource"/> can find it.
        /// </summary>
        public Landblock CreateLandblock(uint blockCellId)
        {
            return new Landblock(this, Data.CellDat.ReadFromDat<CellLandblock>(blockCellId | 0xFFFF));
        }

        /// <param name="blockCellId">The id of the landblock, or of any cell in it.</param>
        public Landblock GetLandblock(uint blockCellId)
        {
            var landblockId = blockCellId | 0xFFFF;

            if (LandblockSource != null)
                return LandblockSource(landblockId);

            if (landblocks.TryGetValue(landblockId, out var landblock))
                return landblock;

            lock (landblockLock)
            {
                if (landblocks.TryGetValue(landblockId, out landblock))
                    return landblock;

                landblock = CreateLandblock(landblockId);

                landblocks.TryAdd(landblockId, landblock);
                landblock.PostInit();

                return landblock;
            }
        }

        /// <summary>
        /// The landblock of an id when it is held already. Nothing is loaded.
        /// </summary>
        /// <param name="blockCellId">The id of the landblock, or of any cell in it.</param>
        public Landblock FindLandblock(uint blockCellId)
        {
            var landblockId = blockCellId | 0xFFFF;

            if (LandblockSource != null)
                return HeldLandblockSource?.Invoke(landblockId);

            landblocks.TryGetValue(landblockId, out var landblock);

            return landblock;
        }

        /// <summary>
        /// Drops a landblock that the world loaded itself. The host names the neighbours of the ones around it again.
        /// </summary>
        public bool UnloadLandblock(uint blockCellId)
        {
            // the lock: not while the landblock is still being filled
            lock (landblockLock)
            {
                if (!landblocks.TryRemove(blockCellId | 0xFFFF, out var landblock))
                    return false;

                landblock.ReleaseShadowObjs();

                return true;
            }
        }

        /// <summary>
        /// The cell of an id: a land cell, or an indoor cell, which is read from the dat when it is asked for the first time.
        /// </summary>
        public ObjCell GetLandCell(uint blockCellId)
        {
            var landblock = GetLandblock(blockCellId);

            if (landblock == null)
                return null;

            if ((blockCellId & 0xFFFF) >= 0x100)
                return landblock.GetEnvCell(blockCellId);

            var lcoord = LandDefs.GidToLcoord(blockCellId, false);

            if (lcoord == null)
                return null;

            return landblock.LandCells[((int)lcoord.Value.Y % 8) + ((int)lcoord.Value.X % 8) * Landblock.SideCellCount];
        }

        /// <summary>
        /// Makes an object findable by its id. An object with the same id is replaced.
        /// </summary>
        public void AddObject(PhysicsObj obj)
        {
            if (obj != null)
                objects[obj.Id] = obj;
        }

        public void RemoveObject(PhysicsObj obj)
        {
            if (obj != null)
                objects.TryRemove(obj.Id, out _);
        }

        public PhysicsObj GetObject(uint objectId)
        {
            objects.TryGetValue(objectId, out var obj);
            return obj;
        }

        /// <summary>
        /// The objects that can be found by their id, as they are at the time of the call. The answer is a copy.
        /// </summary>
        public ICollection<PhysicsObj> GetObjects()
        {
            return objects.Values;
        }
    }
}
