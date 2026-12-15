using System;
using System.Collections.Generic;
using System.Numerics;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A node of a BSP tree: a plane that splits space, with the nodes for each side of it, or a leaf with the polygons that lie there.<para />
    /// Physics uses two kinds of tree. A physics tree is what an object or a cell collides with: every node has a bounding sphere and
    /// the leaves hold polygons. A cell tree tells whether something is inside a cell: its nodes have a plane and nothing else.<para />
    /// A node does not change once it is made.
    /// </summary>
    public sealed class BspNode
    {
        private static readonly Polygon[] NoPolygons = Array.Empty<Polygon>();

        /// <summary>
        /// Around everything below this node. A cell tree has none.
        /// </summary>
        public readonly Sphere Sphere;

        public readonly Plane SplittingPlane;

        public readonly BspNode PosNode;

        public readonly BspNode NegNode;

        public readonly bool IsLeaf;

        /// <summary>
        /// A leaf's polygons. Empty for a leaf in the open, and for a node that is not a leaf.
        /// </summary>
        public readonly Polygon[] Polygons;

        public readonly int LeafIndex;

        /// <summary>
        /// Whether a leaf with polygons is the inside of something solid.
        /// </summary>
        public readonly bool Solid;

        /// <param name="polygons">The polygons that the tree's leaves name, by their number.</param>
        public BspNode(DatLoader.Entity.BSPNode node, Dictionary<ushort, Polygon> polygons)
        {
            if (node.Sphere != null)
                Sphere = new Sphere(node.Sphere);

            if (node.SplittingPlane != null)
                SplittingPlane = node.SplittingPlane.ToNumerics();

            Polygons = NoPolygons;

            if (node is DatLoader.Entity.BSPLeaf leaf)
            {
                IsLeaf = true;
                LeafIndex = leaf.LeafIndex;
                Solid = leaf.Solid == 1;

                if (leaf.InPolys != null && leaf.InPolys.Count > 0)
                {
                    Polygons = new Polygon[leaf.InPolys.Count];

                    for (var i = 0; i < Polygons.Length; i++)
                        Polygons[i] = polygons[leaf.InPolys[i]];
                }
            }

            if (node.PosNode != null)
                PosNode = new BspNode(node.PosNode, polygons);

            if (node.NegNode != null)
                NegNode = new BspNode(node.NegNode, polygons);
        }

        /// <summary>
        /// For a cell tree: false when the box lies wholly behind one of the cell's planes.
        /// </summary>
        public bool BoxIntersectsCellBsp(in BBox box)
        {
            Span<Vector3> corners = stackalloc Vector3[BBox.CornerCount];
            box.GetCorners(corners);

            for (var node = this; node != null; node = node.PosNode)
            {
                var dist = Vector3.Dot(box.Min, node.SplittingPlane.Normal) + node.SplittingPlane.D;

                if (dist >= -PhysicsGlobals.Epsilon)
                    continue;

                if (AllBehind(node.SplittingPlane, corners))
                    return false;
            }

            return true;
        }

        private static bool AllBehind(Plane plane, ReadOnlySpan<Vector3> corners)
        {
            foreach (var corner in corners)
            {
                if (plane.GetSide(corner) != Side.Behind)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Moves a sphere back along a movement onto the walkable polygons it touches, one after the other.
        /// </summary>
        /// <param name="walkInterp">How much of the step is left.</param>
        /// <param name="walkableAllowance">The least a polygon's normal may point up for it to be walked on.</param>
        /// <param name="polygon">The last polygon the sphere was moved onto.</param>
        public void FindWalkable(ref float walkInterp, float walkableAllowance, ref Sphere validPos, ref Polygon polygon, Vector3 movement, Vector3 up, ref bool changed)
        {
            if (IsLeaf)
            {
                if (Polygons.Length == 0 || !Sphere.Intersects(validPos))
                    return;

                foreach (var leafPolygon in Polygons)
                {
                    if (leafPolygon.WalkableHitsSphere(walkableAllowance, validPos, up) && leafPolygon.AdjustSphereToPlane(ref walkInterp, ref validPos, movement))
                    {
                        changed = true;
                        polygon = leafPolygon;
                    }
                }

                return;
            }

            if (!Sphere.Intersects(validPos))
                return;

            var dist = Vector3.Dot(SplittingPlane.Normal, validPos.Center) + SplittingPlane.D;
            var reach = validPos.Radius - PhysicsGlobals.Epsilon;

            if (dist >= reach)
            {
                PosNode.FindWalkable(ref walkInterp, walkableAllowance, ref validPos, ref polygon, movement, up, ref changed);
                return;
            }

            if (dist <= -reach)
            {
                NegNode.FindWalkable(ref walkInterp, walkableAllowance, ref validPos, ref polygon, movement, up, ref changed);
                return;
            }

            PosNode.FindWalkable(ref walkInterp, walkableAllowance, ref validPos, ref polygon, movement, up, ref changed);
            NegNode.FindWalkable(ref walkInterp, walkableAllowance, ref validPos, ref polygon, movement, up, ref changed);
        }

        /// <summary>
        /// Whether a sphere touches a walkable polygon that is big enough under it to stand on.
        /// </summary>
        public bool HitsWalkable(float walkableAllowance, in Sphere validPos, Vector3 up)
        {
            if (IsLeaf)
            {
                if (Polygons.Length == 0 || !Sphere.Intersects(validPos))
                    return false;

                foreach (var leafPolygon in Polygons)
                {
                    if (leafPolygon.WalkableHitsSphere(walkableAllowance, validPos, up) && leafPolygon.CheckSmallWalkable(validPos, up))
                        return true;
                }

                return false;
            }

            if (!Sphere.Intersects(validPos))
                return false;

            var dist = Vector3.Dot(SplittingPlane.Normal, validPos.Center) + SplittingPlane.D;
            var reach = validPos.Radius - PhysicsGlobals.Epsilon;

            if (dist >= reach)
                return PosNode.HitsWalkable(walkableAllowance, validPos, up);

            if (dist <= -reach)
                return NegNode.HitsWalkable(walkableAllowance, validPos, up);

            if (PosNode.HitsWalkable(walkableAllowance, validPos, up))
                return true;

            if (NegNode.HitsWalkable(walkableAllowance, validPos, up))
                return true;

            return false;
        }

        /// <summary>
        /// For a cell tree: whether a point lies in front of every plane of the cell.
        /// </summary>
        public bool PointInsideCellBsp(Vector3 point)
        {
            for (var node = this; ; node = node.PosNode)
            {
                if (node.SplittingPlane.GetSide(point) == Side.Behind)
                    return false;

                if (node.PosNode == null)
                    return true;
            }
        }

        public bool PointIntersectsSolid(Vector3 point)
        {
            var node = this;

            while (!node.IsLeaf)
            {
                if (Vector3.Dot(point, node.SplittingPlane.Normal) + node.SplittingPlane.D > 0.0f)
                    node = node.PosNode;
                else
                    node = node.NegNode;
            }

            return node.Polygons.Length != 0;
        }

        /// <summary>
        /// For a cell tree: how much of a sphere is inside the cell.
        /// </summary>
        public BoundingType SphereIntersectsCellBsp(Vector3 center, float radius)
        {
            var dist = Vector3.Dot(SplittingPlane.Normal, center) + SplittingPlane.D;
            var checkRad = radius + 0.01f;

            if (dist <= -checkRad)
                return BoundingType.Outside;

            if (dist >= checkRad)
            {
                if (PosNode != null)
                    return PosNode.SphereIntersectsCellBsp(center, radius);
                else
                    return BoundingType.EntirelyInside;
            }

            if (PosNode != null)
                return PosNode.SphereIntersectsCellBsp(center, radius) != BoundingType.Outside ? BoundingType.PartiallyInside : BoundingType.Outside;

            return BoundingType.PartiallyInside;
        }

        /// <summary>
        /// Whether a moving sphere touches a polygon that faces against its movement.
        /// </summary>
        /// <param name="polygon">Set to a polygon that the sphere touches, also when the polygon faces the other way and the answer is no.</param>
        public bool SphereIntersectsPoly(in Sphere checkPos, Vector3 movement, ref Polygon polygon, ref Vector3 contactPoint)
        {
            if (IsLeaf)
            {
                if (Polygons.Length == 0 || !Sphere.Intersects(checkPos))
                    return false;

                foreach (var leafPolygon in Polygons)
                {
                    if (leafPolygon.PosHitsSphere(checkPos, movement, ref contactPoint, ref polygon))
                        return true;
                }

                return false;
            }

            if (!Sphere.Intersects(checkPos))
                return false;

            var dist = Vector3.Dot(SplittingPlane.Normal, checkPos.Center) + SplittingPlane.D;
            var reach = checkPos.Radius - PhysicsGlobals.Epsilon;

            if (dist >= reach)
                return PosNode.SphereIntersectsPoly(checkPos, movement, ref polygon, ref contactPoint);

            if (dist <= -reach)
                return NegNode.SphereIntersectsPoly(checkPos, movement, ref polygon, ref contactPoint);

            if (PosNode != null && PosNode.SphereIntersectsPoly(checkPos, movement, ref polygon, ref contactPoint))
                return true;

            if (NegNode != null && NegNode.SphereIntersectsPoly(checkPos, movement, ref polygon, ref contactPoint))
                return true;

            return false;
        }

        /// <summary>
        /// Whether a sphere touches a polygon, or has its centre inside something solid.
        /// </summary>
        /// <param name="centerCheck">Whether a centre in a solid leaf counts.</param>
        public bool SphereIntersectsSolid(in Sphere checkPos, bool centerCheck)
        {
            if (IsLeaf)
            {
                if (Polygons.Length == 0)
                    return false;

                if (centerCheck && Solid)
                    return true;

                if (!Sphere.Intersects(checkPos))
                    return false;

                foreach (var leafPolygon in Polygons)
                {
                    if (leafPolygon.HitsSphere(checkPos))
                        return true;
                }

                return false;
            }

            if (!Sphere.Intersects(checkPos))
                return false;

            var dist = Vector3.Dot(SplittingPlane.Normal, checkPos.Center) + SplittingPlane.D;
            var reach = checkPos.Radius - PhysicsGlobals.Epsilon;

            if (dist >= reach)
                return PosNode.SphereIntersectsSolid(checkPos, centerCheck);

            if (dist <= -reach)
                return NegNode.SphereIntersectsSolid(checkPos, centerCheck);

            if (dist < 0.0f)
            {
                if (PosNode.SphereIntersectsSolid(checkPos, false))
                    return true;

                return NegNode.SphereIntersectsSolid(checkPos, centerCheck);
            }
            else
            {
                if (PosNode.SphereIntersectsSolid(checkPos, centerCheck))
                    return true;

                return NegNode.SphereIntersectsSolid(checkPos, false);
            }
        }

        /// <summary>
        /// As <see cref="SphereIntersectsSolid"/>, for a sphere that is being placed: it also gives the polygon that was hit,
        /// and whether the centre is inside something solid.
        /// </summary>
        /// <param name="radius">The reach to split by. It grows from one try to the next, and the sphere's own radius does not.</param>
        public bool SphereIntersectsSolidPoly(in Sphere checkPos, float radius, ref bool centerSolid, ref Polygon hitPoly, bool centerCheck)
        {
            if (IsLeaf)
            {
                if (Polygons.Length == 0)
                    return false;

                if (centerCheck && Solid)
                    centerSolid = true;

                if (!Sphere.Intersects(checkPos))
                    return centerSolid;

                foreach (var leafPolygon in Polygons)
                {
                    if (leafPolygon.HitsSphere(checkPos))
                    {
                        hitPoly = leafPolygon;
                        return true;
                    }
                }

                return centerSolid;
            }

            if (!Sphere.Intersects(checkPos))
                return false;

            var dist = Vector3.Dot(SplittingPlane.Normal, checkPos.Center) + SplittingPlane.D;
            var reach = radius - PhysicsGlobals.Epsilon;

            if (dist >= reach)
                return PosNode.SphereIntersectsSolidPoly(checkPos, radius, ref centerSolid, ref hitPoly, centerCheck);

            if (dist <= -reach)
                return NegNode.SphereIntersectsSolidPoly(checkPos, radius, ref centerSolid, ref hitPoly, centerCheck);

            if (dist <= 0.0f)
            {
                NegNode.SphereIntersectsSolidPoly(checkPos, radius, ref centerSolid, ref hitPoly, centerCheck);

                if (hitPoly != null)
                    return centerSolid;

                return PosNode.SphereIntersectsSolidPoly(checkPos, radius, ref centerSolid, ref hitPoly, false);
            }
            else
            {
                PosNode.SphereIntersectsSolidPoly(checkPos, radius, ref centerSolid, ref hitPoly, centerCheck);

                if (hitPoly != null)
                    return centerSolid;

                return NegNode.SphereIntersectsSolidPoly(checkPos, radius, ref centerSolid, ref hitPoly, false);
            }
        }
    }
}
