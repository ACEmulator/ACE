using System;
using System.Collections.Generic;
using System.Threading;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    // What an object sees, and in a server's world who knows whom.
    public partial class PhysicsObj
    {
        private ObjectMaint objMaint;

        [ThreadStatic]
        private static HashSet<PhysicsObj> seenScratch;

        [ThreadStatic]
        private static List<PhysicsObj> visibleScratch;

        [ThreadStatic]
        private static List<PhysicsObj> occludedScratch;

        [ThreadStatic]
        private static List<PhysicsObj> createdScratch;

        /// <summary>
        /// The tables a server keeps of the objects around this one. Made when first asked for.
        /// </summary>
        public ObjectMaint ObjMaint
        {
            get
            {
                var maint = objMaint;

                if (maint != null)
                    return maint;

                Interlocked.CompareExchange(ref objMaint, new ObjectMaint(this), null);

                return objMaint;
            }
        }

        // the tables, if anything has asked for them yet: nothing can be in tables that were never made
        internal ObjectMaint ObjMaintIfAny => objMaint;

        /// <summary>
        /// The objects in the cells that can be seen from a cell, without this object: for a cell outdoors, the objects of the landblock and of
        /// the landblocks around it that are outdoors or in a room that looks out; for a cell indoors, the objects in it and in the cells seen
        /// from it, and the ones outdoors when the cell looks out.<para />
        /// The landblocks around are the ones the host has named (<see cref="Landblock.SetAdjacents"/>).
        /// </summary>
        /// <param name="cell">The cell to look from: the object's own, as a rule.</param>
        /// <param name="results">The objects are added to this list.</param>
        /// <param name="type">Which of them are wanted.</param>
        public void GetVisibleObjects(ObjCell cell, List<PhysicsObj> results, VisibleObjectType type = VisibleObjectType.All)
        {
            if (CurLandblock == null || cell == null)
                return;

            // what the asking object is decides what it may attack
            var isCombatPet = type == VisibleObjectType.AttackTargets && WeenieObj.IsCombatPet;
            var isFactionMob = type == VisibleObjectType.AttackTargets && !isCombatPet && WeenieObj.IsFactionMob;

            var first = results.Count;
            var kept = first;

            if (cell is EnvCell envCell)
            {
                envCell.AddObjectListTo(results);

                foreach (var visibleCell in envCell.VisibleCells)
                {
                    if (visibleCell != null)
                        visibleCell.AddObjectListTo(results);
                }

                if (envCell.SeenOutside)
                    AddOutdoorObjects(results);

                // without the objects of the dat files, and each object once
                var seen = seenScratch ?? new HashSet<PhysicsObj>();
                seenScratch = null;

                for (var i = first; i < results.Count; i++)
                {
                    var obj = results[i];

                    if (!obj.DatObject && obj.Id != Id && IsWanted(obj, type, isCombatPet, isFactionMob) && seen.Add(obj))
                        results[kept++] = obj;
                }

                seen.Clear();
                seenScratch = seen;
            }
            else
            {
                AddOutdoorObjects(results);

                for (var i = first; i < results.Count; i++)
                {
                    var obj = results[i];

                    if (obj.Id != Id && IsWanted(obj, type, isCombatPet, isFactionMob))
                        results[kept++] = obj;
                }
            }

            results.RemoveRange(kept, results.Count - kept);
        }

        /// <summary>
        /// The objects that can be seen from a cell and are within the world's clamp distance of this object, measured on the ground.
        /// </summary>
        public void GetVisibleObjectsDist(ObjCell cell, List<PhysicsObj> results, VisibleObjectType type)
        {
            var first = results.Count;

            GetVisibleObjects(cell, results, type);

            var kept = first;

            for (var i = first; i < results.Count; i++)
            {
                var obj = results[i];

                if (Position.Distance2DSquared(obj.Position) <= World.InitialClampDistSq)
                    results[kept++] = obj;
            }

            results.RemoveRange(kept, results.Count - kept);
        }

        private bool IsWanted(PhysicsObj obj, VisibleObjectType type, bool isCombatPet, bool isFactionMob)
        {
            if (type == VisibleObjectType.All)
                return true;

            if (type == VisibleObjectType.Players)
                return obj.IsPlayer;

            var its = obj.WeenieObj;

            // a combat pet cannot attack a creature that only player killers can
            if (isCombatPet)
                return its.IsMonster && its.PlayerKillerStatus != PlayerKillerStatus.PK;

            if (isFactionMob)
                return obj.IsPlayer || its.IsCombatPet || its.IsMonster && !its.SameFaction(this);

            // The monsters of a faction are here though this one only retaliates against them: they get it as their target.
            return obj.IsPlayer || its.IsCombatPet && WeenieObj.PlayerKillerStatus != PlayerKillerStatus.PK || its.IsFactionMob || its.PotentialFoe(this);
        }

        /// <summary>
        /// The objects of this landblock and of the ones around it that are outdoors, or in a room that looks out.
        /// </summary>
        private void AddOutdoorObjects(List<PhysicsObj> results)
        {
            AddOutdoorObjects(CurLandblock.ServerObjects, results);

            if (CurLandblock.Adjacents == null)
                return;

            foreach (var adjacent in CurLandblock.Adjacents)
                AddOutdoorObjects(adjacent.ServerObjects, results);
        }

        private static void AddOutdoorObjects(List<PhysicsObj> objects, List<PhysicsObj> results)
        {
            foreach (var obj in objects)
            {
                if (!(obj.CurCell is EnvCell indoors) || indoors.SeenOutside)
                    results.Add(obj);
            }
        }

        /// <summary>
        /// Brings a player's tables up to date with what can be seen from its cell: the objects whose time has come are forgotten, the ones
        /// that are seen become visible and known, and the ones no longer seen go on the destruction queue.
        /// </summary>
        /// <param name="created">The objects that were not known before are added to this list: the ones the player's client is to be told of.</param>
        public void HandleVisibleCells(List<PhysicsObj> created)
        {
            var maint = ObjMaint;

            maint.DestroyObjects();

            var visible = Take(ref visibleScratch);
            var occluded = Take(ref occludedScratch);

            try
            {
                GetVisibleObjects(CurCell, visible);

                maint.GetVisibleObjectsValuesExcept(visible, occluded);
                maint.AddVisibleObjects(visible, created);
                maint.AddObjectsToBeDestroyed(occluded);
            }
            finally
            {
                Return(ref visibleScratch, visible);
                Return(ref occludedScratch, occluded);
            }
        }

        /// <summary>
        /// Brings the tables of an object that is no player up to date with what can be seen from its cell: a monster's targets, and for
        /// anything else the players that know it. A combat pet gets the monsters as its targets.
        /// </summary>
        public void HandleVisibleCellsNonPlayer()
        {
            var visible = Take(ref visibleScratch);

            try
            {
                if (WeenieObj.IsMonster)
                {
                    GetVisibleObjects(CurCell, visible, VisibleObjectType.AttackTargets);

                    if (visible.Count > 0)
                        ObjMaint.AddVisibleTargets(visible);
                }
                else
                {
                    if (World.InitialClamp)
                        GetVisibleObjectsDist(CurCell, visible, VisibleObjectType.Players);
                    else
                        GetVisibleObjects(CurCell, visible, VisibleObjectType.Players);

                    if (visible.Count > 0)
                        ObjMaint.AddKnownPlayers(visible);
                }

                if (WeenieObj.IsCombatPet)
                {
                    visible.Clear();

                    GetVisibleObjects(CurCell, visible, VisibleObjectType.AttackTargets);

                    if (visible.Count > 0)
                        ObjMaint.AddVisibleTargets(visible);
                }
            }
            finally
            {
                Return(ref visibleScratch, visible);
            }
        }

        /// <summary>
        /// Brings a player's tables up to date with one object that has moved: it becomes visible and known when its cell can be seen from
        /// the player's, and goes on the destruction queue when it was visible and no longer is.
        /// </summary>
        /// <returns>Whether the object was not known before and is now: the player's client is to be told of it.</returns>
        public bool HandleVisibleObj(PhysicsObj obj)
        {
            if (CurCell == null || obj.CurCell == null)
                return false;

            if (CurCell.IsVisible(obj.CurCell))
            {
                var maint = ObjMaint;

                // Nothing changes for an object that is visible already, which is the usual case and takes no write lock this way.
                if (maint.VisibleObjectsContainsKey(obj.Id))
                    return false;

                var prevKnown = maint.KnownObjectsContainsKey(obj.Id);
                var newlyVisible = maint.AddVisibleObject(obj);

                if (newlyVisible)
                {
                    maint.AddKnownObject(obj);
                    maint.RemoveObjectToBeDestroyed(obj);
                }

                return !prevKnown && newlyVisible;
            }

            if (objMaint != null && objMaint.VisibleObjectsContainsKey(obj.Id))
                objMaint.AddObjectToBeDestroyed(obj);

            return false;
        }

        /// <summary>
        /// Takes the object out of its own tables.
        /// </summary>
        public void RemoveVisibleCells()
        {
            if (objMaint != null)
                objMaint.RemoveObject(this);
        }

        // The object is in another cell: its own tables follow, and the players that know it see it come or go.
        private void TrackCellChange()
        {
            if (IsPlayer)
            {
                var created = Take(ref createdScratch);

                try
                {
                    HandleVisibleCells(created);

                    if (created.Count > 0)
                        WeenieObj.OnObjectsVisible(created);
                }
                finally
                {
                    Return(ref createdScratch, created);
                }
            }
            else
                HandleVisibleCellsNonPlayer();

            if (objMaint == null)
                return;

            foreach (var player in objMaint.GetKnownPlayers())
            {
                if (player.WeenieObj.IsStale)
                {
                    objMaint.RemoveStalePlayer(player);
                    continue;
                }

                if (player.HandleVisibleObj(this))
                    player.WeenieObj.OnObjectVisible(this);
            }
        }

        // An object that comes into the world is not to be forgotten, and neither are the ones it carries.
        private void TrackPrepareToEnterWorld()
        {
            if (objMaint == null)
                return;

            objMaint.RemoveObjectToBeDestroyed(this);

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    objMaint.RemoveObjectToBeDestroyed(child);
            }
        }

        // As today, the object and the ones it carries go on the destruction queue of the object's own tables.
        private void TrackPrepareToLeaveVisibility()
        {
            if (!World.IsServer)
                return;

            ObjMaint.AddObjectToBeDestroyed(this);

            if (Children != null)
            {
                foreach (var child in Children.Objects)
                    ObjMaint.AddObjectToBeDestroyed(child);
            }
        }

        // A list of the thread's is taken while it is in use, so that a call from within a call gets one of its own.
        private static List<PhysicsObj> Take(ref List<PhysicsObj> slot)
        {
            var list = slot ?? new List<PhysicsObj>();
            slot = null;

            return list;
        }

        private static void Return(ref List<PhysicsObj> slot, List<PhysicsObj> list)
        {
            list.Clear();
            slot = list;
        }
    }
}
