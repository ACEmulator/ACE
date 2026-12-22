using System;
using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Physics.Common;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// The physics in the server's terms: the world object behind a physics object, and the lists of world objects that the game code asks for.
    /// </summary>
    public static class PhysicsExtensions
    {
        /// <summary>
        /// The world object behind a physics object. Null for an object of the dat files, and for one whose world object is gone.
        /// </summary>
        public static WorldObject GetWorldObject(this PhysicsObj obj)
        {
            return (obj.WeenieObj as WorldObjectWeenie)?.WorldObject;
        }

        public static List<PhysicsObj> GetKnownObjectsValues(this ObjectMaint maint)
        {
            var results = new List<PhysicsObj>();

            maint.GetKnownObjectsValues(results);

            return results;
        }

        public static List<PhysicsObj> GetKnownObjectsValuesWhere(this ObjectMaint maint, Func<PhysicsObj, bool> predicate)
        {
            var results = maint.GetKnownObjectsValues();

            results.RemoveAll(obj => !predicate(obj));

            return results;
        }

        public static List<Creature> GetKnownObjectsValuesAsCreature(this ObjectMaint maint)
        {
            return CreaturesOf(maint.GetKnownObjectsValues());
        }

        public static List<PhysicsObj> GetVisibleObjectsValues(this ObjectMaint maint)
        {
            var results = new List<PhysicsObj>();

            maint.GetVisibleObjectsValues(results);

            return results;
        }

        public static List<PhysicsObj> GetVisibleObjectsValuesWhere(this ObjectMaint maint, Func<PhysicsObj, bool> predicate)
        {
            var results = maint.GetVisibleObjectsValues();

            results.RemoveAll(obj => !predicate(obj));

            return results;
        }

        public static List<Creature> GetVisibleObjectsValuesOfTypeCreature(this ObjectMaint maint)
        {
            return CreaturesOf(maint.GetVisibleObjectsValues());
        }

        /// <summary>
        /// The objects that can be seen from a cell.
        /// </summary>
        public static List<PhysicsObj> GetVisibleObjects(this ObjectMaint maint, ObjCell cell)
        {
            var results = new List<PhysicsObj>();

            maint.PhysicsObj.GetVisibleObjects(cell, results);

            return results;
        }

        public static List<Player> GetKnownPlayersValuesAsPlayer(this ObjectMaint maint)
        {
            var known = maint.GetKnownPlayers();

            var players = new List<Player>(known.Length);

            foreach (var obj in known)
            {
                if (obj.GetWorldObject() is Player player)
                    players.Add(player);
            }

            return players;
        }

        public static List<PhysicsObj> GetKnownPlayersValues(this ObjectMaint maint)
        {
            return new List<PhysicsObj>(maint.GetKnownPlayers().ToArray());
        }

        public static List<PhysicsObj> GetVisibleTargetsValues(this ObjectMaint maint)
        {
            return new List<PhysicsObj>(maint.GetVisibleTargets().ToArray());
        }

        public static List<Creature> GetVisibleTargetsValuesOfTypeCreature(this ObjectMaint maint)
        {
            var targets = maint.GetVisibleTargets();

            var creatures = new List<Creature>(targets.Length);

            foreach (var obj in targets)
            {
                if (obj.GetWorldObject() is Creature creature)
                    creatures.Add(creature);
            }

            return creatures;
        }

        public static List<PhysicsObj> GetRetaliateTargetsValues(this ObjectMaint maint)
        {
            var results = new List<PhysicsObj>();

            maint.GetRetaliateTargetsValues(results);

            return results;
        }

        /// <summary>
        /// Takes over the keys that a client's message holds.
        /// </summary>
        public static void SetState(this RawMotionState raw, Network.Structure.RawMotionState state)
        {
            raw.CurrentHoldKey = state.CurrentHoldKey;
            raw.CurrentStyle = (uint)state.CurrentStyle;
            if (raw.CurrentStyle == 0)
                raw.CurrentStyle = (uint)MotionCommand.NonCombat;
            raw.ForwardCommand = (uint)state.ForwardCommand;
            if (raw.ForwardCommand == 0)
                raw.ForwardCommand = (uint)MotionCommand.Ready;
            raw.ForwardHoldKey = state.ForwardHoldKey;
            raw.ForwardSpeed = state.ForwardSpeed;
            if (raw.ForwardSpeed == 0)
                raw.ForwardSpeed = 1.0f;
            raw.SideStepCommand = (uint)state.SidestepCommand;
            raw.SideStepHoldKey = state.SidestepHoldKey;
            raw.SideStepSpeed = state.SidestepSpeed;
            if (raw.SideStepSpeed == 0)
                raw.SideStepSpeed = 1.0f;
            raw.TurnCommand = (uint)state.TurnCommand;
            raw.TurnHoldKey = state.TurnHoldKey;
            raw.TurnSpeed = state.TurnSpeed;
            if (raw.TurnSpeed == 0)
                raw.TurnSpeed = 1.0f;
        }

        private static List<Creature> CreaturesOf(List<PhysicsObj> objs)
        {
            var creatures = new List<Creature>(objs.Count);

            foreach (var obj in objs)
            {
                if (obj.GetWorldObject() is Creature creature)
                    creatures.Add(creature);
            }

            return creatures;
        }
    }
}
