using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What the physics asks the host about an object, and tells the host about it. A host derives its own.
    /// The answers given here are those of an object the host knows nothing about, such as one from the dat files.
    /// </summary>
    public abstract class WeenieObject
    {
        /// <summary>
        /// The weenie of an object that has none of its own.
        /// </summary>
        public static readonly WeenieObject None = new NoWeenie();

        public virtual string Name => "NULL";

        public virtual bool IsPlayer => false;

        public virtual bool IsCreature => false;

        /// <summary>
        /// Whether the object is a creature that attacks. A player and a combat pet are none.
        /// </summary>
        public virtual bool IsMonster => false;

        public virtual bool IsCombatPet => false;

        /// <summary>
        /// The factions of a creature. A monster of a faction attacks the monsters of the others.
        /// </summary>
        public virtual FactionBits Faction1Bits => FactionBits.None;

        /// <summary>
        /// The kind of creature this creature attacks, if any.
        /// </summary>
        public virtual CreatureType? FoeType => null;

        /// <summary>
        /// The kind of creature the object is. None for an object that <see cref="IsStale"/>.
        /// </summary>
        public virtual CreatureType? CreatureType => null;

        public virtual PlayerKillerStatus PlayerKillerStatus => PlayerKillerStatus.Undef;

        /// <summary>
        /// Whether the host's object no longer exists though others still know its physics object.
        /// A server whose objects can be freed while they are known answers this, and the entries are dropped when they are met.
        /// </summary>
        public virtual bool IsStale => false;

        public bool IsFactionMob => IsMonster && Faction1Bits != FactionBits.None;

        public bool SameFaction(PhysicsObj obj)
        {
            return (Faction1Bits & obj.WeenieObj.Faction1Bits) != 0;
        }

        /// <summary>
        /// Whether one of the two is the kind of creature the other attacks.
        /// </summary>
        public bool PotentialFoe(PhysicsObj obj)
        {
            var its = obj.WeenieObj;

            return FoeType != null && FoeType == its.CreatureType || its.FoeType != null && its.FoeType == CreatureType;
        }

        /// <summary>
        /// A chest or the like: it is put where it is told to be, without a search for room.
        /// </summary>
        public virtual bool IsStorage => false;

        /// <summary>
        /// A corpse is put where it is told to be, as storage is.
        /// </summary>
        public virtual bool IsCorpse => false;

        /// <summary>
        /// Whether other players cannot walk through this player.
        /// </summary>
        public virtual bool IsImpenetrable => false;

        public virtual bool IsPK => false;

        public virtual bool IsPKLite => false;

        /// <summary>
        /// Whether the object is on its way to another place and its position is not to be simulated until it arrives.
        /// </summary>
        public virtual bool IsTeleporting => false;

        /// <summary>
        /// Whether the object ignores the rule of who may enter a restricted cell.
        /// </summary>
        public virtual bool CanBypassMoveRestrictions => false;

        /// <summary>
        /// Whether the player's own client said it stood on the ground when it last reported its position.
        /// </summary>
        public virtual bool LastContact => false;

        /// <summary>
        /// How fast the object runs, as a multiple of the speed of the run animation.
        /// </summary>
        /// <returns>false if the host has no rate for it: the rate of its last run is then taken.</returns>
        public virtual bool InqRunRate(ref float rate)
        {
            rate = (float)MovementSystem.GetRunRate(0.0f, 0, 1.0f);

            return true;
        }

        /// <summary>
        /// The speed upwards that a jump of this extent, from 0 to 1, gives the object.
        /// </summary>
        /// <returns>false if the object does not jump.</returns>
        public virtual bool InqJumpVelocity(float extent, out float velocityZ)
        {
            velocityZ = 0.0f;

            return false;
        }

        /// <summary>
        /// Whether the object's load lets it jump.
        /// </summary>
        public virtual bool CanJump(float extent)
        {
            return true;
        }

        /// <summary>
        /// What a jump costs. A cost of 0 refuses the jump, and that is the answer given here, as ACE.Server's physics gives it:
        /// a server lets its players' clients decide their jumps.
        /// </summary>
        public virtual float JumpStaminaCost(float extent, int staminaCost)
        {
            return 0;
        }

        /// <summary>
        /// Asked of the object that restricts a cell: whether the mover may enter.
        /// </summary>
        public virtual bool CanMoveInto(WeenieObject mover)
        {
            return true;
        }

        /// <summary>
        /// Called when the object is put in the world and touches other objects there.
        /// </summary>
        /// <returns>Whether those collisions are to be reported.</returns>
        public virtual bool CollidesOnEntry()
        {
            return false;
        }

        /// <summary>
        /// Whether the object, when it enters the world as a missile, may be moved aside to find room.
        /// </summary>
        public virtual bool SlidesOnEntry => false;

        /// <summary>
        /// Called when the object has entered its first cell on the way into the world, before others are told of it.
        /// </summary>
        public virtual void OnEnterWorldCell()
        {
        }

        /// <summary>
        /// Called when the object is in another cell than before: when it enters the world, and when it moves from one cell into the next.
        /// In a server's world the tables of who sees whom are up to date by then.
        /// </summary>
        public virtual void OnCellChanged()
        {
        }

        /// <summary>
        /// Called for a player, in a server's world, when it has changed cell and sees objects it did not know.
        /// </summary>
        /// <param name="objs">The objects, in the order in which they were found. The list is the library's: copy what is kept.</param>
        public virtual void OnObjectsVisible(List<PhysicsObj> objs)
        {
        }

        /// <summary>
        /// Called for a player, in a server's world, when an object it did not know has moved into its sight.
        /// </summary>
        public virtual void OnObjectVisible(PhysicsObj obj)
        {
        }

        /// <summary>
        /// Called when an object that was at rest starts to move or to animate.
        /// </summary>
        public virtual void OnActivated()
        {
        }

        public virtual void OnMotionDone(uint motion, bool success)
        {
        }

        public virtual void OnMoveComplete(ACE.Entity.Enum.WeenieError status)
        {
        }

        /// <summary>
        /// Fills in what the object is, for the object that has run into it.
        /// </summary>
        public virtual void InqCollisionProfile(ref ObjCollisionProfile profile)
        {
        }

        /// <summary>
        /// Called when the object has hit another object.
        /// </summary>
        public virtual void DoCollision(in ObjCollisionProfile profile, PhysicsObj target)
        {
        }

        /// <summary>
        /// Called when the object, a missile, has hit another object.
        /// </summary>
        public virtual void DoCollision(in AtkCollisionProfile profile, PhysicsObj target)
        {
        }

        /// <summary>
        /// Called when the object has hit the ground, a wall, or an object that does not move.
        /// </summary>
        public virtual void DoCollision(EnvCollisionProfile profile)
        {
        }

        /// <summary>
        /// Called when the object no longer touches another object.
        /// </summary>
        public virtual void DoCollisionEnd(uint targetId)
        {
        }

        private sealed class NoWeenie : WeenieObject
        {
        }
    }
}
