using System.Collections.Concurrent;
using System.Collections.Generic;

using ACE.DatLoader.FileTypes;

namespace ACE.Physics.Common
{
    public sealed partial class PhysicsData
    {
        private readonly ConcurrentDictionary<uint, Setup> setups = new ConcurrentDictionary<uint, Setup>();
        private readonly ConcurrentDictionary<uint, Setup> simpleSetups = new ConcurrentDictionary<uint, Setup>();

        public int SetupCount => setups.Count + simpleSetups.Count;

        /// <summary>
        /// The height in the world of each height value of a landblock.
        /// </summary>
        public List<float> LandHeightTable => PortalDat.RegionDesc.LandDefs.LandHeightTable;

        /// <summary>
        /// A setup the portal dat does not have comes back without parts.
        /// </summary>
        public Setup GetSetup(uint setupId)
        {
            if (setups.TryGetValue(setupId, out var setup))
                return setup;

            return setups.GetOrAdd(setupId, new Setup(PortalDat.ReadFromDat<SetupModel>(setupId)));
        }

        /// <summary>
        /// The setup of an object that is a single model.
        /// </summary>
        public Setup GetSimpleSetup(uint gfxObjId)
        {
            if (simpleSetups.TryGetValue(gfxObjId, out var setup))
                return setup;

            return simpleSetups.GetOrAdd(gfxObjId, new Setup(GetGfxObj(gfxObjId)));
        }
    }
}
