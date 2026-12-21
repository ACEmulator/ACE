using System;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An object and how many of it, in a sale: what a player buys or sells, and what a vendor has.<para />
    /// A vendor's list tells of each object as well, since the client knows nothing of what is in a shop.<para />
    /// retail: ItemProfile::Pack, ItemProfile::UnPack
    /// </summary>
    /// <param name="Amount">How many of a stack, sent in 24 bits. -1 is a supply without end.</param>
    /// <param name="Description">What the object is, or null to not send it.</param>
    public readonly record struct ItemProfile(int Amount, uint ObjectId, WeenieDescription? Description) : IMessageStructure<ItemProfile>
    {
        public const int MinAmount = -0x800000;

        public const int MaxAmount = 0x7FFFFF;

        // Above the amount: -1 when a description follows. 1 is for an older description, which is refused.
        private const uint WithDescription = 0xFF;

        public static int MinSize => 8;

        public ItemProfile(int amount, uint objectId) : this(amount, objectId, null)
        {
        }

        /// <exception cref="ArgumentOutOfRangeException">The amount doesn't fit in 24 bits.</exception>
        public void Write(ref MessageWriter writer)
        {
            if (Amount < MinAmount || Amount > MaxAmount)
                throw new ArgumentOutOfRangeException(nameof(Amount), Amount, "The amount of an item is sent in 24 bits.");

            writer.WriteUInt32(((Description != null ? WithDescription : 0) << 24) | ((uint)Amount & 0xFFFFFF));
            writer.WriteUInt32(ObjectId);

            if (Description != null)
                Description.GetValueOrDefault().Write(ref writer);
        }

        public static ItemProfile Read(ref MessageReader reader)
        {
            var packed = reader.ReadUInt32();
            var objectId = reader.ReadUInt32();

            // The amount has its sign in bit 23
            var amount = (int)(packed << 8) >> 8;
            var kind = packed >> 24;

            if (kind == WithDescription)
                return new ItemProfile(amount, objectId, WeenieDescription.Read(ref reader));

            if (kind != 0)
                reader.Fail();

            return new ItemProfile(amount, objectId, null);
        }
    }
}
