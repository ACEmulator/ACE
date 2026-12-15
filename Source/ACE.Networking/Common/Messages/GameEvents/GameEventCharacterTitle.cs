using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The titles that the player's character has.<para />
    /// retail: CharacterTitleTable::Pack
    /// </summary>
    /// <param name="Version">Of the list. Always 1.</param>
    /// <param name="DisplayTitle">The one that the character shows.</param>
    /// <param name="Titles">Every one that it has, each a CharacterTitle.</param>
    public readonly record struct GameEventCharacterTitle(uint Version, CharacterTitle DisplayTitle, IReadOnlyList<uint> Titles) : IGameEvent<GameEventCharacterTitle>
    {
        public static GameEventType EventType => GameEventType.CharacterTitle;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Version);
            writer.WriteUInt32((uint)DisplayTitle);
            writer.WriteUInt32List(Titles);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCharacterTitle message)
        {
            var version = reader.ReadUInt32();
            var displayTitle = (CharacterTitle)reader.ReadUInt32();
            var titles = reader.ReadUInt32List();

            message = new GameEventCharacterTitle(version, displayTitle, titles);

            return !reader.Failed;
        }
    }
}
