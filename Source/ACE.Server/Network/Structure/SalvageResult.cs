using System.Collections.Generic;
using ACE.Entity.Enum;
using ACE.Server.Entity;

namespace ACE.Server.Network.Structure
{
    public class SalvageResult
    {
        public MaterialType MaterialType;
        public double Workmanship;
        public uint Units;

        public SalvageResult(SalvageMessage message)
        {
            MaterialType = message.MaterialType;
            Workmanship = message.Workmanship / message.NumItemsInMaterial;
            Units = message.Amount;
        }
    }
}
