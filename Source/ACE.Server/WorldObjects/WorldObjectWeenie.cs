using System;
using System.Collections.Generic;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Physics.Common;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// A world object as the physics sees it: what the physics asks of it, and what the physics tells it.
    /// </summary>
    public sealed class WorldObjectWeenie : WeenieObject
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// This is to mitigate possible decal crashes w/ CO messages being sent
        /// for objects when the client landblock is very early in the loading state
        /// </summary>
        public static TimeSpan TeleportCreateObjectDelay = TimeSpan.FromSeconds(1);

        // A weak reference: a player's physics object stays known to others after the player is gone
        public readonly WorldObjectInfo WorldObjectInfo;

        public WorldObject WorldObject => WorldObjectInfo.TryGetWorldObject();

        // What the object is does not change after it is made, and is asked often
        private readonly bool isPlayer;
        private readonly bool isCreature;
        private readonly bool isStorage;
        private readonly bool isCorpse;
        private readonly bool isMonster;
        private readonly bool isCombatPet;
        private readonly FactionBits faction1Bits;
        private readonly CreatureType? foeType;
        private readonly PlayerKillerStatus playerKillerStatus;

        public WorldObjectWeenie(WorldObject worldObject)
        {
            WorldObjectInfo = new WorldObjectInfo(worldObject);

            if (worldObject is not Creature creature)
            {
                if (worldObject is Corpse)
                    isCorpse = true;
                else if (worldObject is Storage)
                    isStorage = true;

                return;
            }

            isCreature = true;

            if (creature is Player)
                isPlayer = true;
            else if (creature is CombatPet)
                isCombatPet = true;
            else if (creature.IsMonster)
                isMonster = true;

            faction1Bits = creature.Faction1Bits ?? FactionBits.None;
            foeType = creature.FoeType;
            playerKillerStatus = creature.PlayerKillerStatus;
        }

        public override string Name => WorldObject?.Name ?? "NULL";

        public override bool IsPlayer => isPlayer;

        public override bool IsCreature => isCreature;

        public override bool IsMonster => isMonster;

        public override bool IsCombatPet => isCombatPet;

        public override bool IsStorage => isStorage;

        public override bool IsCorpse => isCorpse;

        public override FactionBits Faction1Bits => faction1Bits;

        public override CreatureType? FoeType => foeType;

        public override CreatureType? CreatureType => WorldObject?.CreatureType;

        public override PlayerKillerStatus PlayerKillerStatus => playerKillerStatus;

        public override bool IsStale => WorldObject == null;

        public override bool IsImpenetrable => isPlayer && WorldObject is Player player && player.PlayerKillerStatus == PlayerKillerStatus.Free;

        public override bool IsPK => isPlayer && WorldObject is Player player && player.IsPK;

        public override bool IsPKLite => isPlayer && WorldObject is Player player && player.IsPKL;

        public override bool IsTeleporting => WorldObject?.Teleporting ?? false;

        // acclient also asks whether the object is an admin
        public override bool CanBypassMoveRestrictions => WorldObject.IgnoreHouseBarriers;

        public override bool LastContact => WorldObject is Player player && player.LastContact;

        public override bool SlidesOnEntry => WorldObject is SpellProjectile;

        public override bool InqRunRate(ref float rate)
        {
            uint runSkill = 0;

            if (WorldObject is Creature creature)
                runSkill = creature.GetCreatureSkill(Skill.Run).Current;

            rate = (float)MovementSystem.GetRunRate(0.0f, (int)runSkill, 1.0f);

            return true;
        }

        public override bool InqJumpVelocity(float extent, out float velocityZ)
        {
            velocityZ = 0.0f;

            if (!isPlayer)
                return false;

            if (WorldObject is not Player player)
                return false;

            var burden = InqBurden(player);

            var stamina = player.Stamina.Current;

            var jumpSkill = player.GetCreatureSkill(Skill.Jump).Current;

            if (stamina == 0)
                jumpSkill = 0;

            var height = MovementSystem.GetJumpHeight(burden, jumpSkill, extent, 1.0f);

            velocityZ = (float)Math.Sqrt(height * 19.6);

            return true;
        }

        /// <summary>
        /// Returns the player's load / burden as a percentage,
        /// usually in the range 0.0 - 3.0 (max 300% typically)
        /// </summary>
        private static float InqBurden(Player player)
        {
            var strength = (int)player.Strength.Current;

            var numAugs = player.AugmentationIncreasedCarryingCapacity;

            var capacity = EncumbranceSystem.EncumbranceCapacity(strength, numAugs);

            var encumbrance = player.EncumbranceVal ?? 0;

            return EncumbranceSystem.GetBurden(capacity, encumbrance);
        }

        public override bool CanMoveInto(WeenieObject mover)
        {
            var wo = WorldObject;

            if (wo is not House house)
            {
                log.LogError("{WorldObjectName} ({WorldObjectGuid}).CanMoveInto() - couldn't find house", wo?.Name, wo?.Guid);
                return true;
            }

            var rootHouse = house.RootHouse;

            if (rootHouse == null)
            {
                log.LogError("{WorldObjectName} ({WorldObjectGuid}).CanMoveInto() - couldn't find root house", wo.Name, wo.Guid);
                return true;
            }

            if ((mover as WorldObjectWeenie)?.WorldObject is not Player player)
            {
                log.LogError("{WorldObjectName} ({WorldObjectGuid}).CanMoveInto() - couldn't find player", wo.Name, wo.Guid);
                return true;
            }

            return rootHouse.HouseOwner == null || rootHouse.OpenStatus || rootHouse.HasPermission(player);
        }

        /// <summary>
        /// A spell projectile that is made touching its target hits it, unless the server has such projectiles ethereal.
        /// </summary>
        public override bool CollidesOnEntry()
        {
            var wo = WorldObject;

            if (wo is not SpellProjectile || PropertyManager.GetBool("spell_projectile_ethereal").Item)
                return false;

            // send initial CO as ethereal
            wo.SetProperty(PropertyBool.Ethereal, true);

            return true;
        }

        // sync location for initial CO
        public override void OnEnterWorldCell()
        {
            WorldObject.SyncLocation();
        }

        public override void OnObjectsVisible(List<PhysicsObj> objs)
        {
            if (!isPlayer || WorldObject is not Player player)
                return;

            if (DateTime.UtcNow - player.LastTeleportTime < TeleportCreateObjectDelay)
            {
                // the list is the physics' own, and is used again
                var newlyVisible = objs.ToArray();

                var actionChain = new ActionChain();
                actionChain.AddDelaySeconds(TeleportCreateObjectDelay.TotalSeconds);
                actionChain.AddAction(player, () =>
                {
                    foreach (var obj in newlyVisible)
                    {
                        var wo = obj.GetWorldObject();

                        if (wo != null)
                            player.TrackObject(wo, true);
                    }
                });
                actionChain.EnqueueChain();
            }
            else
            {
                foreach (var obj in objs)
                {
                    var wo = obj.GetWorldObject();

                    if (wo == null)
                        continue;

                    if (wo.Teleporting)
                    {
                        // ensure post-teleport position is sent
                        var actionChain = new ActionChain();
                        actionChain.AddDelayForOneTick();
                        actionChain.AddAction(player, () => player.TrackObject(wo));
                        actionChain.EnqueueChain();
                    }
                    else
                        player.TrackObject(wo);
                }
            }
        }

        public override void OnObjectVisible(PhysicsObj obj)
        {
            if (!isPlayer || WorldObject is not Player player)
                return;

            var wo = obj.GetWorldObject();

            if (wo == null)
                return;

            if (DateTime.UtcNow - player.LastTeleportTime < TeleportCreateObjectDelay)
            {
                var actionChain = new ActionChain();
                actionChain.AddDelaySeconds(TeleportCreateObjectDelay.TotalSeconds);
                actionChain.AddAction(player, () => player.TrackObject(wo, true));
                actionChain.EnqueueChain();
            }
            else if (wo.Teleporting)
            {
                // ensure post-teleport position is sent
                var actionChain = new ActionChain();
                actionChain.AddDelayForOneTick();
                actionChain.AddAction(player, () => player.TrackObject(wo));
                actionChain.EnqueueChain();
            }
            else
                player.TrackObject(wo);
        }

        /// <summary>
        /// Landblock.TickPhysics() updates an object that is not a Creature only while it can need an update.
        /// </summary>
        public override void OnActivated()
        {
            WorldObject?.QueuePhysicsWakeUp();
        }

        public override void OnMotionDone(uint motion, bool success)
        {
            WorldObject.HandleMotionDone(motion, success);
        }

        public override void OnMoveComplete(WeenieError status)
        {
            WorldObject.OnMoveComplete(status);
        }

        public override void InqCollisionProfile(ref ObjCollisionProfile profile)
        {
            var wo = WorldObject;

            if (wo == null)
                return;

            profile.ItemType = wo.ItemType;

            if (isCreature)
            {
                profile.Flags |= ObjCollisionProfileFlags.Creature;

                if (isPlayer)
                    profile.Flags |= ObjCollisionProfileFlags.Player;
            }
            else if (wo is Door)
                profile.Flags |= ObjCollisionProfileFlags.Door;

            if (wo.Attackable)
                profile.Flags |= ObjCollisionProfileFlags.Attackable;
        }

        public override void DoCollision(in ObjCollisionProfile profile, PhysicsObj target)
        {
            CollideWith(target);
        }

        public override void DoCollision(in AtkCollisionProfile profile, PhysicsObj target)
        {
            CollideWith(target);
        }

        private void CollideWith(PhysicsObj target)
        {
            var wo = WorldObject;

            if (wo == null)
                return;

            var targetWO = target.GetWorldObject();

            if (targetWO == null)
                return;

            // no collision with self
            if (wo.Guid.Equals(targetWO.Guid))
                return;

            wo.OnCollideObject(targetWO);
        }

        public override void DoCollision(EnvCollisionProfile profile)
        {
            var wo = WorldObject;

            if (wo == null)
                return;

            if (isPlayer && wo is Player player)
                player.HandleFallingDamage(profile);
            else
                wo.OnCollideEnvironment();
        }

        public override void DoCollisionEnd(uint targetId)
        {
            var wo = WorldObject;

            if (wo == null)
                return;

            var target = wo.CurrentLandblock?.GetObject(targetId);

            if (target != null)
                wo.OnCollideObjectEnd(target);
        }
    }
}
