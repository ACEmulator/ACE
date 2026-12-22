using ACE.DatLoader.FileTypes;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ACE.DatLoader.Entity
{

    public class SpellSet : IUnpackable, IPackable
    {
        // uint key is the total combined item level of all the equipped pieces in the set
        // client calls this m_PieceCount
        public SortedDictionary<uint, SpellSetTiers> SpellSetTiers { get; set; } = new SortedDictionary<uint, SpellSetTiers>();
        public ushort SpellSetTiersBucketSize { get; set; }

        public uint HighestTier { get; set; } = 0;

        public SortedDictionary<uint, SpellSetTiers> SpellSetTiersNoGaps { get; set; } = new SortedDictionary<uint, SpellSetTiers>();

        public void Unpack(BinaryReader reader)
        {
            SpellSetTiersBucketSize = SpellSetTiers.UnpackPackedHashTable(reader);

            HighestTier = SpellSetTiers.Keys.LastOrDefault();

            SpellSetTiers lastSpellSetTier = null;

            for (uint i = 0; i <= HighestTier; i++)
            {
                if (SpellSetTiers.TryGetValue(i, out var spellSetTiers))
                    lastSpellSetTier = spellSetTiers;

                if (lastSpellSetTier != null)
                    SpellSetTiersNoGaps.Add(i, lastSpellSetTier);
            }
        }

        public void Pack(BinaryWriter writer)
        {
            SpellSetTiers.PackPackedHashTable(writer, SpellSetTiersBucketSize);
        }
    }
}
