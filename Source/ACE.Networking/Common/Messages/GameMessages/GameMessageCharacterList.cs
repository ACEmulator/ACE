using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The characters of the account, sent when a client has logged in and whenever the list changes.<para />
    /// retail: LoginCharacterSet::Pack
    /// </summary>
    /// <param name="SlotCount">How many characters the account may have.</param>
    public readonly record struct GameMessageCharacterList(
        uint Status,
        IReadOnlyList<CharacterIdentity> Characters,
        IReadOnlyList<CharacterIdentity> DeletedCharacters,
        uint SlotCount,
        string AccountName,
        bool UseTurbineChat,
        bool HasThroneOfDestiny) : IGameMessage<GameMessageCharacterList>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterList;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Status);
            writer.WriteList(Characters);
            writer.WriteList(DeletedCharacters);
            writer.WriteUInt32(SlotCount);
            writer.WriteString16(AccountName);
            writer.WriteUInt32((uint)(UseTurbineChat ? 1 : 0));
            writer.WriteUInt32((uint)(HasThroneOfDestiny ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterList message)
        {
            var status = reader.ReadUInt32();
            var characters = reader.ReadList<CharacterIdentity>();
            var deletedCharacters = reader.ReadList<CharacterIdentity>();
            var slotCount = reader.ReadUInt32();
            var accountName = reader.ReadString16();
            var useTurbineChat = reader.ReadUInt32() != 0;
            var hasThroneOfDestiny = reader.ReadUInt32() != 0;

            message = new GameMessageCharacterList(status, characters, deletedCharacters, slotCount, accountName, useTurbineChat, hasThroneOfDestiny);

            return !reader.Failed;
        }
    }
}
