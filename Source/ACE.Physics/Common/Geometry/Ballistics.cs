using System;
using System.Numerics;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Launch velocities for missiles and spell projectiles.<para />
    /// The arc solvers are Forrest Smith's (public domain, "Solving Ballistic Trajectories", 2016), and their equation solvers are
    /// Jochen Schwarze's from Graphics Gems I. The arithmetic is ACE.Server's, statement for statement, so that the results are the same.
    /// </summary>
    public static class Ballistics
    {
        /// <summary>
        /// The velocities that take a projectile of a given speed to a place that does not move: a low arc and a high one.
        /// </summary>
        /// <param name="gravity">Positive is down.</param>
        /// <returns>The number of arcs found: 0, 1 or 2.</returns>
        public static int SolveArc(Vector3 origin, float speed, Vector3 target, float gravity, out Vector3 low, out Vector3 high, out float lowTime, out float highTime)
        {
            low = Vector3.Zero;
            high = Vector3.Zero;
            lowTime = float.PositiveInfinity;
            highTime = float.PositiveInfinity;

            if (origin == target || speed <= 0 || gravity <= 0)
                return 0;

            var diff = target - origin;
            var diffXY = new Vector3(diff.X, diff.Y, 0);
            var groundDist = diffXY.Length();

            // straight up or down there is no direction along the ground to aim in
            if (groundDist == 0)
                return 0;

            var speed2 = speed * speed;
            var speed4 = speed * speed * speed * speed;
            var z = diff.Z;
            var x = groundDist;
            var gx = gravity * x;

            var root = speed4 - gravity * (gravity * x * x + 2 * z * speed2);

            if (root < 0)
                return 0;

            root = (float)Math.Sqrt(root);

            var lowAngle = Math.Atan2(speed2 - root, gx);
            var highAngle = Math.Atan2(speed2 + root, gx);
            var count = lowAngle != highAngle ? 2 : 1;

            var groundDir = Vector3.Normalize(diffXY);

            low = groundDir * (float)Math.Cos(lowAngle) * speed + Vector3.UnitZ * (float)Math.Sin(lowAngle) * speed;

            if (count > 1)
                high = groundDir * (float)Math.Cos(highAngle) * speed + Vector3.UnitZ * (float)Math.Sin(highAngle) * speed;

            lowTime = x / ((float)Math.Cos(lowAngle) * speed);
            highTime = x / ((float)Math.Cos(highAngle) * speed);

            return count;
        }

        /// <summary>
        /// The velocities that take a projectile of a given speed to a target that moves in a straight line at a constant speed.
        /// </summary>
        /// <param name="gravity">Positive is down.</param>
        /// <param name="first">The velocity that hits soonest.</param>
        /// <param name="time">The flight time of <paramref name="first"/>, or 0 when there is none.</param>
        /// <returns>The number of velocities found: 0, 1 or 2.</returns>
        public static int SolveArc(Vector3 origin, float speed, Vector3 target, Vector3 targetVelocity, float gravity, out Vector3 first, out Vector3 second, out float time)
        {
            first = Vector3.Zero;
            second = Vector3.Zero;

            // The projectile and the target are at the same place after a time t, and the projectile's speed is given: four equations
            // for the velocity and t, which reduce to a quartic in t.
            double G = gravity;

            double A = origin.X;
            double B = origin.Z;
            double C = origin.Y;
            double M = target.X;
            double N = target.Z;
            double O = target.Y;
            double P = targetVelocity.X;
            double Q = targetVelocity.Z;
            double R = targetVelocity.Y;
            double S = speed;

            double H = M - A;
            double J = O - C;
            double K = N - B;
            double L = -.5f * G;

            double c0 = L * L;
            double c1 = 2 * Q * L;
            double c2 = Q * Q + 2 * K * L - S * S + P * P + R * R;
            double c3 = 2 * K * Q + 2 * H * P + 2 * J * R;
            double c4 = K * K + H * H + J * J;

            Span<double> times = stackalloc double[4];

            var numTimes = SolveQuartic(c0, c1, c2, c3, c4, out times[0], out times[1], out times[2], out times[3]);

            // soonest first; the entries after the solutions are not numbers
            times.Slice(0, numTimes).Sort();

            var count = 0;

            time = 0.0f;

            for (var i = 0; i < numTimes && count < 2; i++)
            {
                var t = times[i];

                if (t <= 0 || double.IsNaN(t))
                    continue;

                var velocity = new Vector3((float)((H + P * t) / t), (float)((J + R * t) / t), (float)((K + Q * t - L * t * t) / t));

                if (count == 0)
                {
                    time = (float)t;
                    first = velocity;
                }
                else
                    second = velocity;

                count++;
            }

            return count;
        }

        /// <summary>
        /// The velocity that takes a projectile to a moving target when its speed along the ground is given, and its speed upwards
        /// is what the arc needs.
        /// </summary>
        /// <param name="gravity">Positive is down.</param>
        /// <param name="impactPoint">Where the target is when it is hit.</param>
        public static bool SolveLateralArc(Vector3 origin, float lateralSpeed, Vector3 target, Vector3 targetVelocity, float gravity, out Vector3 velocity, out float time, out Vector3 impactPoint)
        {
            velocity = Vector3.Zero;
            time = 0.0f;
            impactPoint = Vector3.Zero;

            if (origin == target || lateralSpeed <= 0)
                return false;

            var targetVelXY = new Vector3(targetVelocity.X, targetVelocity.Y, 0f);
            var diffXY = target - origin;

            diffXY.Z = 0;

            // |diffXY + targetVelXY * t| = lateralSpeed * t, squared: a quadratic in t
            float c0 = Vector3.Dot(targetVelXY, targetVelXY) - lateralSpeed * lateralSpeed;
            float c1 = 2f * Vector3.Dot(diffXY, targetVelXY);
            float c2 = Vector3.Dot(diffXY, diffXY);

            var n = SolveQuadric(c0, c1, c2, out var t0, out var t1);

            // the smallest time that is positive
            var valid0 = n > 0 && t0 > 0;
            var valid1 = n > 1 && t1 > 0;

            float t;

            if (!valid0 && !valid1)
                return false;
            else if (valid0 && valid1)
                t = Math.Min((float)t0, (float)t1);
            else
                t = valid0 ? (float)t0 : (float)t1;

            impactPoint = target + (targetVelocity * t);

            var dir = impactPoint - origin;

            velocity = Vector3.Normalize(new Vector3(dir.X, dir.Y, 0f)) * lateralSpeed;

            var a = origin.Z;
            var c = impactPoint.Z;
            var g = gravity;

            velocity.Z = (2 * a - 2 * c + g * t * t) / (t * 2) * -1;

            time = t;

            return true;
        }

        /// <summary>
        /// ACE.Server's other way to aim (its setting "trajectory_alt_solver"): the velocity of a given speed that meets the target
        /// along the ground, with half the fall of the flight added when gravity acts on the projectile.
        /// </summary>
        public static Vector3 SolveIntercept(Vector3 origin, Vector3 target, Vector3 targetVelocity, float speed, bool gravity)
        {
            var targetOffset = target - origin;

            Vector3 result;
            float t;

            if (targetVelocity == Vector3.Zero)
            {
                var targetDist = targetOffset.Length();

                t = targetDist / speed;
                result = targetOffset / t;
            }
            else
            {
                // the terms of p1 are all zero; they stay, so that a zero comes out with the sign it has in ACE.Server
                var p0 = targetOffset;
                var p1 = Vector3.Zero;

                var v0 = targetVelocity;

                if (VectorExtensions.NormalizeCheckSmall(ref v0))
                    v0 = Vector3.Zero;

                var s1 = speed;

                var a = (v0.X * v0.X) + (v0.Y * v0.Y) - (s1 * s1);
                var b = 2 * ((p0.X * v0.X) + (p0.Y * v0.Y) - (p1.X * v0.X) - (p1.Y * v0.Y));
                var c = (p0.X * p0.X) + (p0.Y * p0.Y) + (p1.X * p1.X) + (p1.Y * p1.Y) - (2 * p1.X * p0.X) - (2 * p1.Y * p0.Y);

                var t0 = Math.Sqrt((b * b) - (4 * a * c));
                var t1 = (-b + t0) / (2 * a);
                var t2 = (-b - t0) / (2 * a);

                if (t1 < 0)
                    t1 = float.MaxValue;

                if (t2 < 0)
                    t2 = float.MaxValue;

                t = (float)Math.Min(t1, t2);

                // out of reach: aim at where the target is
                if (t >= 100)
                    return SolveIntercept(origin, target, Vector3.Zero, speed, gravity);

                var s0 = targetVelocity.Length();

                result = (p0 + t * s0 * v0) / t;
            }

            if (gravity)
                result.Z -= PhysicsGlobals.Gravity * t * 0.5f;

            return result;
        }

        private static bool IsZero(double d)
        {
            const double eps = 1e-9;

            return d > -eps && d < eps;
        }

        // c0*x^2 + c1*x + c2 = 0. Returns the number of solutions.
        private static int SolveQuadric(double c0, double c1, double c2, out double s0, out double s1)
        {
            s0 = double.NaN;
            s1 = double.NaN;

            // normal form: x^2 + px + q = 0
            var p = c1 / (2 * c0);
            var q = c2 / c0;

            var D = p * p - q;

            if (IsZero(D))
            {
                s0 = -p;

                return 1;
            }

            if (D < 0)
                return 0;

            var sqrtD = Math.Sqrt(D);

            s0 = sqrtD - p;
            s1 = -sqrtD - p;

            return 2;
        }

        // c0*x^3 + c1*x^2 + c2*x + c3 = 0. Returns the number of solutions.
        private static int SolveCubic(double c0, double c1, double c2, double c3, out double s0, out double s1, out double s2)
        {
            s0 = double.NaN;
            s1 = double.NaN;
            s2 = double.NaN;

            int num;

            // normal form: x^3 + Ax^2 + Bx + C = 0
            var A = c1 / c0;
            var B = c2 / c0;
            var C = c3 / c0;

            // substitute x = y - A/3 to eliminate the quadric term: x^3 + px + q = 0
            var sqA = A * A;
            var p = 1.0 / 3 * (-1.0 / 3 * sqA + B);
            var q = 1.0 / 2 * (2.0 / 27 * A * sqA - 1.0 / 3 * A * B + C);

            // Cardano's formula
            var cbP = p * p * p;
            var D = q * q + cbP;

            if (IsZero(D))
            {
                if (IsZero(q))
                {
                    // one triple solution
                    s0 = 0;
                    num = 1;
                }
                else
                {
                    // one single and one double solution
                    var u = Math.Pow(-q, 1.0 / 3.0);

                    s0 = 2 * u;
                    s1 = -u;
                    num = 2;
                }
            }
            else if (D < 0)
            {
                // casus irreducibilis: three real solutions
                var phi = 1.0 / 3 * Math.Acos(-q / Math.Sqrt(-cbP));
                var t = 2 * Math.Sqrt(-p);

                s0 = t * Math.Cos(phi);
                s1 = -t * Math.Cos(phi + Math.PI / 3);
                s2 = -t * Math.Cos(phi - Math.PI / 3);
                num = 3;
            }
            else
            {
                // one real solution
                var sqrtD = Math.Sqrt(D);
                var u = Math.Pow(sqrtD - q, 1.0 / 3.0);
                var v = -Math.Pow(sqrtD + q, 1.0 / 3.0);

                s0 = u + v;
                num = 1;
            }

            // resubstitute
            var sub = 1.0 / 3 * A;

            if (num > 0)
                s0 -= sub;

            if (num > 1)
                s1 -= sub;

            if (num > 2)
                s2 -= sub;

            return num;
        }

        // c0*x^4 + c1*x^3 + c2*x^2 + c3*x + c4 = 0. Returns the number of solutions.
        private static int SolveQuartic(double c0, double c1, double c2, double c3, double c4, out double s0, out double s1, out double s2, out double s3)
        {
            s0 = double.NaN;
            s1 = double.NaN;
            s2 = double.NaN;
            s3 = double.NaN;

            double k0, k1, k2, k3;
            int num;

            // normal form: x^4 + Ax^3 + Bx^2 + Cx + D = 0
            var A = c1 / c0;
            var B = c2 / c0;
            var C = c3 / c0;
            var D = c4 / c0;

            // substitute x = y - A/4 to eliminate the cubic term: x^4 + px^2 + qx + r = 0
            var sqA = A * A;
            var p = -3.0 / 8 * sqA + B;
            var q = 1.0 / 8 * sqA * A - 1.0 / 2 * A * B + C;
            var r = -3.0 / 256 * sqA * sqA + 1.0 / 16 * sqA * B - 1.0 / 4 * A * C + D;

            if (IsZero(r))
            {
                // no absolute term: y(y^3 + py + q) = 0
                k3 = q;
                k2 = p;
                k1 = 0;
                k0 = 1;

                num = SolveCubic(k0, k1, k2, k3, out s0, out s1, out s2);
            }
            else
            {
                // solve the resolvent cubic ...
                k3 = 1.0 / 2 * r * p - 1.0 / 8 * q * q;
                k2 = -r;
                k1 = -1.0 / 2 * p;
                k0 = 1;

                SolveCubic(k0, k1, k2, k3, out s0, out s1, out s2);

                // ... take the one real solution ...
                var z = s0;

                // ... to build two quadric equations
                var u = z * z - r;
                var v = 2 * z - p;

                if (IsZero(u))
                    u = 0;
                else if (u > 0)
                    u = Math.Sqrt(u);
                else
                    return 0;

                if (IsZero(v))
                    v = 0;
                else if (v > 0)
                    v = Math.Sqrt(v);
                else
                    return 0;

                k2 = z - u;
                k1 = q < 0 ? -v : v;
                k0 = 1;

                num = SolveQuadric(k0, k1, k2, out s0, out s1);

                k2 = z + u;
                k1 = q < 0 ? v : -v;
                k0 = 1;

                // As in ACE.Server, each test sees the count the one before it left, so the second equation can be solved more than once.
                if (num == 0)
                    num += SolveQuadric(k0, k1, k2, out s0, out s1);

                if (num == 1)
                    num += SolveQuadric(k0, k1, k2, out s1, out s2);

                if (num == 2)
                    num += SolveQuadric(k0, k1, k2, out s2, out s3);
            }

            // resubstitute
            var sub = 1.0 / 4 * A;

            if (num > 0)
                s0 -= sub;

            if (num > 1)
                s1 -= sub;

            if (num > 2)
                s2 -= sub;

            if (num > 3)
                s3 -= sub;

            return num;
        }
    }
}
