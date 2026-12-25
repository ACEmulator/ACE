using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Physics.Common;

using Sphere = global::ACE.Physics.Common.Sphere;

namespace ACE.Server.Tests.Physics.Library
{
    [TestClass]
    public class SphereTests
    {
        /// <summary>
        /// A mover's second sphere touches one that its first is beside. The first can't come to rest on it: retail leaves the mover where it is.
        /// </summary>
        [TestMethod]
        public void AStepDownOntoASphereBesideTheMover_LeavesItWhereItIs()
        {
            var transition = Transition.MakeTransition();
            var path = transition.SpherePath;

            path.NumSphere = 2;
            path.GlobalSphere[0] = new Sphere(new Vector3(0, 0, 0.5f), 0.5f);
            path.GlobalSphere[1] = new Sphere(new Vector3(2, 0, 0.5f), 0.5f);
            path.StepDownAmt = 0.4f;
            path.WalkInterp = 1.0f;
            path.WalkableAllowance = PhysicsGlobals.LandingZ;

            var center = new Vector3(2.2f, 0, 0.3f);
            var disp = path.GlobalSphere[0].Center - center;

            Assert.AreEqual(TransitionState.OK, Sphere.StepSphereDown(center, 0.5f, transition, ref disp, 1.0f));
            Assert.AreEqual(1.0f, path.WalkInterp);
            Assert.AreEqual(0.5f, path.GlobalSphere[0].Center.Z);
            Assert.IsFalse(transition.CollisionInfo.ContactPlaneValid);

            Transition.Release(transition);
        }
    }
}
