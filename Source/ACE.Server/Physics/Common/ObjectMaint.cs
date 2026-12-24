using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using ACE.Entity.Enum;
using ACE.Server.Physics.Managers;
using ACE.Server.WorldObjects;

namespace ACE.Server.Physics.Common
{
    [Flags]
    public enum DoorUpdate
    {
        None = 0,
        Motion = (int)VisibilityUpdate.Motion,
        Physics = (int)VisibilityUpdate.Physics
    }

    [Flags]
    public enum VisibilityUpdate
    {
        None = 0,
        Motion = 1,
        Physics = 2,
        Position = 4
    }

    public enum VisibilityTransition
    {
        None,
        NewlyKnown,
        Resumed
    }

    /// <summary>
    /// Player visibility tracking
    /// Keeps track of which objects are currently known / visible to a player
    /// </summary>
    public class ObjectMaint
    {
        /// <summary>
        /// The client automatically removes known objects if they remain outside visibility for this amount of time
        /// </summary>
        public const float DestructionTime = 25.0f;

        private static readonly ReaderWriterLockSlim rwLock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);

        /// <summary>
        /// The tables below are not created until something is added to them: most objects, such as everything in a pack, never use one.<para />
        /// These two stand in for a table that has not been created, so that reads, Remove and Clear need no null test.
        /// NOTHING MAY EVER BE ADDED TO THEM: every add goes through the table's own field (knownObjects ??= ...).
        /// </summary>
        private static readonly Dictionary<uint, PhysicsObj> EmptyObjects = new Dictionary<uint, PhysicsObj>();
        private static readonly Dictionary<PhysicsObj, double> EmptyQueue = new Dictionary<PhysicsObj, double>();

        /// <summary>
        /// The owner of this ObjectMaint instance
        /// This is who we are tracking object visibility for, ie. a Player
        /// </summary>
        public PhysicsObj PhysicsObj { get; }

        /// <summary>
        /// This list of objects that are known to a player
        /// </summary>
        /// <remarks>
        /// 
        /// - When an object enters PVS / VisibleCell range of a player,
        /// it is added to this list, and the VisibleObject list
        /// 
        /// - When an object exits PVS / VisibleCell range of a player,
        /// it is removed from the VisibleObject list, and added to the destruction queue.
        /// if it remains outside PVS for DestructionTime, the client automatically culls the object,
        /// and it is removed from this list of known objects.
        ///
        /// - This is only maintained for players.
        /// </remarks>
        private Dictionary<uint, PhysicsObj> KnownObjects => knownObjects ?? EmptyObjects;
        private Dictionary<uint, PhysicsObj> knownObjects;

        /// <summary>
        /// This list of objects that are currently within PVS / VisibleCell range
        /// only maintained for players
        /// </summary>
        private Dictionary<uint, PhysicsObj> VisibleObjects => visibleObjects ?? EmptyObjects;
        private Dictionary<uint, PhysicsObj> visibleObjects;

        /// <summary>
        /// Objects that were previously visible to the client,
        /// but have been outside the PVS for less than 25 seconds
        /// only maintained for players
        /// </summary>
        private Dictionary<PhysicsObj, double> DestructionQueue => destructionQueue ?? EmptyQueue;
        private Dictionary<PhysicsObj, double> destructionQueue;

        // Only allocated for observers who actually missed an update.
        private Dictionary<PhysicsObj, VisibilityUpdate> pendingUpdates;

        /// <summary>
        /// A list of players that currently know about this object
        /// This is maintained for all server-spawned WorldObjects, and is used for broadcasting
        /// </summary>
        private Dictionary<uint, PhysicsObj> KnownPlayers => knownPlayers ?? EmptyObjects;
        private Dictionary<uint, PhysicsObj> knownPlayers;

        /// <summary>
        /// For monster and CombatPet FindNextTarget
        /// - for monsters, contains players and combat pets
        /// - for combat pets, contains monsters
        /// </summary>
        private Dictionary<uint, PhysicsObj> VisibleTargets => visibleTargets ?? EmptyObjects;
        private Dictionary<uint, PhysicsObj> visibleTargets;

        /// <summary>
        /// Copies of KnownPlayers' values and of VisibleTargets' keys, so that GetKnownPlayersValues, GetKnownPlayersValuesAsPlayer
        /// and VisibleTargetsContainsKey don't take rwLock: every broadcast and every monster target check calls one of those,
        /// and they used to queue behind every writer on the server.<para />
        /// Every change to a table sets its copy to null, under the write lock. The next reader rebuilds it under the read lock,
        /// where no writer can run, and later readers use it without a lock.
        /// </summary>
        private volatile PhysicsObj[] knownPlayersSnapshot;
        private volatile uint[] visibleTargetIdsSnapshot;
        private volatile PhysicsObj[] visibleTargetValuesSnapshot;

        internal ReadOnlySpan<PhysicsObj> KnownPlayerSnapshot => GetKnownPlayersSnapshot();

        private PhysicsObj[] GetKnownPlayersSnapshot()
        {
            var snapshot = knownPlayersSnapshot;

            if (snapshot != null)
                return snapshot;

            rwLock.EnterReadLock();
            try
            {
                snapshot = KnownPlayers.Count == 0 ? Array.Empty<PhysicsObj>() : KnownPlayers.Values.ToArray();
                knownPlayersSnapshot = snapshot;
                return snapshot;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        private PhysicsObj[] GetVisibleTargetValuesSnapshot()
        {
            var snapshot = visibleTargetValuesSnapshot;

            if (snapshot != null)
                return snapshot;

            rwLock.EnterReadLock();
            try
            {
                snapshot = VisibleTargets.Count == 0 ? Array.Empty<PhysicsObj>() : VisibleTargets.Values.ToArray();
                visibleTargetValuesSnapshot = snapshot;
                return snapshot;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        private uint[] GetVisibleTargetIdsSnapshot()
        {
            var snapshot = visibleTargetIdsSnapshot;

            if (snapshot != null)
                return snapshot;

            rwLock.EnterReadLock();
            try
            {
                snapshot = VisibleTargets.Count == 0 ? Array.Empty<uint>() : VisibleTargets.Keys.ToArray();
                visibleTargetIdsSnapshot = snapshot;
                return snapshot;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Handles monsters targeting things they would not normally target
        /// - For faction mobs, retaliate against same-faction players and combat pets
        /// - For regular monsters, retaliate against faction mobs
        /// - For regular monsters that do *not* have a FoeType, retaliate against monsters that are foes with this creature
        /// </summary>
        private Dictionary<uint, PhysicsObj> RetaliateTargets => retaliateTargets ?? EmptyObjects;
        private Dictionary<uint, PhysicsObj> retaliateTargets;

        // Client structures -
        // When client unloads a cell/landblock, but still knows about objects in those cells?
        //public Dictionary<uint, LostCell> LostCellTable;
        //public List<PhysicsObj> NullObjectTable;
        //public Dictionary<uint, WeenieObject> WeenieObjectTable;
        //public List<WeenieObject> NullWeenieObjectTable;

        public ObjectMaint() { }

        public ObjectMaint(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }


        public PhysicsObj GetKnownObject(uint objectGuid)
        {
            rwLock.EnterReadLock();
            try
            {
                KnownObjects.TryGetValue(objectGuid, out var obj);
                return obj;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public int GetKnownObjectsCount()
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public bool KnownObjectsContainsKey(uint guid)
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.ContainsKey(guid);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public bool KnownObjectsContainsValue(PhysicsObj value)
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.Values.Contains(value);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<KeyValuePair<uint, PhysicsObj>> GetKnownObjectsWhere(Func<KeyValuePair<uint, PhysicsObj>, bool> predicate)
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.Where(predicate).ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<PhysicsObj> GetKnownObjectsValues()
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.Values.ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<PhysicsObj> GetKnownObjectsValuesWhere(Func<PhysicsObj, bool> predicate)
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.Values.Where(predicate).ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds an object to the list of known objects
        /// only maintained for players
        /// </summary>
        /// <returns>true if previously an unknown object</returns>
        public bool AddKnownObject(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (KnownObjects.ContainsKey(obj.ID))
                    return false;

                (knownObjects ??= new Dictionary<uint, PhysicsObj>()).TryAdd(obj.ID, obj);

                // maintain KnownPlayers for both parties
                if (obj.IsPlayer)
                    AddKnownPlayer(obj);

                obj.ObjMaint.AddKnownPlayer(PhysicsObj);

                return true;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public bool RemoveKnownObject(PhysicsObj obj, bool inversePlayer = true)
        {
            rwLock.EnterWriteLock();
            try
            {
                InvalidateVisibleRoute(obj.ID);
                var result = KnownObjects.Remove(obj.ID, out _);
                pendingUpdates?.Remove(obj);

                if (inversePlayer && PhysicsObj.IsPlayer)
                    obj.ObjMaint.RemoveKnownPlayer(PhysicsObj);

                return result;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }


        public int GetVisibleObjectsCount()
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleObjects.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public bool VisibleObjectsContainsKey(uint key)
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleObjects.ContainsKey(key);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<KeyValuePair<uint, PhysicsObj>> GetVisibleObjectsWhere(Func<KeyValuePair<uint, PhysicsObj>, bool> predicate)
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleObjects.Where(predicate).ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<PhysicsObj> GetVisibleObjectsValues()
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleObjects.Values.ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        [ThreadStatic]
        private static HashSet<PhysicsObj> exceptObjects;

        /// <summary>
        /// The visible objects that are not in objs, as GetVisibleObjectsValues().Except(objs).ToList() gives them,
        /// without the copy of the values and with a set that each thread keeps
        /// </summary>
        public List<PhysicsObj> GetVisibleObjectsValuesExcept(List<PhysicsObj> objs)
        {
            var set = exceptObjects ?? new HashSet<PhysicsObj>();
            exceptObjects = null;

            rwLock.EnterReadLock();
            try
            {
                foreach (var obj in objs)
                    set.Add(obj);

                var results = new List<PhysicsObj>();

                foreach (var obj in VisibleObjects.Values)
                {
                    if (set.Add(obj))
                        results.Add(obj);
                }

                return results;
            }
            finally
            {
                rwLock.ExitReadLock();

                set.Clear();
                exceptObjects = set;
            }
        }

        public List<PhysicsObj> GetVisibleObjectsValuesWhere(Func<PhysicsObj, bool> predicate)
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleObjects.Values.Where(predicate).ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<Creature> GetVisibleObjectsValuesOfTypeCreature()
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleObjects.Values.Select(v => v.WeenieObj.WorldObject).OfType<Creature>().ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Returns a list of objects that are currently visible from a cell
        /// </summary>
        public List<PhysicsObj> GetVisibleObjects(ObjCell cell, VisibleObjectType type = VisibleObjectType.All)
        {
            rwLock.EnterReadLock();
            try
            {
                if (PhysicsObj.CurLandblock == null || cell == null)
                    return new List<PhysicsObj>();

                // use PVS / VisibleCells for EnvCells not seen outside
                // (mostly dungeons, also some large indoor areas ie. caves)
                if (cell is EnvCell envCell)
                    return GetVisibleObjects(envCell, type);

                // use current landblock + adjacents for outdoors,
                // and envcells seen from outside (all buildings)
                var visibleObjs = PhysicsObj.CurLandblock.GetServerObjects(true);

                return ApplyFilter(visibleObjs, type).Where(i => i.ID != PhysicsObj.ID && (!(i.CurCell is EnvCell indoors) || indoors.SeenOutside)).ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Returns a list of objects that are currently visible from a dungeon cell
        /// </summary>
        private List<PhysicsObj> GetVisibleObjects(EnvCell cell, VisibleObjectType type)
        {
            // Every object of the cell and of the cells it sees goes into this list before the filter, and the list
            // goes nowhere else. Each thread keeps one. It is taken while in use, so a nested call makes its own.
            var visibleObjs = cellObjects ?? new List<PhysicsObj>();
            cellObjects = null;

            try
            {
                // add objects from current cell
                cell.AddObjectListTo(visibleObjs);

                // add objects from visible cells
                foreach (var envCell in cell.VisibleCells.Values)
                {
                    if (envCell != null)
                        envCell.AddObjectListTo(visibleObjs);
                }

                // if SeenOutside, add objects from outdoor landblock
                if (cell.SeenOutside)
                {
                    var outsideObjs = PhysicsObj.CurLandblock.GetServerObjects(true).Where(i => !(i.CurCell is EnvCell indoors) || indoors.SeenOutside);

                    visibleObjs.AddRange(outsideObjs);
                }

                // The filter's results, each once and in their order, as Where(...).Distinct().ToList() gave them.
                // The set that tells what was seen is one that each thread keeps, taken while in use.
                var seen = seenObjects ?? new HashSet<PhysicsObj>();
                seenObjects = null;

                try
                {
                    var results = new List<PhysicsObj>();

                    foreach (var obj in ApplyFilter(visibleObjs, type))
                    {
                        if (!obj.DatObject && obj.ID != PhysicsObj.ID && seen.Add(obj))
                            results.Add(obj);
                    }

                    return results;
                }
                finally
                {
                    seen.Clear();
                    seenObjects = seen;
                }
            }
            finally
            {
                visibleObjs.Clear();
                cellObjects = visibleObjs;
            }
        }

        [ThreadStatic]
        private static List<PhysicsObj> cellObjects;

        [ThreadStatic]
        private static HashSet<PhysicsObj> seenObjects;

        public enum VisibleObjectType
        {
            All,
            Players,
            AttackTargets
        };

        private IEnumerable<PhysicsObj> ApplyFilter(List<PhysicsObj> objs, VisibleObjectType type)
        {
            IEnumerable<PhysicsObj> results = objs;

            if (type == VisibleObjectType.Players)
            {
                results = objs.Where(i => i.IsPlayer);
            }
            else if (type == VisibleObjectType.AttackTargets)
            {
                if (PhysicsObj.WeenieObj.IsCombatPet)
                    results = objs.Where(i => i.WeenieObj.IsMonster && i.WeenieObj.PlayerKillerStatus != PlayerKillerStatus.PK);    // combat pets cannot attack pk-only creatures (ie. faction banners)
                else if (PhysicsObj.WeenieObj.IsFactionMob)
                    results = objs.Where(i => i.IsPlayer || i.WeenieObj.IsCombatPet || i.WeenieObj.IsMonster && !i.WeenieObj.SameFaction(PhysicsObj));
                else
                {
                    // adding faction mobs here, even though they are retaliate-only, for inverse visible targets
                    results = objs.Where(i => i.IsPlayer || i.WeenieObj.IsCombatPet && PhysicsObj.WeenieObj.PlayerKillerStatus != PlayerKillerStatus.PK || i.WeenieObj.IsFactionMob || i.WeenieObj.PotentialFoe(PhysicsObj));
                }
            }
            return results;
        }

        public static bool InitialClamp = true;

        public static float InitialClamp_Dist = 112.5f;
        public static float InitialClamp_DistSq = InitialClamp_Dist * InitialClamp_Dist;

        private bool OutsideInitialClamp(PhysicsObj obj) =>
            InitialClamp && PhysicsObj.Position.Distance2DSquared(obj.Position) > InitialClamp_DistSq;

        /// <summary>
        /// Adds an object to the list of visible objects
        /// only maintained for players
        /// </summary>
        /// <returns>TRUE if object was previously not visible, and added to the visible list</returns>
        public bool AddVisibleObject(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (VisibleObjects.ContainsKey(obj.ID))
                    return false;

                if (!KnownObjects.ContainsKey(obj.ID) && OutsideInitialClamp(obj))
                    return false;

                //Console.WriteLine($"{PhysicsObj.Name}.AddVisibleObject({obj.Name})");
                (visibleObjects ??= new Dictionary<uint, PhysicsObj>()).TryAdd(obj.ID, obj);

                if (obj.WeenieObj.IsMonster)
                    obj.ObjMaint.AddVisibleTarget(PhysicsObj, false);

                return true;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Returns the door channels to send now. Pass None on visibility resume.
        /// A hidden observer retains only the channels missed for this instance.
        /// </summary>
        public DoorUpdate RouteDoorUpdate(PhysicsObj door, DoorUpdate update) =>
            (DoorUpdate)RouteVisibilityUpdate(door, (VisibilityUpdate)update, out _, out _);

        // Cache only confirmed live instances after draining pending channels.
        // Writers invalidate before removing either membership. Slot collisions
        // cause another locked lookup, never a hit for a replacement instance.
        private const int VisibleRouteSlots = 64;
        private volatile PhysicsObj[] visibleRoutes;

        private void InvalidateVisibleRoute(uint id)
        {
            var routes = visibleRoutes;
            if (routes != null)
                Volatile.Write(ref routes[id % VisibleRouteSlots], null);
        }

        /// <summary>
        /// Coalesce missed channels for this retained instance. A newer live update can
        /// drain them before the resume callback. Never enqueue network data under this lock.
        /// </summary>
        public VisibilityUpdate RouteVisibilityUpdate(PhysicsObj subject, VisibilityUpdate update, out bool deferred, out VisibilityUpdate missed)
        {
            var routes = visibleRoutes;
            if (update != VisibilityUpdate.None && routes != null &&
                ReferenceEquals(Volatile.Read(ref routes[subject.ID % VisibleRouteSlots]), subject))
            {
                deferred = false;
                missed = VisibilityUpdate.None;
                return update;
            }

            return RouteVisibilityUpdateLocked(subject, update, out deferred, out missed);
        }

        private VisibilityUpdate RouteVisibilityUpdateLocked(PhysicsObj subject, VisibilityUpdate update, out bool deferred, out VisibilityUpdate missed)
        {
            deferred = false;
            missed = VisibilityUpdate.None;
            rwLock.EnterWriteLock();
            try
            {
                if (!KnownObjects.TryGetValue(subject.ID, out var known) || !ReferenceEquals(known, subject))
                    return VisibilityUpdate.None;

                if (VisibleObjects.TryGetValue(subject.ID, out var visible) && ReferenceEquals(visible, subject))
                {
                    pendingUpdates?.Remove(subject, out missed);
                    var routes = visibleRoutes ??= new PhysicsObj[VisibleRouteSlots];
                    Volatile.Write(ref routes[subject.ID % VisibleRouteSlots], subject);
                    return missed | update;
                }

                if (update != VisibilityUpdate.None && DestructionQueue.TryGetValue(subject, out var until)
                    && until > PhysicsTimer.CurrentTime)
                {
                    deferred = true;
                    pendingUpdates ??= new Dictionary<PhysicsObj, VisibilityUpdate>();
                    pendingUpdates.TryGetValue(subject, out var pending);
                    pendingUpdates[subject] = pending | update;
                }
                return VisibilityUpdate.None;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public VisibilityTransition TrackVisibleObject(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                return TrackVisibleObjectLocked(obj, PhysicsTimer.CurrentTime);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        // Called with the observer's write lock held for both directions of cell entry.
        private VisibilityTransition TrackVisibleObjectLocked(PhysicsObj obj, double now)
        {
            if (VisibleObjects.TryGetValue(obj.ID, out var visible) && ReferenceEquals(visible, obj))
                return VisibilityTransition.None;

            if (KnownObjects.TryGetValue(obj.ID, out var known))
            {
                // PhysicsObj equality uses the GUID. A new instance cannot resume the old one.
                if (!ReferenceEquals(known, obj))
                    RemoveObject(known);
                else if (DestructionQueue.TryGetValue(obj, out var deadline) && deadline <= now)
                {
                    // A moving subject can return before the observer's next expiration sweep.
                    // Keep its reverse link if we are about to immediately readmit it.
                    var outOfRange = OutsideInitialClamp(obj);
                    RemoveObject(obj, inverse: outOfRange);
                    if (outOfRange)
                        return VisibilityTransition.None;
                }
            }

            if (!AddVisibleObject(obj))
                return VisibilityTransition.None;

            DestructionQueue.Remove(obj);
            return AddKnownObject(obj) ? VisibilityTransition.NewlyKnown : VisibilityTransition.Resumed;
        }

        public List<PhysicsObj> AddVisibleObjects(ICollection<PhysicsObj> objs) =>
            AddVisibleObjects(objs, out _);

        public List<PhysicsObj> AddVisibleObjects(ICollection<PhysicsObj> objs, out IReadOnlyList<PhysicsObj> resumed)
        {
            rwLock.EnterWriteLock();
            try
            {
                var now = PhysicsTimer.CurrentTime;
                var create = new List<PhysicsObj>();
                List<PhysicsObj> returning = null;
                foreach (var obj in objs)
                {
                    switch (TrackVisibleObjectLocked(obj, now))
                    {
                        case VisibilityTransition.None:
                            // A bulk cell scan cancels pending removal for every
                            // listed object, including one already present in view.
                            RemoveObjectToBeDestroyed(obj);
                            break;
                        case VisibilityTransition.NewlyKnown:
                            create.Add(obj);
                            break;
                        case VisibilityTransition.Resumed:
                            (returning ??= new List<PhysicsObj>()).Add(obj);
                            break;
                    }
                }
                resumed = returning == null ? Array.Empty<PhysicsObj>() : returning;
                return create;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Removes an object from the visible objects list
        /// only run for players
        /// and also removes the player from the object's visible targets list
        /// </summary>
        public bool RemoveVisibleObject(PhysicsObj obj, bool inverseTarget = true)
        {
            rwLock.EnterWriteLock();
            try
            {
                InvalidateVisibleRoute(obj.ID);
                var removed = VisibleObjects.Remove(obj.ID, out _);

                if (inverseTarget)
                    obj.ObjMaint.RemoveVisibleTarget(PhysicsObj);

                return removed;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }


        public int GetDestructionQueueCount()
        {
            rwLock.EnterReadLock();
            try
            {
                return DestructionQueue.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public Dictionary<PhysicsObj, double> GetDestructionQueueCopy()
        {
            rwLock.EnterReadLock();
            try
            {
                var result = new Dictionary<PhysicsObj, double>();

                foreach (var kvp in DestructionQueue)
                    result[kvp.Key] = kvp.Value;

                return result;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds an object to the destruction queue
        /// Called when an object exits the PVS range
        /// only maintained for players
        /// </summary>
        public bool AddObjectToBeDestroyed(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                RemoveVisibleObject(obj);

                if (DestructionQueue.ContainsKey(obj))
                    return false;

                (destructionQueue ??= new Dictionary<PhysicsObj, double>()).TryAdd(obj, PhysicsTimer.CurrentTime + DestructionTime);

                return true;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Adds a list of objects to the destruction queue
        /// only maintained for players
        /// </summary>
        public List<PhysicsObj> AddObjectsToBeDestroyed(List<PhysicsObj> objs)
        {
            rwLock.EnterWriteLock();
            try
            {
                var queued = new List<PhysicsObj>();
                foreach (var obj in objs)
                {
                    if (AddObjectToBeDestroyed(obj))
                        queued.Add(obj);
                }

                return queued;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Removes an object from the destruction queue if it has been invisible for less than 25s
        /// this is only used for players
        /// </summary>
        public bool RemoveObjectToBeDestroyed(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                double time = -1;
                DestructionQueue.TryGetValue(obj, out time);
                if (time != -1 && time > PhysicsTimer.CurrentTime)
                {
                    DestructionQueue.Remove(obj, out _);
                    return true;
                }

                return false;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Removes any objects that have been in the destruction queue for more than 25s
        /// this is only used for players
        /// </summary>
        public List<PhysicsObj> DestroyObjects()
        {
            rwLock.EnterWriteLock();
            try
            {
                // find the list of objects that have been in the destruction queue > 25s
                var expiredObjs = DestructionQueue.Where(kvp => kvp.Value <= PhysicsTimer.CurrentTime)
                    .Select(kvp => kvp.Key).ToList();

                // remove expired objects from all lists
                foreach (var expiredObj in expiredObjs)
                    RemoveObject(expiredObj);

                return expiredObjs;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Removes an object after it has expired from the destruction queue, or it has been destroyed
        /// </summary>
        public void RemoveObject(PhysicsObj obj, bool inverse = true)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (obj == null) return;

                RemoveKnownObject(obj, inverse);
                RemoveVisibleObject(obj, inverse);
                DestructionQueue.Remove(obj, out _);

                if (obj.IsPlayer)
                    RemoveKnownPlayer(obj);

                RemoveVisibleTarget(obj);
                RemoveRetaliateTarget(obj);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }


        public int GetKnownPlayersCount()
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownPlayers.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<KeyValuePair<uint, PhysicsObj>> GetKnownPlayersWhere(Func<KeyValuePair<uint, PhysicsObj>, bool> predicate)
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownPlayers.Where(predicate).ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<PhysicsObj> GetKnownPlayersValues()
        {
            return new List<PhysicsObj>(GetKnownPlayersSnapshot());
        }

        public List<Player> GetKnownPlayersValuesAsPlayer()
        {
            var snapshot = GetKnownPlayersSnapshot();
            var players = new List<Player>(snapshot.Length);

            foreach (var obj in snapshot)
            {
                if (obj.WeenieObj.WorldObject is Player player)
                    players.Add(player);
            }

            return players;
        }

        public List<Creature> GetKnownObjectsValuesAsCreature()
        {
            rwLock.EnterReadLock();
            try
            {
                return KnownObjects.Values.Select(v => v.WeenieObj.WorldObject).OfType<Creature>().ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds a player who currently knows about this object
        /// - this is maintained for all server-spawned objects
        /// 
        /// when an object broadcasts, it sends network messages
        /// to all players who currently know about this object
        /// </summary>
        /// <returns>true if previously an unknown object</returns>
        private bool AddKnownPlayer(PhysicsObj obj)
        {
            // only tracking players who know about this object
            if (!obj.IsPlayer)
            {
                Console.WriteLine($"{PhysicsObj.Name}.ObjectMaint.AddKnownPlayer({obj.Name}): tried to add a non-player");
                return false;
            }
            if (PhysicsObj.DatObject)
            {
                Console.WriteLine($"{PhysicsObj.Name}.ObjectMaint.AddKnownPlayer({obj.Name}): tried to add player for dat object");
                return false;
            }

            //Console.WriteLine($"{PhysicsObj.Name} ({PhysicsObj.ID:X8}).ObjectMaint.AddKnownPlayer({obj.Name})");

            if (KnownPlayers.TryGetValue(obj.ID, out var existing))
            {
                if (ReferenceEquals(existing, obj))
                    return false;

                // Same guid, different PhysicsObj: the player logged out and back in, and the old entry was never removed.
                // Replace it, otherwise this object keeps broadcasting to the old PhysicsObj instead of the current session.
            }

            (knownPlayers ??= new Dictionary<uint, PhysicsObj>())[obj.ID] = obj;
            knownPlayersSnapshot = null;
            return true;
        }

        /// <summary>
        /// Adds a list of players known to this object
        /// </summary>
        public List<PhysicsObj> AddKnownPlayers(IEnumerable<PhysicsObj> objs)
        {
            rwLock.EnterWriteLock();
            try
            {
                var newObjs = new List<PhysicsObj>();

                foreach (var obj in objs)
                {
                    if (AddKnownPlayer(obj))
                        newObjs.Add(obj);
                }

                return newObjs;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Removes a known player for this object
        /// </summary>
        public bool RemoveKnownPlayer(PhysicsObj obj)
        {
            //Console.WriteLine($"{PhysicsObj.Name} ({PhysicsObj.ID:X8}).ObjectMaint.RemoveKnownPlayer({obj.Name})");

            // this changes the table, so it needs the write lock (it took the read lock; its callers in here already hold the write lock)
            rwLock.EnterWriteLock();
            try
            {
                var removed = KnownPlayers.Remove(obj.ID, out _);

                if (removed)
                    knownPlayersSnapshot = null;

                return removed;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }


        public int GetVisibleTargetsCount()
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleTargets.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public int GetRetaliateTargetsCount()
        {
            rwLock.EnterReadLock();
            try
            {
                return RetaliateTargets.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public bool VisibleTargetsContainsKey(uint key)
        {
            return Array.IndexOf(GetVisibleTargetIdsSnapshot(), key) >= 0;
        }

        public bool RetaliateTargetsContainsKey(uint key)
        {
            rwLock.EnterReadLock();
            try
            {
                return RetaliateTargets.ContainsKey(key);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<PhysicsObj> GetVisibleTargetsValues()
        {
            rwLock.EnterReadLock();
            try
            {
                return VisibleTargets.Values.ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<PhysicsObj> GetRetaliateTargetsValues()
        {
            rwLock.EnterReadLock();
            try
            {
                return RetaliateTargets.Values.ToList();
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public List<Creature> GetVisibleTargetsValuesOfTypeCreature()
        {
            // WorldObject is read on every call, as before: a player's is a weak reference and can have gone since the copy was made
            var snapshot = GetVisibleTargetValuesSnapshot();
            var creatures = new List<Creature>(snapshot.Length);

            foreach (var obj in snapshot)
            {
                if (obj.WeenieObj.WorldObject is Creature creature)
                    creatures.Add(creature);
            }

            return creatures;
        }

        /// <summary>
        /// For monster and CombatPet FindNextTarget
        /// - for monsters, contains players and combat pets
        /// - for combat pets, contains monsters
        /// </summary>
        private bool AddVisibleTarget(PhysicsObj obj, bool clamp = true, bool foeType = false)
        {
            if (PhysicsObj.WeenieObj.IsCombatPet)
            {
                // only tracking monsters
                if (!obj.WeenieObj.IsMonster)
                {
                    Console.WriteLine($"{PhysicsObj.Name}.ObjectMaint.AddVisibleTarget({obj.Name}): tried to add a non-monster");
                    return false;
                }
            }
            else if (PhysicsObj.WeenieObj.IsFactionMob)
            {
                // only tracking players, combat pets, and monsters of differing faction
                if (!obj.IsPlayer && !obj.WeenieObj.IsCombatPet && (!obj.WeenieObj.IsMonster || PhysicsObj.WeenieObj.SameFaction(obj)))
                {
                    Console.WriteLine($"{PhysicsObj.Name}.ObjectMaint.AddVisibleTarget({obj.Name}): tried to add a non-player / non-combat pet / non-opposing faction mob");
                    return false;
                }
            }
            else
            {
                // handle special case:
                // we want to select faction mobs for monsters inverse targets,
                // but not add to the original monster
                if (obj.WeenieObj.IsFactionMob)
                {
                    obj.ObjMaint.AddVisibleTarget(PhysicsObj);
                    return false;
                }

                // handle special case:
                // if obj has a FoeType of this creature, and this creature doesn't have a FoeType for obj,
                // we only want to perform the inverse
                if (obj.WeenieObj.FoeType != null && obj.WeenieObj.FoeType == PhysicsObj.WeenieObj.WorldObject?.CreatureType &&
                    (PhysicsObj.WeenieObj.FoeType == null || obj.WeenieObj.WorldObject != null && PhysicsObj.WeenieObj.FoeType != obj.WeenieObj.WorldObject.CreatureType))
                {
                    obj.ObjMaint.AddVisibleTarget(PhysicsObj);
                    return false;
                }

                // only tracking players and combat pets
                if (!obj.IsPlayer && !obj.WeenieObj.IsCombatPet && PhysicsObj.WeenieObj.FoeType == null)
                {
                    Console.WriteLine($"{PhysicsObj.Name}.ObjectMaint.AddVisibleTarget({obj.Name}): tried to add a non-player / non-combat pet");
                    return false;
                }
            }
            if (PhysicsObj.DatObject)
            {
                Console.WriteLine($"{PhysicsObj.Name}.ObjectMaint.AddVisibleTarget({obj.Name}): tried to add player for dat object");
                return false;
            }

            if (clamp && InitialClamp && obj.IsPlayer && !obj.ObjMaint.KnownObjects.ContainsKey(obj.ID))
            {
                var distSq = PhysicsObj.Position.Distance2DSquared(obj.Position);

                if (distSq > InitialClamp_DistSq)
                    return false;
            }

            // TryAdd for existing keys still modifies collection?
            if (VisibleTargets.TryGetValue(obj.ID, out var existingTarget))
            {
                if (ReferenceEquals(existingTarget, obj))
                    return false;

                // Same guid, different PhysicsObj: replace the stale entry (see AddKnownPlayer)
                VisibleTargets.Remove(obj.ID);
            }

            //Console.WriteLine($"{PhysicsObj.Name} ({PhysicsObj.ID:X8}).ObjectMaint.AddVisibleTarget({obj.Name})");

            (visibleTargets ??= new Dictionary<uint, PhysicsObj>()).Add(obj.ID, obj);
            visibleTargetIdsSnapshot = null; visibleTargetValuesSnapshot = null;

            // maintain inverse for monsters / combat pets
            if (!obj.IsPlayer)
                obj.ObjMaint.AddVisibleTarget(PhysicsObj);

            return true;
        }

        /// <summary>
        /// For monster and CombatPet FindNextTarget
        /// - for monsters, contains players and combat pets
        /// - for combat pets, contains monsters
        /// </summary>
        public List<PhysicsObj> AddVisibleTargets(IEnumerable<PhysicsObj> objs)
        {
            rwLock.EnterWriteLock();
            try
            {
                var visibleAdded = new List<PhysicsObj>();

                foreach (var obj in objs)
                {
                    if (AddVisibleTarget(obj))
                        visibleAdded.Add(obj);
                }

                return AddKnownPlayers(visibleAdded.Where(o => o.IsPlayer));
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        private bool RemoveVisibleTarget(PhysicsObj obj)
        {
            //Console.WriteLine($"{PhysicsObj.Name} ({PhysicsObj.ID:X8}).ObjectMaint.RemoveVisibleTarget({obj.Name})");
            var removed = VisibleTargets.Remove(obj.ID);

            if (removed)
                visibleTargetIdsSnapshot = null; visibleTargetValuesSnapshot = null;

            return removed;
        }

        public List<PhysicsObj> GetVisibleObjectsDist(ObjCell cell, VisibleObjectType type)
        {
            rwLock.EnterReadLock();
            try
            {
                var visibleObjs = GetVisibleObjects(cell, type);

                var dist = new List<PhysicsObj>();
                foreach (var obj in visibleObjs)
                {
                    var distSq = PhysicsObj.Position.Distance2DSquared(obj.Position);

                    if (distSq <= InitialClamp_DistSq)
                        dist.Add(obj);
                }

                return dist;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds a retaliate target for a monster that it would not normally attack
        /// </summary>
        public void AddRetaliateTarget(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (RetaliateTargets.TryGetValue(obj.ID, out var existingRetaliate))
                {
                    if (ReferenceEquals(existingRetaliate, obj))
                    {
                        //Console.WriteLine($"{PhysicsObj.Name}.AddRetaliateTarget({obj.Name}) - retaliate target already exists");
                        return;
                    }

                    // Same guid, different PhysicsObj: replace the stale entry (see AddKnownPlayer)
                    RetaliateTargets.Remove(obj.ID);
                }
                //Console.WriteLine($"{PhysicsObj.Name}.AddRetaliateTarget({obj.Name})");
                (retaliateTargets ??= new Dictionary<uint, PhysicsObj>()).Add(obj.ID, obj);

                // we're going to add retaliate targets to the list of visible targets as well,
                // so that we don't have to traverse both VisibleTargets and RetaliateTargets
                // in all of the logic based on VisibleTargets
                if (VisibleTargets.TryGetValue(obj.ID, out var existingTarget))
                {
                    if (ReferenceEquals(existingTarget, obj))
                    {
                        //Console.WriteLine($"{PhysicsObj.Name}.AddRetaliateTarget({obj.Name}) - visible target already exists");
                        return;
                    }

                    VisibleTargets.Remove(obj.ID);
                }
                (visibleTargets ??= new Dictionary<uint, PhysicsObj>()).Add(obj.ID, obj);
                visibleTargetIdsSnapshot = null; visibleTargetValuesSnapshot = null;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Removes a player that no longer exists from the tables a non-player object keeps about players.<para />
        /// A monster can add a player to KnownPlayers and VisibleTargets without the player adding the monster to its KnownObjects,
        /// and Player.DestroyObject only cleans up the objects in its own KnownObjects, so such entries can outlive the player.<para />
        /// Entries are only removed if they still refer to this exact PhysicsObj, so a player who has since logged back in under the same guid is kept.
        /// </summary>
        public void RemoveStalePlayer(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (KnownPlayers.TryGetValue(obj.ID, out var knownPlayer) && ReferenceEquals(knownPlayer, obj))
                {
                    KnownPlayers.Remove(obj.ID);
                    knownPlayersSnapshot = null;
                }

                if (VisibleTargets.TryGetValue(obj.ID, out var visibleTarget) && ReferenceEquals(visibleTarget, obj))
                {
                    VisibleTargets.Remove(obj.ID);
                    visibleTargetIdsSnapshot = null; visibleTargetValuesSnapshot = null;
                }

                if (RetaliateTargets.TryGetValue(obj.ID, out var retaliateTarget) && ReferenceEquals(retaliateTarget, obj))
                    RetaliateTargets.Remove(obj.ID);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Called when a monster goes back to sleep
        /// </summary>
        public void ClearRetaliateTargets()
        {
            rwLock.EnterWriteLock();
            try
            {
                // remove retaliate targets from visible targets
                foreach (var retaliateTarget in RetaliateTargets)
                    VisibleTargets.Remove(retaliateTarget.Key);

                visibleTargetIdsSnapshot = null; visibleTargetValuesSnapshot = null;

                RetaliateTargets.Clear();
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        private bool RemoveRetaliateTarget(PhysicsObj obj)
        {
            return RetaliateTargets.Remove(obj.ID);
        }

        /// <summary>
        /// Clears all of the ObjMaint tables for an object
        /// </summary>
        private void RemoveAllObjects()
        {
            visibleRoutes = null;
            KnownObjects.Clear();
            VisibleObjects.Clear();
            DestructionQueue.Clear();
            pendingUpdates?.Clear();
            KnownPlayers.Clear();
            VisibleTargets.Clear();
            RetaliateTargets.Clear();

            knownPlayersSnapshot = null;
            visibleTargetIdsSnapshot = null; visibleTargetValuesSnapshot = null;
        }

        /// <summary>
        /// The destructor cleans up all ObjMaint references
        /// to this PhysicsObj
        /// </summary>
        public void DestroyObject()
        {
            rwLock.EnterWriteLock();
            try
            {
                foreach (var obj in KnownObjects.Values)
                    obj.ObjMaint.RemoveObject(PhysicsObj);

                // we are maintaining the inverses here,
                // so passing false to iterate with modifying these collections
                foreach (var obj in KnownPlayers.Values)
                    obj.ObjMaint.RemoveObject(PhysicsObj, false);

                foreach (var obj in VisibleTargets.Values)
                    obj.ObjMaint.RemoveObject(PhysicsObj, false);

                foreach (var obj in RetaliateTargets.Values)
                    obj.ObjMaint.RemoveObject(PhysicsObj, false);

                RemoveAllObjects();

                ServerObjectManager.RemoveServerObject(PhysicsObj);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }
    }
}
