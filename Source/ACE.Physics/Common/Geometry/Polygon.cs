using System;
using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A flat polygon of a model, of a cell or of the terrain, with the plane it lies in. It does not change once it is made.
    /// </summary>
    public sealed class Polygon
    {
        public readonly Vector3[] Vertices;

        public readonly CullMode SidesType;

        public readonly Plane Plane;

        /// <summary>
        /// Its number among the polygons it was read with, or among a landblock's terrain polygons.
        /// </summary>
        public readonly int PolyId;

        public int NumPoints => Vertices.Length;

        public Polygon(int polyId, Vector3[] vertices, CullMode sidesType)
        {
            PolyId = polyId;
            Vertices = vertices;
            SidesType = sidesType;
            Plane = MakePlane(vertices);
        }

        public Polygon(int polyId, DatLoader.Entity.Polygon polygon, DatLoader.Entity.CVertexArray vertexArray)
        {
            PolyId = polyId;
            SidesType = polygon.SidesType;

            Vertices = new Vector3[polygon.VertexIds.Count];

            for (var i = 0; i < Vertices.Length; i++)
                Vertices[i] = vertexArray.Vertices[(ushort)polygon.VertexIds[i]].Origin;

            Plane = MakePlane(Vertices);
        }

        private static Plane MakePlane(Vector3[] vertices)
        {
            var normal = Vector3.Zero;

            for (int i = vertices.Length - 2, spreadIdx = 1; i > 0; i--)
            {
                var v1 = vertices[spreadIdx++] - vertices[0];
                var v2 = vertices[spreadIdx] - vertices[0];

                normal += Vector3.Cross(v1, v2);
            }

            normal = Vector3.Normalize(normal);

            var distSum = 0.0f;

            for (int i = vertices.Length, spread = 0; i > 0; i--, spread++)
                distSum += Vector3.Dot(normal, vertices[spread]);

            var dist = -(distSum / vertices.Length);

            return new Plane(normal, dist);
        }

        /// <summary>
        /// Moves a sphere back along a movement until it rests on the polygon's plane, when that is less far back than was found so far.
        /// </summary>
        /// <param name="walkInterp">How much of the step is left. It becomes the part left at the new place.</param>
        public bool AdjustSphereToPlane(ref float walkInterp, ref Sphere validPos, Vector3 movement)
        {
            var dpPos = Vector3.Dot(validPos.Center, Plane.Normal) + Plane.D;
            var dpMove = Vector3.Dot(movement, Plane.Normal);
            float dist;

            if (dpMove <= PhysicsGlobals.Epsilon)
            {
                if (dpMove >= -PhysicsGlobals.Epsilon)
                    return false;

                dist = dpPos - validPos.Radius;
            }
            else
                dist = -validPos.Radius - dpPos;

            var iDist = dist / dpMove;
            var interp = (1.0f - iDist) * walkInterp;

            if (interp >= walkInterp || interp < -0.5f)
                return false;

            validPos.Center -= movement * iDist;
            walkInterp = interp;
            return true;
        }

        /// <summary>
        /// The part of a movement at which a sphere that starts at a point touches the polygon's plane.
        /// </summary>
        public double AdjustSphereToPoly(in Sphere checkPos, Vector3 currPos, Vector3 movement)
        {
            var dpPos = Vector3.Dot(currPos, Plane.Normal) + Plane.D;

            if (Math.Abs(dpPos) < checkPos.Radius)
                return 1.0f;

            var dpMove = Vector3.Dot(movement, Plane.Normal);

            if (Math.Abs(dpMove) < PhysicsGlobals.Epsilon)
                return 0.0f;

            var dist = checkPos.Radius;

            // a movement that starts behind the plane touches it from behind
            if (dpPos <= 0.0f)
                dist *= -1.0f;

            return (dist - dpPos) / dpMove;
        }

        /// <summary>
        /// Pushes a sphere that is being placed off the polygon, and a second sphere of the same object by the same amount.
        /// </summary>
        public void AdjustToPlacementPoly(ref Sphere hitSphere, ref Sphere otherSphere, bool hasOtherSphere, float radius, bool centerSolid, bool solidCheck)
        {
            var dp = Vector3.Dot(hitSphere.Center, Plane.Normal) + Plane.D;

            if (solidCheck && (centerSolid || dp <= 0.0f))
                radius *= -1.0f;

            var diff = radius - dp;
            var adjusted = Plane.Normal * diff;

            hitSphere.Center += adjusted;

            if (hasOtherSphere)
                otherSphere.Center += adjusted;
        }

        public bool CheckSmallWalkable(in Sphere sphere, Vector3 up)
        {
            return CheckWalkable(sphere, up, true);
        }

        /// <summary>
        /// Whether a sphere set down along a direction comes to rest on the polygon and not past its edge.
        /// </summary>
        /// <param name="small">Counts half the sphere's radius.</param>
        public bool CheckWalkable(in Sphere sphere, Vector3 up, bool small = false)
        {
            var angleUp = Vector3.Dot(Plane.Normal, up);

            if (angleUp < PhysicsGlobals.Epsilon)
                return false;

            var result = true;

            var center = sphere.Center - up * ((Vector3.Dot(Plane.Normal, sphere.Center) + Plane.D) / angleUp);

            var radsum = sphere.Radius * sphere.Radius;

            if (small)
                radsum *= 0.25f;

            var prevIdx = Vertices.Length - 1;

            for (var i = 0; i < Vertices.Length; i++)
            {
                var vertex = Vertices[i];
                var lastVertex = Vertices[prevIdx];
                prevIdx = i;

                var edge = vertex - lastVertex;
                var disp = center - lastVertex;
                var cross = Vector3.Cross(Plane.Normal, edge);
                var diff = Vector3.Dot(disp, cross);

                if (diff < 0.0f)
                {
                    if (cross.LengthSquared() * radsum < diff * diff)
                        return false;

                    var dispEdge = Vector3.Dot(disp, edge);

                    if (dispEdge >= 0.0f && dispEdge <= edge.LengthSquared())
                        return true;

                    return false;
                }

                if (disp.LengthSquared() <= radsum)
                    return true;
            }

            return result;
        }

        /// <summary>
        /// Finds the edge that a sphere set down along a direction lies outside of, and gives the way out across it.
        /// </summary>
        public bool FindCrossedEdge(in Sphere sphere, Vector3 up, ref Vector3 normal)
        {
            var angleUp = Vector3.Dot(Plane.Normal, up);

            if (Math.Abs(angleUp) < PhysicsGlobals.Epsilon)
                return false;

            var angle = (Vector3.Dot(Plane.Normal, sphere.Center) + Plane.D) / angleUp;
            var center = sphere.Center - up * angle;

            var prevIdx = Vertices.Length - 1;

            for (var i = 0; i < Vertices.Length; i++)
            {
                var vertex = Vertices[i];
                var lastVertex = Vertices[prevIdx];
                prevIdx = i;

                var edge = vertex - lastVertex;
                var disp = center - lastVertex;
                var cross = Vector3.Cross(Plane.Normal, edge);

                if (Vector3.Dot(disp, cross) < 0.0f)
                {
                    normal = cross * (1.0f / cross.Length());
                    return true;
                }
            }

            return false;
        }

        public bool HitsSphere(in Sphere sphere)
        {
            var contactPoint = Vector3.Zero;

            return PolygonHitsSpherePrecise(sphere, ref contactPoint);
        }

        /// <summary>
        /// Whether a point of the plane lies inside the polygon, seen from above.
        /// </summary>
        public bool PointInPoly2D(Vector3 point, Sidedness side)
        {
            var prevIdx = 0;

            for (var i = Vertices.Length - 1; i >= 0; i--)
            {
                var prevVertex = Vertices[prevIdx];
                var vertex = Vertices[i];

                var diff = vertex - prevVertex;

                var diffCross = (diff.Y * vertex.X) - (diff.X * vertex.Y) + (diff.X * point.Y) - (diff.Y * point.X);

                if (side != Sidedness.Positive)
                {
                    if (diffCross < 0.0f)
                        return false;
                }
                else
                {
                    if (diffCross > 0.0f)
                        return false;
                }

                prevIdx = i;
            }

            return true;
        }

        public bool PointInPolygon(Vector3 point)
        {
            var lastVertex = Vertices[Vertices.Length - 1];

            foreach (var vertex in Vertices)
            {
                var cross = Vector3.Cross(Plane.Normal, vertex - lastVertex);
                var dp = Vector3.Dot(cross, point - lastVertex);

                if (dp < 0.0f)
                    return false;

                lastVertex = vertex;
            }

            return true;
        }

        public bool PolygonHitsRay(in Ray ray, ref float time)
        {
            if (SidesType == CullMode.Landblock && Vector3.Dot(Plane.Normal, ray.Dir) > 0.0f)
                return false;

            if (!Plane.ComputeTimeOfIntersection(ray, ref time))
                return false;

            return PointInPolygon(ray.Point + ray.Dir * time);
        }

        public bool PolygonHitsSphere(in Sphere sphere, ref Vector3 contactPoint)
        {
            var dpPos = Vector3.Dot(sphere.Center, Plane.Normal) + Plane.D;
            var rad = sphere.Radius - PhysicsGlobals.Epsilon;

            if (Math.Abs(dpPos) > rad)
                return false;

            var diff = rad * rad - dpPos * dpPos;
            var result = true;

            contactPoint = sphere.Center - Plane.Normal * dpPos;

            var prevIdx = Vertices.Length - 1;

            for (var i = 0; i < Vertices.Length; i++)
            {
                var vertex = Vertices[i];
                var lastVertex = Vertices[prevIdx];
                prevIdx = i;

                var edge = vertex - lastVertex;
                var disp = contactPoint - lastVertex;
                var cross = Vector3.Cross(Plane.Normal, edge);
                var dp = Vector3.Dot(disp, cross);

                if (dp < 0.0f)
                {
                    if (cross.LengthSquared() * diff < dp * dp)
                        return false;

                    var dispEdge = Vector3.Dot(disp, edge);

                    if (dispEdge >= 0.0f && dispEdge <= edge.LengthSquared())
                        return true;

                    result = false;
                }

                if (disp.LengthSquared() <= diff)
                    return true;
            }

            return result;
        }

        /// <summary>
        /// Whether a sphere touches the polygon, and where on the polygon's plane the sphere's centre lies.
        /// </summary>
        public bool PolygonHitsSpherePrecise(in Sphere sphere, ref Vector3 contactPoint)
        {
            if (Vertices.Length == 0)
                return true;

            var dpPos = Vector3.Dot(Plane.Normal, sphere.Center) + Plane.D;
            var rad = sphere.Radius - PhysicsGlobals.Epsilon;

            if (Math.Abs(dpPos) > rad)
                return false;

            var diff = rad * rad - dpPos * dpPos;

            contactPoint = sphere.Center - Plane.Normal * dpPos;

            var prevIdx = Vertices.Length - 1;

            for (var i = 0; i < Vertices.Length; i++)
            {
                var vertex = Vertices[i];
                var lastVertex = Vertices[prevIdx];
                prevIdx = i;

                var edge = vertex - lastVertex;
                var disp = contactPoint - lastVertex;
                var cross = Vector3.Cross(Plane.Normal, edge);

                if (Vector3.Dot(disp, cross) >= 0.0f)
                    continue;

                // the point lies outside an edge: the sphere still touches when it reaches an edge or a corner
                prevIdx = Vertices.Length - 1;

                for (var j = 0; j < Vertices.Length; j++)
                {
                    vertex = Vertices[j];
                    lastVertex = Vertices[prevIdx];
                    prevIdx = j;

                    edge = vertex - lastVertex;
                    disp = contactPoint - lastVertex;
                    cross = Vector3.Cross(Plane.Normal, edge);

                    var dispDot = Vector3.Dot(disp, cross);

                    if (dispDot < 0.0f)
                    {
                        if (cross.LengthSquared() * diff < dispDot * dispDot)
                            return false;

                        var dispEdge = Vector3.Dot(disp, edge);

                        if (dispEdge >= 0.0f && dispEdge <= edge.LengthSquared())
                            return true;
                    }

                    if (disp.LengthSquared() <= diff)
                        return true;
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// Whether a sphere that moves against the polygon's face touches it. The polygon is given as the one hit when the sphere
        /// touches it at all, whichever way it moves.
        /// </summary>
        public bool PosHitsSphere(in Sphere sphere, Vector3 movement, ref Vector3 contactPoint, ref Polygon hitPoly)
        {
            var hit = PolygonHitsSpherePrecise(sphere, ref contactPoint);

            if (hit)
                hitPoly = this;

            var dist = Vector3.Dot(movement, Plane.Normal);

            if (dist >= 0.0f)
                return false;

            return hit;
        }

        /// <summary>
        /// Whether the polygon is level enough to stand on and a sphere touches it.
        /// </summary>
        public bool WalkableHitsSphere(float walkableAllowance, in Sphere sphere, Vector3 up)
        {
            var dp = Vector3.Dot(up, Plane.Normal);

            if (dp <= walkableAllowance)
                return false;

            var contactPoint = Vector3.Zero;

            return PolygonHitsSpherePrecise(sphere, ref contactPoint);
        }
    }
}
