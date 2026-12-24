using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What physics needs of a cell structure, the shape of an indoor cell: the tree to collide with, the tree that tells what is inside,
    /// and the polygons of its portals to other cells.<para />
    /// It is made once from an environment of the portal dat and shared by every cell of that shape.
    /// </summary>
    public sealed class CellStruct
    {
        private readonly DatLoader.Entity.CellStruct dat;

        // Of the polygons that are drawn, physics reads the ones that are portals. They are made here when first asked for.
        private readonly ConcurrentDictionary<ushort, Polygon> polygons = new ConcurrentDictionary<ushort, Polygon>();

        /// <summary>
        /// The portal polygons, in the structure's order.
        /// </summary>
        public readonly Polygon[] Portals;

        public readonly BspTree PhysicsBsp;

        public readonly BspTree CellBsp;

        public CellStruct(DatLoader.Entity.CellStruct cellStruct)
        {
            dat = cellStruct;

            Portals = new Polygon[cellStruct.Portals.Count];

            for (var i = 0; i < Portals.Length; i++)
                Portals[i] = GetPolygon(cellStruct.Portals[i]);

            var physicsPolygons = new Dictionary<ushort, Polygon>(cellStruct.PhysicsPolygons.Count);

            foreach (var kvp in cellStruct.PhysicsPolygons)
                physicsPolygons.Add(kvp.Key, new Polygon(kvp.Key, kvp.Value, cellStruct.VertexArray));

            if (cellStruct.CellBSP != null)
                CellBsp = new BspTree(cellStruct.CellBSP, physicsPolygons);

            if (cellStruct.PhysicsBSP != null)
                PhysicsBsp = new BspTree(cellStruct.PhysicsBSP, physicsPolygons);
        }

        /// <summary>
        /// One of the polygons that are drawn, by its number. A cell's portal names its polygon this way.
        /// </summary>
        /// <exception cref="KeyNotFoundException">The structure has no polygon of that number.</exception>
        public Polygon GetPolygon(ushort polygonId)
        {
            if (polygons.TryGetValue(polygonId, out var polygon))
                return polygon;

            return polygons.GetOrAdd(polygonId, new Polygon(polygonId, dat.Polygons[polygonId], dat.VertexArray));
        }

        public bool BoxIntersectsCell(in BBox bbox)
        {
            return CellBsp.BoxIntersectsCellBsp(bbox);
        }

        public BoundingType SphereIntersectsCell(in Sphere sphere)
        {
            return CellBsp.SphereIntersectsCellBsp(sphere);
        }

        public BoundingType SphereIntersectsCell(Vector3 center, float radius)
        {
            return CellBsp.SphereIntersectsCellBsp(center, radius);
        }

        public bool PointInCell(Vector3 point)
        {
            return CellBsp.PointInsideCellBsp(point);
        }
    }
}
