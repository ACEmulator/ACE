using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The friends of the player's character, or a change to one of them.
    /// </summary>
    /// <param name="Friends">All of them, or the one that changed.</param>
    public readonly record struct GameEventFriendsListUpdate(IReadOnlyList<FriendData> Friends, FriendsUpdateType UpdateType) : IGameEvent<GameEventFriendsListUpdate>
    {
        public static GameEventType EventType => GameEventType.FriendsListUpdate;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteList(Friends);
            writer.WriteUInt32((uint)UpdateType);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFriendsListUpdate message)
        {
            var friends = reader.ReadList<FriendData>();
            var updateType = (FriendsUpdateType)reader.ReadUInt32();

            message = new GameEventFriendsListUpdate(friends, updateType);

            return !reader.Failed;
        }
    }
}
