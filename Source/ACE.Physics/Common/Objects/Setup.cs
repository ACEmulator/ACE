using System.Collections.Generic;

using ACE.DatLoader.Entity;
using ACE.DatLoader.FileTypes;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What an object is made of: its parts, the spheres and cylinders it collides with, and where the parts sit in each placement.
    /// Made once for each setup of the portal dat, and for each model that is used as an object on its own; shared by every object.
    /// </summary>
    public sealed class Setup
    {
        private static readonly CylSphere[] noCylSpheres = new CylSphere[0];
        private static readonly Sphere[] noSpheres = new Sphere[0];

        public readonly SetupModel Dat;

        /// <summary>
        /// The id of the setup in the portal dat, or 0 for a setup made from a single model.
        /// </summary>
        public readonly uint Id;

        public readonly CylSphere[] CylSpheres;
        public readonly Sphere[] Spheres;

        /// <summary>
        /// A sphere around the whole object. A setup made from a model that has no spheres has none.
        /// </summary>
        public readonly Sphere? SortingSphere;

        public readonly Sphere SelectionSphere;

        public readonly int NumParts;

        /// <summary>
        /// The model, when the setup was made from a single model. Null for a setup of the portal dat.
        /// </summary>
        public readonly GfxObj SimpleGfxObj;

        public Setup(SetupModel setupModel)
        {
            Dat = setupModel;
            Id = setupModel.Id;

            CylSpheres = new CylSphere[setupModel.CylSpheres.Count];

            for (var i = 0; i < CylSpheres.Length; i++)
                CylSpheres[i] = new CylSphere(setupModel.CylSpheres[i]);

            Spheres = new Sphere[setupModel.Spheres.Count];

            for (var i = 0; i < Spheres.Length; i++)
                Spheres[i] = new Sphere(setupModel.Spheres[i]);

            SortingSphere = new Sphere(setupModel.SortingSphere);
            SelectionSphere = new Sphere(setupModel.SelectionSphere);

            NumParts = setupModel.Parts.Count;
        }

        /// <summary>
        /// A setup of one part: the model, with no spheres or cylinders and no placement.
        /// </summary>
        public Setup(GfxObj gfxObj)
        {
            Dat = SetupModel.CreateSimpleSetup();

            CylSpheres = noCylSpheres;
            Spheres = noSpheres;

            NumParts = 1;
            SimpleGfxObj = gfxObj;

            if (gfxObj != null)
                SortingSphere = gfxObj.PhysicsSphere ?? gfxObj.DrawingSphere;
        }

        public List<uint> PartIds => Dat.Parts;

        public LocationType GetHoldingLocation(int locationIdx)
        {
            Dat.HoldingLocations.TryGetValue(locationIdx, out var locationType);
            return locationType;
        }

        /// <summary>
        /// Where the parts sit in a placement, or null when the setup has no such placement.
        /// </summary>
        public AnimationFrame GetPlacementFrame(int placementId)
        {
            return Dat.PlacementFrames.TryGetValue(placementId, out var placement) ? placement.AnimFrame : null;
        }
    }
}
