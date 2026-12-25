using System;
using System.Collections.Generic;
using System.Threading;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What a server keeps for one object about the objects around it: the ones a player's client has been told of, the ones a player sees now,
    /// the ones a client is to forget, the players that know the object, and for a monster or a combat pet the ones it may attack.<para />
    /// The tables of two objects are kept as each other's inverse, so one lock guards the tables of a whole world.<para />
    /// A table is not created until something is added to it: most objects never use one.
    /// </summary>
    public sealed class ObjectMaint
    {
        /// <summary>
        /// How long a client keeps an object that is no longer seen, in seconds.
        /// </summary>
        public const float DestructionTime = 25.0f;

        /// <summary>
        /// The object the tables are of.
        /// </summary>
        public PhysicsObj PhysicsObj { get; }

        private readonly PhysicsWorld world;
        private readonly ReaderWriterLockSlim rwLock;

        // the objects a player's client has been told of; kept for players only
        private Dictionary<uint, PhysicsObj> knownObjects;

        // the objects a player sees now: a known object that is no longer seen waits in the queue below
        private Dictionary<uint, PhysicsObj> visibleObjects;

        // the objects that are no longer seen, each with the time at which the client forgets it
        private Dictionary<PhysicsObj, double> destructionQueue;

        // the players that know this object: the ones to tell when it changes
        private Dictionary<uint, PhysicsObj> knownPlayers;

        // for a monster the players, combat pets and foes it may attack, for a combat pet the monsters
        private Dictionary<uint, PhysicsObj> visibleTargets;

        // what a monster attacks though it would not by itself; each is added to the visible targets too, and can leave them alone
        private Dictionary<uint, PhysicsObj> retaliateTargets;

        // Copies that are read without the lock. A change to a table clears its copies under the write lock; the next reader makes them
        // again under the read lock, where no writer runs.
        private volatile PhysicsObj[] knownPlayersSnapshot;
        private volatile uint[] visibleTargetIdsSnapshot;
        private volatile PhysicsObj[] visibleTargetValuesSnapshot;

        [ThreadStatic]
        private static List<PhysicsObj> listScratch;

        [ThreadStatic]
        private static HashSet<PhysicsObj> exceptScratch;

        public ObjectMaint(PhysicsObj obj)
        {
            PhysicsObj = obj;

            world = obj.World;
            rwLock = world.VisibilityLock;
        }

        public PhysicsObj GetKnownObject(uint objectId)
        {
            rwLock.EnterReadLock();
            try
            {
                if (knownObjects != null && knownObjects.TryGetValue(objectId, out var obj))
                    return obj;

                return null;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        public int GetKnownObjectsCount()
        {
            return Count(ref knownObjects);
        }

        public bool KnownObjectsContainsKey(uint objectId)
        {
            return ContainsKey(ref knownObjects, objectId);
        }

        public bool KnownObjectsContainsValue(PhysicsObj value)
        {
            rwLock.EnterReadLock();
            try
            {
                return knownObjects != null && knownObjects.ContainsValue(value);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds the known objects to a list.
        /// </summary>
        public void GetKnownObjectsValues(List<PhysicsObj> results)
        {
            CopyValues(ref knownObjects, results);
        }

        /// <summary>
        /// Adds an object to the known objects, and this object to the players the other is known by.
        /// </summary>
        /// <returns>Whether it was not known before.</returns>
        public bool AddKnownObject(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (knownObjects != null && knownObjects.ContainsKey(obj.Id))
                    return false;

                (knownObjects ??= new Dictionary<uint, PhysicsObj>()).TryAdd(obj.Id, obj);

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
                var removed = knownObjects != null && knownObjects.Remove(obj.Id);

                if (inversePlayer && PhysicsObj.IsPlayer)
                    obj.ObjMaintIfAny?.RemoveKnownPlayer(PhysicsObj);

                return removed;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public int GetVisibleObjectsCount()
        {
            return Count(ref visibleObjects);
        }

        public bool VisibleObjectsContainsKey(uint objectId)
        {
            return ContainsKey(ref visibleObjects, objectId);
        }

        /// <summary>
        /// Adds the visible objects to a list.
        /// </summary>
        public void GetVisibleObjectsValues(List<PhysicsObj> results)
        {
            CopyValues(ref visibleObjects, results);
        }

        /// <summary>
        /// Adds to a list the visible objects that are not among the given ones.
        /// </summary>
        public void GetVisibleObjectsValuesExcept(List<PhysicsObj> objs, List<PhysicsObj> results)
        {
            var set = exceptScratch ?? new HashSet<PhysicsObj>();
            exceptScratch = null;

            rwLock.EnterReadLock();
            try
            {
                if (visibleObjects == null)
                    return;

                foreach (var obj in objs)
                    set.Add(obj);

                foreach (var obj in visibleObjects.Values)
                {
                    if (set.Add(obj))
                        results.Add(obj);
                }
            }
            finally
            {
                rwLock.ExitReadLock();

                set.Clear();
                exceptScratch = set;
            }
        }

        /// <summary>
        /// Adds an object to the visible objects. An object that is not known yet is taken only within the world's clamp distance.
        /// A monster gets this object as a target.
        /// </summary>
        /// <returns>Whether it was added.</returns>
        public bool AddVisibleObject(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (visibleObjects != null && visibleObjects.ContainsKey(obj.Id))
                    return false;

                if (world.InitialClamp && (knownObjects == null || !knownObjects.ContainsKey(obj.Id)))
                {
                    var distSq = PhysicsObj.Position.Distance2DSquared(obj.Position);

                    if (distSq > world.InitialClampDistSq)
                        return false;
                }

                (visibleObjects ??= new Dictionary<uint, PhysicsObj>()).TryAdd(obj.Id, obj);

                if (obj.WeenieObj.IsMonster)
                    obj.ObjMaint.AddVisibleTarget(PhysicsObj, false);

                return true;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        // A moving subject can re-enter before the observer's expiration sweep.
        // Match the server's single-object admission and retain its reverse link
        // only if this very instance will be readmitted immediately.
        internal bool TrackVisibleObject(PhysicsObj obj)
        {
            // Keep the read-only path for repeated sightings of the same instance.
            rwLock.EnterReadLock();
            try
            {
                if (visibleObjects != null && visibleObjects.TryGetValue(obj.Id, out var current) && ReferenceEquals(current, obj))
                    return false;
            }
            finally
            {
                rwLock.ExitReadLock();
            }

            rwLock.EnterWriteLock();
            try
            {
                if (visibleObjects != null && visibleObjects.TryGetValue(obj.Id, out var visible) && ReferenceEquals(visible, obj))
                    return false;

                if (knownObjects != null && knownObjects.TryGetValue(obj.Id, out var known))
                {
                    if (!ReferenceEquals(known, obj))
                        RemoveObject(known);
                    else if (destructionQueue != null && destructionQueue.TryGetValue(obj, out var deadline) && deadline <= world.CurrentTime)
                    {
                        var outside = world.InitialClamp && PhysicsObj.Position.Distance2DSquared(obj.Position) > world.InitialClampDistSq;
                        RemoveObject(obj, inverse: outside);
                        if (outside)
                            return false;
                    }
                }

                if (!AddVisibleObject(obj))
                    return false;

                destructionQueue?.Remove(obj);
                return AddKnownObject(obj);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Adds objects to the visible objects, takes all of them off the destruction queue, and makes the added ones known.
        /// </summary>
        /// <param name="objs">The objects that are seen now.</param>
        /// <param name="created">The added objects that were not known before are added to this list: the ones a client is to be told of.</param>
        public void AddVisibleObjects(List<PhysicsObj> objs, List<PhysicsObj> created)
        {
            rwLock.EnterWriteLock();
            try
            {
                var first = created.Count;

                foreach (var obj in objs)
                {
                    if (AddVisibleObject(obj))
                        created.Add(obj);
                }

                foreach (var obj in objs)
                    RemoveObjectToBeDestroyed(obj);

                // of the added ones, the ones that were not known stay in the list
                var kept = first;

                for (var i = first; i < created.Count; i++)
                {
                    if (AddKnownObject(created[i]))
                        created[kept++] = created[i];
                }

                created.RemoveRange(kept, created.Count - kept);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Takes an object off the visible objects, and this object off the other's targets.
        /// </summary>
        public bool RemoveVisibleObject(PhysicsObj obj, bool inverseTarget = true)
        {
            rwLock.EnterWriteLock();
            try
            {
                var removed = visibleObjects != null && visibleObjects.Remove(obj.Id);

                if (inverseTarget)
                    obj.ObjMaintIfAny?.RemoveVisibleTarget(PhysicsObj);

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
                return destructionQueue == null ? 0 : destructionQueue.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds the objects of the destruction queue to a list, each with the time at which it is forgotten.
        /// </summary>
        public void GetDestructionQueue(List<KeyValuePair<PhysicsObj, double>> results)
        {
            rwLock.EnterReadLock();
            try
            {
                if (destructionQueue == null)
                    return;

                foreach (var entry in destructionQueue)
                    results.Add(entry);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Takes an object off the visible objects and puts it on the destruction queue.
        /// </summary>
        /// <returns>Whether it was not on the queue before.</returns>
        public bool AddObjectToBeDestroyed(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                RemoveVisibleObject(obj);

                if (destructionQueue != null && destructionQueue.ContainsKey(obj))
                    return false;

                (destructionQueue ??= new Dictionary<PhysicsObj, double>()).TryAdd(obj, world.CurrentTime + DestructionTime);

                return true;
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public void AddObjectsToBeDestroyed(List<PhysicsObj> objs)
        {
            if (objs.Count == 0)
                return;

            rwLock.EnterWriteLock();
            try
            {
                foreach (var obj in objs)
                    AddObjectToBeDestroyed(obj);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Takes an object off the destruction queue, unless its time has come.
        /// </summary>
        public bool RemoveObjectToBeDestroyed(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (destructionQueue != null && destructionQueue.TryGetValue(obj, out var time) && time > world.CurrentTime)
                {
                    destructionQueue.Remove(obj);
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
        /// Forgets the objects of the destruction queue whose time has come.
        /// </summary>
        /// <param name="expired">When given, the forgotten objects are added to this list.</param>
        /// <returns>How many were forgotten.</returns>
        public int DestroyObjects(List<PhysicsObj> expired = null)
        {
            // Read without the lock, as a server asks this for every player on every tick. An entry that another thread is adding right now
            // can be missed, and it has 25 seconds to go.
            var queue = destructionQueue;

            if (queue == null || queue.Count == 0)
                return 0;

            var scratch = listScratch ?? new List<PhysicsObj>();
            listScratch = null;

            rwLock.EnterWriteLock();
            try
            {
                var now = world.CurrentTime;

                foreach (var entry in queue)
                {
                    if (entry.Value <= now)
                        scratch.Add(entry.Key);
                }

                foreach (var obj in scratch)
                    RemoveObject(obj);

                if (expired != null)
                    expired.AddRange(scratch);

                return scratch.Count;
            }
            finally
            {
                rwLock.ExitWriteLock();

                scratch.Clear();
                listScratch = scratch;
            }
        }

        /// <summary>
        /// Takes an object out of every table.
        /// </summary>
        /// <param name="inverse">Whether this object is taken out of the other's tables of players and targets too.</param>
        public void RemoveObject(PhysicsObj obj, bool inverse = true)
        {
            if (obj == null)
                return;

            rwLock.EnterWriteLock();
            try
            {
                RemoveKnownObject(obj, inverse);
                RemoveVisibleObject(obj, inverse);

                if (destructionQueue != null)
                    destructionQueue.Remove(obj);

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
            return Count(ref knownPlayers);
        }

        /// <summary>
        /// The players that know this object. Read without a lock: the server asks for them on every broadcast.
        /// </summary>
        public ReadOnlySpan<PhysicsObj> GetKnownPlayers()
        {
            var snapshot = knownPlayersSnapshot;

            if (snapshot != null)
                return snapshot;

            rwLock.EnterReadLock();
            try
            {
                snapshot = ToArray(knownPlayers);
                knownPlayersSnapshot = snapshot;

                return snapshot;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        private bool AddKnownPlayer(PhysicsObj obj)
        {
            if (!obj.IsPlayer || PhysicsObj.DatObject)
                return false;

            // an object of the same id that is not this one is an entry that was left behind: it is replaced
            if (knownPlayers != null && knownPlayers.TryGetValue(obj.Id, out var existing) && ReferenceEquals(existing, obj))
                return false;

            (knownPlayers ??= new Dictionary<uint, PhysicsObj>())[obj.Id] = obj;
            knownPlayersSnapshot = null;

            return true;
        }

        /// <summary>
        /// Adds the players among the given objects to the players that know this object.
        /// </summary>
        public void AddKnownPlayers(List<PhysicsObj> objs)
        {
            if (objs.Count == 0)
                return;

            rwLock.EnterWriteLock();
            try
            {
                foreach (var obj in objs)
                    AddKnownPlayer(obj);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        public bool RemoveKnownPlayer(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                var removed = knownPlayers != null && knownPlayers.Remove(obj.Id);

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
            return Count(ref visibleTargets);
        }

        public int GetRetaliateTargetsCount()
        {
            return Count(ref retaliateTargets);
        }

        /// <summary>
        /// Read without a lock: a monster asks this on every check of its target.
        /// </summary>
        public bool VisibleTargetsContainsKey(uint objectId)
        {
            var snapshot = visibleTargetIdsSnapshot;

            if (snapshot == null)
            {
                rwLock.EnterReadLock();
                try
                {
                    if (visibleTargets == null || visibleTargets.Count == 0)
                        snapshot = Array.Empty<uint>();
                    else
                    {
                        snapshot = new uint[visibleTargets.Count];
                        visibleTargets.Keys.CopyTo(snapshot, 0);
                    }

                    visibleTargetIdsSnapshot = snapshot;
                }
                finally
                {
                    rwLock.ExitReadLock();
                }
            }

            return Array.IndexOf(snapshot, objectId) >= 0;
        }

        public bool RetaliateTargetsContainsKey(uint objectId)
        {
            return ContainsKey(ref retaliateTargets, objectId);
        }

        /// <summary>
        /// The objects this one may attack, the ones it retaliates against among them. Read without a lock.
        /// </summary>
        public ReadOnlySpan<PhysicsObj> GetVisibleTargets()
        {
            var snapshot = visibleTargetValuesSnapshot;

            if (snapshot != null)
                return snapshot;

            rwLock.EnterReadLock();
            try
            {
                snapshot = ToArray(visibleTargets);
                visibleTargetValuesSnapshot = snapshot;

                return snapshot;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Adds the retaliate targets to a list.
        /// </summary>
        public void GetRetaliateTargetsValues(List<PhysicsObj> results)
        {
            CopyValues(ref retaliateTargets, results);
        }

        /// <summary>
        /// Adds an object to the ones this object may attack, if it is of a kind this object attacks.
        /// </summary>
        /// <param name="clamp">Whether a player is taken only within the world's clamp distance.</param>
        private bool AddVisibleTarget(PhysicsObj obj, bool clamp = true)
        {
            var mine = PhysicsObj.WeenieObj;
            var its = obj.WeenieObj;

            if (mine.IsCombatPet)
            {
                // a combat pet attacks monsters only
                if (!its.IsMonster)
                    return false;
            }
            else if (mine.IsFactionMob)
            {
                // a monster of a faction attacks players, combat pets and the monsters of another faction
                if (!obj.IsPlayer && !its.IsCombatPet && (!its.IsMonster || mine.SameFaction(obj)))
                    return false;
            }
            else
            {
                // a monster of a faction gets this one as its target, and is no target of this one
                if (its.IsFactionMob)
                {
                    obj.ObjMaint.AddVisibleTarget(PhysicsObj);
                    return false;
                }

                // the same for a creature whose foe this one is, while it is no foe of this one
                if (its.FoeType != null && its.FoeType == mine.CreatureType && (mine.FoeType == null || !its.IsStale && mine.FoeType != its.CreatureType))
                {
                    obj.ObjMaint.AddVisibleTarget(PhysicsObj);
                    return false;
                }

                // otherwise players and combat pets only, unless this one has a foe
                if (!obj.IsPlayer && !its.IsCombatPet && mine.FoeType == null)
                    return false;
            }

            if (PhysicsObj.DatObject)
                return false;

            // As today, the table asked is the player's own and the id is its own, which it never holds: a player is clamped always.
            if (clamp && world.InitialClamp && obj.IsPlayer && !obj.ObjMaint.KnowsNoLock(obj.Id))
            {
                var distSq = PhysicsObj.Position.Distance2DSquared(obj.Position);

                if (distSq > world.InitialClampDistSq)
                    return false;
            }

            if (visibleTargets != null && visibleTargets.TryGetValue(obj.Id, out var existing))
            {
                if (ReferenceEquals(existing, obj))
                    return false;

                // the same id on another object: an entry that was left behind, which is replaced
                visibleTargets.Remove(obj.Id);
            }

            (visibleTargets ??= new Dictionary<uint, PhysicsObj>()).Add(obj.Id, obj);
            ClearTargetSnapshots();

            // monsters and combat pets are each other's targets
            if (!obj.IsPlayer)
                obj.ObjMaint.AddVisibleTarget(PhysicsObj);

            return true;
        }

        /// <summary>
        /// Adds the given objects to the ones this object may attack, and the added players to the players that know this object.
        /// </summary>
        public void AddVisibleTargets(List<PhysicsObj> objs)
        {
            if (objs.Count == 0)
                return;

            rwLock.EnterWriteLock();
            try
            {
                // all the targets first and then the players, as today
                var added = listScratch ?? new List<PhysicsObj>();
                listScratch = null;

                try
                {
                    foreach (var obj in objs)
                    {
                        if (AddVisibleTarget(obj) && obj.IsPlayer)
                            added.Add(obj);
                    }

                    foreach (var obj in added)
                        AddKnownPlayer(obj);
                }
                finally
                {
                    added.Clear();
                    listScratch = added;
                }
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        private bool RemoveVisibleTarget(PhysicsObj obj)
        {
            var removed = visibleTargets != null && visibleTargets.Remove(obj.Id);

            if (removed)
                ClearTargetSnapshots();

            return removed;
        }

        /// <summary>
        /// Makes an object one that this object attacks though it would not by itself: a monster of a faction against a player of its own,
        /// another monster against one that attacked it.
        /// </summary>
        public void AddRetaliateTarget(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (retaliateTargets != null && retaliateTargets.TryGetValue(obj.Id, out var existingRetaliate))
                {
                    if (ReferenceEquals(existingRetaliate, obj))
                        return;

                    retaliateTargets.Remove(obj.Id);
                }

                (retaliateTargets ??= new Dictionary<uint, PhysicsObj>()).Add(obj.Id, obj);

                // it is a visible target too, so that who looks for a target has one table to go through
                if (visibleTargets != null && visibleTargets.TryGetValue(obj.Id, out var existingTarget))
                {
                    if (ReferenceEquals(existingTarget, obj))
                        return;

                    visibleTargets.Remove(obj.Id);
                }

                (visibleTargets ??= new Dictionary<uint, PhysicsObj>()).Add(obj.Id, obj);
                ClearTargetSnapshots();
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Takes a player whose host object no longer exists out of the tables, if the entry is this very object.
        /// </summary>
        public void RemoveStalePlayer(PhysicsObj obj)
        {
            rwLock.EnterWriteLock();
            try
            {
                if (knownPlayers != null && knownPlayers.TryGetValue(obj.Id, out var knownPlayer) && ReferenceEquals(knownPlayer, obj))
                {
                    knownPlayers.Remove(obj.Id);
                    knownPlayersSnapshot = null;
                }

                if (visibleTargets != null && visibleTargets.TryGetValue(obj.Id, out var visibleTarget) && ReferenceEquals(visibleTarget, obj))
                {
                    visibleTargets.Remove(obj.Id);
                    ClearTargetSnapshots();
                }

                if (retaliateTargets != null && retaliateTargets.TryGetValue(obj.Id, out var retaliateTarget) && ReferenceEquals(retaliateTarget, obj))
                    retaliateTargets.Remove(obj.Id);
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Forgets the retaliate targets, and takes them off the visible targets.
        /// </summary>
        public void ClearRetaliateTargets()
        {
            rwLock.EnterWriteLock();
            try
            {
                if (retaliateTargets == null || retaliateTargets.Count == 0)
                    return;

                if (visibleTargets != null)
                {
                    foreach (var id in retaliateTargets.Keys)
                        visibleTargets.Remove(id);
                }

                retaliateTargets.Clear();
                ClearTargetSnapshots();
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        private bool RemoveRetaliateTarget(PhysicsObj obj)
        {
            return retaliateTargets != null && retaliateTargets.Remove(obj.Id);
        }

        /// <summary>
        /// Takes this object out of the tables of every object in its own tables, and empties its own. Called when the object is destroyed.
        /// </summary>
        public void DestroyObject()
        {
            rwLock.EnterWriteLock();
            try
            {
                if (knownObjects != null)
                {
                    foreach (var obj in knownObjects.Values)
                        obj.ObjMaintIfAny?.RemoveObject(PhysicsObj);
                }

                // The other's inverse entries are this object's own tables, which are being gone through: they are left alone, and emptied below.
                if (knownPlayers != null)
                {
                    foreach (var obj in knownPlayers.Values)
                        obj.ObjMaintIfAny?.RemoveObject(PhysicsObj, false);
                }

                if (visibleTargets != null)
                {
                    foreach (var obj in visibleTargets.Values)
                        obj.ObjMaintIfAny?.RemoveObject(PhysicsObj, false);
                }

                if (retaliateTargets != null)
                {
                    foreach (var obj in retaliateTargets.Values)
                        obj.ObjMaintIfAny?.RemoveObject(PhysicsObj, false);
                }

                knownObjects?.Clear();
                visibleObjects?.Clear();
                destructionQueue?.Clear();
                knownPlayers?.Clear();
                visibleTargets?.Clear();
                retaliateTargets?.Clear();

                knownPlayersSnapshot = null;
                ClearTargetSnapshots();
            }
            finally
            {
                rwLock.ExitWriteLock();
            }
        }

        // for a caller that holds the lock
        private bool KnowsNoLock(uint objectId)
        {
            return knownObjects != null && knownObjects.ContainsKey(objectId);
        }

        private void ClearTargetSnapshots()
        {
            visibleTargetIdsSnapshot = null;
            visibleTargetValuesSnapshot = null;
        }

        // the tables are passed by reference so that they are read inside the lock
        private int Count(ref Dictionary<uint, PhysicsObj> table)
        {
            rwLock.EnterReadLock();
            try
            {
                return table == null ? 0 : table.Count;
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        private bool ContainsKey(ref Dictionary<uint, PhysicsObj> table, uint objectId)
        {
            rwLock.EnterReadLock();
            try
            {
                return table != null && table.ContainsKey(objectId);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        private void CopyValues(ref Dictionary<uint, PhysicsObj> table, List<PhysicsObj> results)
        {
            rwLock.EnterReadLock();
            try
            {
                if (table == null)
                    return;

                results.EnsureCapacity(results.Count + table.Count);

                foreach (var obj in table.Values)
                    results.Add(obj);
            }
            finally
            {
                rwLock.ExitReadLock();
            }
        }

        private static PhysicsObj[] ToArray(Dictionary<uint, PhysicsObj> table)
        {
            if (table == null || table.Count == 0)
                return Array.Empty<PhysicsObj>();

            var array = new PhysicsObj[table.Count];
            table.Values.CopyTo(array, 0);

            return array;
        }
    }
}
