using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What an object learns about another object it has run into.
    /// </summary>
    public class ObjCollisionProfile
    {
        /// <summary>
        /// The id of the other object.
        /// </summary>
        public uint Id;

        /// <summary>
        /// The speed of this object against the other.
        /// </summary>
        public Vector3 Velocity;

        public uint Wcid;
        public ItemType ItemType;
        public ObjCollisionProfileFlags Flags;

        public ObjCollisionProfile()
        {
        }

        public ObjCollisionProfile(uint id, Vector3 velocity, bool missile, bool contact, bool myContact)
        {
            Id = id;
            Velocity = velocity;

            if (missile)
                Flags |= ObjCollisionProfileFlags.Missile;

            if (contact)
                Flags |= ObjCollisionProfileFlags.Contact;

            if (myContact)
                Flags |= ObjCollisionProfileFlags.MyContact;
        }
    }
}
