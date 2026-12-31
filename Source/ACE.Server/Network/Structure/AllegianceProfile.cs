using ACE.Server.Entity;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.Structure
{
    public class AllegianceProfile
    {
        public Allegiance Allegiance;
        public AllegianceNode Node;

        public AllegianceProfile(Allegiance allegiance, AllegianceNode node)
        {
            Allegiance = allegiance;
            Node = node;
        }
    }
}
