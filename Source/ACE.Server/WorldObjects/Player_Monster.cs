using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Server.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Physics.Common;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// Handles player->monster visibility checks
    /// </summary>
    partial class Player
    {
        [ThreadStatic]
        private static List<PhysicsObj> visibleObjectsScratch;

        /// <summary>
        /// Wakes up any monsters within the applicable range
        /// </summary>
        public void CheckMonsters()
        {
            if (!Attackable || Teleporting) return;

            // A monster that wakes up runs its emotes. Should one of them come back here, it finds no list and makes its own.
            var visibleObjs = visibleObjectsScratch ?? new List<PhysicsObj>();
            visibleObjectsScratch = null;

            try
            {
                PhysicsObj.ObjMaint.GetVisibleObjectsValues(visibleObjs);

                foreach (var obj in visibleObjs)
                {
                    if (obj.GetWorldObject() is not Creature monster || monster is Player)
                        continue;

                    //if (Location.SquaredDistanceTo(monster.Location) <= monster.VisualAwarenessRangeSq)
                    if (PhysicsObj.GetDistanceSqToObject(monster.PhysicsObj, true) <= monster.VisualAwarenessRangeSq)
                        AlertMonster(monster);
                }
            }
            finally
            {
                // emptied, or it would keep objects in memory that have left the world
                visibleObjs.Clear();
                visibleObjectsScratch = visibleObjs;
            }
        }

        /// <summary>
        /// Called when this player attacks a monster
        /// </summary>
        public void OnAttackMonster(Creature monster)
        {
            if (monster == null || !Attackable) return;

            /*Console.WriteLine($"{Name}.OnAttackMonster({monster.Name})");
            Console.WriteLine($"Attackable: {monster.Attackable}");
            Console.WriteLine($"Tolerance: {monster.Tolerance}");*/

            // faction mobs will retaliate against players belonging to the same faction
            if (SameFaction(monster))
                monster.AddRetaliateTarget(this);

            if (monster.MonsterState != State.Awake && (monster.Tolerance & PlayerCombatPet_RetaliateExclude) == 0)
            {
                monster.AttackTarget = this;
                monster.WakeUp();
            }
        }
    }
}
