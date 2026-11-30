using System.Collections.Concurrent;

using ACE.Server.Physics.Common;

namespace ACE.Server.Physics.Entity
{
    public static class CellStructCache
    {
        private static readonly ConcurrentDictionary<(uint environmentID, uint cellStructureID), CellStruct> CellStructs = new ConcurrentDictionary<(uint environmentID, uint cellStructureID), CellStruct>();

        public static int Count => CellStructs.Count;

        public static void Clear()
        {
            CellStructs.Clear();
        }

        public static CellStruct Get(uint environmentID, uint cellStructureID, DatLoader.Entity.CellStruct cellStruct)
        {
            var key = (environmentID, cellStructureID);

            if (CellStructs.TryGetValue(key, out var result))
                return result;

            return CellStructs.GetOrAdd(key, new CellStruct(cellStruct));
        }
    }
}
