using ACE.Database.Models.Shard;

namespace ACE.Server.Network.Structure
{
    public class Shortcut
    {
        public uint Index;          // position on shortcut bar
        public uint ObjectId;
        public LayeredSpell Spell;  // unused?

        public Shortcut() { }

        public Shortcut(uint objectId, uint index)
        {
            Index = index;
            ObjectId = objectId;
            Spell = new LayeredSpell();
        }

        public Shortcut(CharacterPropertiesShortcutBar shortcut)
        {
            Index = shortcut.ShortcutBarIndex - 1;
            ObjectId = shortcut.ShortcutObjectId;
            Spell = new LayeredSpell();
        }
    }
}
