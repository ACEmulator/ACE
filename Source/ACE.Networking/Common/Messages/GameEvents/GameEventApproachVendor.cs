using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What a vendor has and how it trades, sent when the character opens its shop and when the shop changes.
    /// </summary>
    /// <param name="Items">What it has for sale, each with its description.</param>
    public readonly record struct GameEventApproachVendor(uint VendorId, VendorProfile Profile, IReadOnlyList<ItemProfile> Items) : IGameEvent<GameEventApproachVendor>
    {
        public static GameEventType EventType => GameEventType.ApproachVendor;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(VendorId);
            Profile.Write(ref writer);
            writer.WriteList(Items);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventApproachVendor message)
        {
            var vendorId = reader.ReadUInt32();
            var profile = VendorProfile.Read(ref reader);
            var items = reader.ReadList<ItemProfile>();

            message = new GameEventApproachVendor(vendorId, profile, items);

            return !reader.Failed;
        }
    }
}
