using ACE.Entity.Models;

namespace ACE.Server.Network.Structure
{
    public class LayeredSpell
    {
        public ushort SpellId;
        public ushort Layer;

        public LayeredSpell() { }

        public LayeredSpell(ushort spellId, ushort layer)
        {
            SpellId = spellId;
            Layer = layer;
        }

        public LayeredSpell(PropertiesEnchantmentRegistry enchantment)
        {
            SpellId = (ushort)enchantment.SpellId;
            Layer = enchantment.LayerId;
        }
    }
}
