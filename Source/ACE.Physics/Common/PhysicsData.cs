using System;
using System.Collections.Concurrent;

using ACE.DatLoader;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The geometry that physics reads from the client's dat files: models and the shapes of cells, each made on first use and kept.<para />
    /// None of it changes once made, so one instance serves every world in the process, from any thread.
    /// </summary>
    public sealed partial class PhysicsData
    {
        private readonly ConcurrentDictionary<uint, GfxObj> gfxObjs = new ConcurrentDictionary<uint, GfxObj>();
        private readonly ConcurrentDictionary<(uint EnvironmentId, uint CellStructureId), CellStruct> cellStructs = new ConcurrentDictionary<(uint, uint), CellStruct>();

        public PortalDatDatabase PortalDat { get; }

        public CellDatDatabase CellDat { get; }

        public PhysicsData(PortalDatDatabase portalDat, CellDatDatabase cellDat)
        {
            PortalDat = portalDat ?? throw new ArgumentNullException(nameof(portalDat));
            CellDat = cellDat ?? throw new ArgumentNullException(nameof(cellDat));
        }

        public int GfxObjCount => gfxObjs.Count;

        public int CellStructCount => cellStructs.Count;

        /// <summary>
        /// A model the portal dat does not have comes back empty: nothing to collide with and no extent.
        /// </summary>
        public GfxObj GetGfxObj(uint gfxObjId)
        {
            if (gfxObjs.TryGetValue(gfxObjId, out var gfxObj))
                return gfxObj;

            return gfxObjs.GetOrAdd(gfxObjId, new GfxObj(PortalDat.ReadFromDat<DatLoader.FileTypes.GfxObj>(gfxObjId)));
        }

        /// <summary>
        /// The cell structure of an indoor cell, or null when the cell names no environment or one without that structure.
        /// </summary>
        public CellStruct FindCellStruct(uint environmentId, uint cellStructureId)
        {
            if (environmentId == 0)
                return null;

            if (cellStructs.TryGetValue((environmentId, cellStructureId), out var cellStruct))
                return cellStruct;

            var environment = PortalDat.ReadFromDat<DatLoader.FileTypes.Environment>(environmentId);

            if (environment.Cells == null || !environment.Cells.ContainsKey(cellStructureId))
                return null;

            return GetCellStruct(environmentId, cellStructureId);
        }

        /// <exception cref="System.Collections.Generic.KeyNotFoundException">The environment has no cell structure of that number.</exception>
        public CellStruct GetCellStruct(uint environmentId, uint cellStructureId)
        {
            var key = (environmentId, cellStructureId);

            if (cellStructs.TryGetValue(key, out var cellStruct))
                return cellStruct;

            var environment = PortalDat.ReadFromDat<DatLoader.FileTypes.Environment>(environmentId);

            return cellStructs.GetOrAdd(key, new CellStruct(environment.Cells[cellStructureId]));
        }
    }
}
