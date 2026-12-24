using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity;
using ACE.Entity.Enum;

using AnimationPartChange = ACE.DatLoader.Entity.AnimationPartChange;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The parts of one object, with the animation that moves them.
    /// </summary>
    public sealed class PartArray
    {
        private const int DefaultPlacement = 0x65;

        public readonly PhysicsObj Owner;
        public readonly Sequence Sequence;

        public MotionTableManager MotionTableManager;
        public Setup Setup;
        public int NumParts;
        public PhysicsPart[] Parts;
        public Vector3 Scale = Vector3.One;

        private PartArray(PhysicsObj owner)
        {
            Owner = owner;
            Sequence = new Sequence(owner.World.Data);
            Sequence.SetObject(owner);
        }

        private PhysicsData Data => Owner.World.Data;

        /// <summary>
        /// The parts of an object that is a single model.
        /// </summary>
        /// <returns>Null when there is no such model.</returns>
        public static PartArray CreateMesh(PhysicsObj owner, uint gfxObjId)
        {
            var mesh = new PartArray(owner);

            if (!mesh.SetMeshId(gfxObjId))
                return null;

            mesh.SetPlacementFrame(DefaultPlacement);

            return mesh;
        }

        /// <summary>
        /// The parts of an object made from a setup of the portal dat.
        /// </summary>
        /// <returns>Null when the setup has no parts.</returns>
        public static PartArray CreateSetup(PhysicsObj owner, uint setupId, bool createParts)
        {
            var setup = new PartArray(owner);

            if (!setup.SetSetupId(setupId, createParts))
                return null;

            setup.SetPlacementFrame(DefaultPlacement);

            return setup;
        }

        public bool AllowsFreeHeading()
        {
            return Setup.Dat.AllowFreeHeading;
        }

        public WeenieError DoInterpretedMotion(uint motion, in MovementParameters movementParameters)
        {
            if (MotionTableManager == null)
                return WeenieError.NoAnimationTable;

            return MotionTableManager.PerformMovement(MovementType.InterpretedCommand, motion, movementParameters.Speed, Sequence);
        }

        public WeenieError StopInterpretedMotion(uint motion, in MovementParameters movementParameters)
        {
            if (MotionTableManager == null)
                return WeenieError.NoAnimationTable;

            return MotionTableManager.PerformMovement(MovementType.StopInterpretedCommand, motion, movementParameters.Speed, Sequence);
        }

        public WeenieError StopCompletelyInternal()
        {
            if (MotionTableManager == null)
                return WeenieError.NoAnimationTable;

            return MotionTableManager.PerformMovement(MovementType.StopCompletely, 0, 0, Sequence);
        }

        public void AnimationDone(bool success)
        {
            if (MotionTableManager != null)
                MotionTableManager.AnimationDone(success);
        }

        public bool HasPhysicsBsp()
        {
            foreach (var part in Parts)
            {
                if (part.GfxObj.PhysicsBsp != null)
                    return true;
            }

            return false;
        }

        public void CheckForCompletedMotions()
        {
            if (MotionTableManager != null)
                MotionTableManager.CheckForCompletedMotions();
        }

        public TransitionState FindObjCollisions(Transition transition)
        {
            foreach (var part in Parts)
            {
                var result = part.FindObjCollisions(transition);

                if (result != TransitionState.OK)
                    return result;
            }

            return TransitionState.OK;
        }

        public CylSphere[] GetCylSphere()
        {
            return Setup.CylSpheres;
        }

        public Sphere[] GetSphere()
        {
            return Setup.Spheres;
        }

        public int GetNumCylsphere()
        {
            return Setup.CylSpheres.Length;
        }

        public int GetNumSphere()
        {
            return Setup.Spheres.Length;
        }

        /// <summary>
        /// The id of the setup, or of the model when the object is a single model.
        /// </summary>
        public uint GetDataId()
        {
            if (Setup.Id != 0)
                return Setup.Id;

            if (NumParts == 1)
                return Parts[0].GfxObj.Id;

            return 0;
        }

        public uint GetSetupId()
        {
            return Setup != null ? Setup.Id : 0;
        }

        public float GetHeight()
        {
            return Setup.Dat.Height * Scale.Z;
        }

        public float GetRadius()
        {
            return Setup.Dat.Radius * Scale.Z;
        }

        public Sphere? GetSortingSphere()
        {
            return Setup.SortingSphere;
        }

        public float GetStepDownHeight()
        {
            if (Setup == null)
                return PhysicsGlobals.DefaultStepHeight;

            return Setup.Dat.StepDownHeight * Scale.Z;
        }

        public float GetStepUpHeight()
        {
            if (Setup == null)
                return PhysicsGlobals.DefaultStepHeight;

            return Setup.Dat.StepUpHeight * Scale.Z;
        }

        public void HandleEnterWorld()
        {
            if (MotionTableManager != null)
                MotionTableManager.HandleEnterWorld(Sequence);
        }

        public void HandleExitWorld()
        {
            if (MotionTableManager != null)
                MotionTableManager.HandleExitWorld();
        }

        public void HandleMovement()
        {
            if (MotionTableManager != null)
                MotionTableManager.UseTime();
        }

        public bool HasAnims()
        {
            return Sequence.HasAnims();
        }

        private void InitDefaults()
        {
            if (Setup.Dat.DefaultAnimation != 0)
            {
                // retail plays it at 30 frames a second. Today's server adds it at 0, so it stands still: a server's world keeps that
                var framerate = Owner.World.IsServer ? 0.0f : 30.0f;

                Sequence.ClearAnimations();
                Sequence.AppendAnimation(new AnimData(Setup.Dat.DefaultAnimation, 0, int.MaxValue, framerate));
            }

            Owner.InitDefaults(Setup);
        }

        public void InitializeMotionTables()
        {
            if (MotionTableManager != null)
                MotionTableManager.InitializeState(Sequence);
        }

        private bool InitParts()
        {
            NumParts = Setup.NumParts;

            if (NumParts == 0)
                return false;

            Parts = new PhysicsPart[NumParts];

            for (var i = 0; i < NumParts; i++)
            {
                var gfxObj = Setup.SimpleGfxObj ?? Data.GetGfxObj(Setup.PartIds[i]);

                Parts[i] = new PhysicsPart(gfxObj) { PhysicsObj = Owner, PhysObjIndex = i };
            }

            var defaultScale = Setup.Dat.DefaultScale;

            if (defaultScale != null && defaultScale.Count == NumParts)
            {
                for (var i = 0; i < NumParts; i++)
                    Parts[i].GfxObjScale = defaultScale[i];
            }

            return true;
        }

        public void SetCellId(uint cellId)
        {
            foreach (var part in Parts)
            {
                if (part != null)
                    part.Pos.Cell = cellId;
            }
        }

        /// <summary>
        /// Puts the parts where the current frame of the animation has them, against the place of the object.
        /// </summary>
        public void SetFrame(in WorldFrame frame)
        {
            var curFrame = Sequence.GetCurrAnimFrame();

            if (curFrame == null)
            {
                // an object of one part with no frame at all: the part is where the object is
                if (Parts.Length == 1)
                    Parts[0].UseOwnerPosition();

                return;
            }

            var numParts = Math.Min(NumParts, curFrame.Frames.Count);

            for (var i = 0; i < numParts; i++)
                Parts[i].Pos.Frame = WorldFrame.Combine(frame, curFrame.Frames[i].ToWorldFrame(), Scale);
        }

        private bool SetMeshId(uint gfxObjId)
        {
            if (gfxObjId == 0)
                return false;

            Setup = Data.GetSimpleSetup(gfxObjId);

            return InitParts();
        }

        public bool SetMotionTableId(uint motionTableId)
        {
            if (MotionTableManager != null)
            {
                if (MotionTableManager.GetMotionTableId() == motionTableId)
                    return true;

                MotionTableManager = null;
            }

            if (motionTableId == 0)
                return true;

            MotionTableManager = new MotionTableManager(Data, motionTableId);
            MotionTableManager.SetPhysicsObject(Owner);

            return true;
        }

        /// <summary>
        /// Swaps the models of parts, as a change of clothing does.
        /// </summary>
        public bool SetPart(List<AnimationPartChange> changes)
        {
            if (Setup == null)
                return false;

            var success = true;

            foreach (var change in changes)
            {
                var partIdx = change.PartIndex;

                if (partIdx < NumParts && Parts[partIdx] != null)
                {
                    Parts[partIdx].GfxObj = Data.GetGfxObj(change.PartID);
                    continue;
                }

                success = false;
            }

            return success;
        }

        /// <returns>False when the setup has neither that placement nor the default one.</returns>
        public bool SetPlacementFrame(int placementId)
        {
            var placementFrame = Setup.GetPlacementFrame(placementId);

            if (placementFrame != null)
            {
                Sequence.SetPlacementFrame(placementFrame, placementId);
                return true;
            }

            placementFrame = Setup.GetPlacementFrame(0);

            if (placementFrame != null)
            {
                Sequence.SetPlacementFrame(placementFrame, 0);
                return true;
            }

            Sequence.SetPlacementFrame(null, 0);

            return false;
        }

        public bool SetScaleInternal(Vector3 newScale)
        {
            Scale = newScale;

            var defaultScale = Setup?.Dat.DefaultScale;

            for (var i = 0; i < NumParts; i++)
            {
                var part = Parts[i];

                if (part == null)
                    continue;

                if (defaultScale != null && defaultScale.Count > i)
                    part.GfxObjScale = defaultScale[i] * newScale;
                else
                    part.GfxObjScale = newScale;
            }

            return true;
        }

        private bool SetSetupId(uint setupId, bool createParts)
        {
            Setup = Data.GetSetup(setupId);

            if (createParts && !InitParts())
                return false;

            InitDefaults();

            return true;
        }

        public void Update(double quantum, ref WorldFrame offsetFrame)
        {
            Sequence.Update((float)quantum, ref offsetFrame);
        }
    }
}
