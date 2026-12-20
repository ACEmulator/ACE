using System.Collections.Generic;
using System.Numerics;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Entity;
using ACE.Entity.Enum;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Common
{
    /// <summary>
    /// An object in a world of physics: where it is, what it is made of, how it moves and what it runs into.
    /// </summary>
    public partial class PhysicsObj
    {
        public const int UpdateTimeLength = 9;

        private static readonly ILogger log = LogManager.GetLogger(typeof(PhysicsObj));

        public readonly PhysicsWorld World;

        public uint Id;
        public PartArray PartArray;

        /// <summary>
        /// The object this one is attached to, when it is held or worn.
        /// </summary>
        public PhysicsObj Parent;

        /// <summary>
        /// The objects attached to this one. Null while there never was one.
        /// </summary>
        public ChildList Children;

        public WorldPosition Position = new WorldPosition(0, WorldFrame.Identity);

        /// <summary>
        /// The cell the object is in. Null while it is not in the world.
        /// </summary>
        public ObjCell CurCell;

        public Landblock CurLandblock;

        public PhysicsState State = PhysicsGlobals.DefaultState;

        public float Elasticity = PhysicsGlobals.DefaultElasticity;
        public float Friction = PhysicsGlobals.DefaultFriction;
        public float MassInv = 1.0f / PhysicsGlobals.DefaultMass;
        public float Scale = PhysicsGlobals.DefaultScale;

        public bool LastMoveWasAutonomous;
        public bool JumpedThisFrame;

        /// <summary>
        /// The time of the world up to which the object has been moved.
        /// </summary>
        public double UpdateTime;

        /// <summary>
        /// The time within the update that is being worked out, which is done in steps.
        /// </summary>
        public double PhysicsTimerCurrentTime;

        public Vector3 Velocity;
        public Vector3 Acceleration;
        public Vector3 Omega;

        /// <summary>
        /// The speed at which the object was last moved, obstacles included.
        /// </summary>
        public Vector3 CachedVelocity;

        /// <summary>
        /// Never null: an object that no host stands behind, such as one from the dat files, has <see cref="WeenieObject.None"/>.
        /// </summary>
        public WeenieObject WeenieObj = WeenieObject.None;

        public bool HasWeenie => !ReferenceEquals(WeenieObj, WeenieObject.None);

        /// <summary>
        /// The surface the object stands on or last touched. It counts while the transient state says there is contact.
        /// </summary>
        public Plane ContactPlane;
        public uint ContactPlaneCellId;

        public Vector3 SlidingNormal;

        public bool CollidingWithEnvironment;

        /// <summary>
        /// The object a missile was aimed at.
        /// </summary>
        public PhysicsObj ProjectileTarget;

        /// <summary>
        /// Whether the object comes from the dat files: a building, an object placed in a landblock or a cell, or scenery.
        /// </summary>
        public bool DatObject;

        /// <summary>
        /// Where the object comes when a landblock's objects are put in order.
        /// </summary>
        public int Order = 1;

        /// <summary>
        /// An object that is only moved to see whether a line is free, and so may take any number of steps.
        /// </summary>
        public bool IsSightObj;

        /// <summary>
        /// Where a host wants the object to be, when the host decides the position (a player).
        /// </summary>
        public WorldPosition RequestPos = new WorldPosition(0, WorldFrame.Identity);

        private TransientStateFlags transientState;
        private bool isAnimating;
        private int[] updateTimes;

        /// <summary>
        /// An object with nothing to it yet. <see cref="MakeObject"/> makes one from a setup or a model.
        /// </summary>
        public PhysicsObj(PhysicsWorld world)
        {
            World = world;
            UpdateTime = world.CurrentTime;
            PhysicsTimerCurrentTime = world.CurrentTime;
        }

        public TransientStateFlags TransientState
        {
            get => transientState;
            set
            {
                var activated = (value & ~transientState & TransientStateFlags.Active) != 0;

                transientState = value;

                if (activated)
                    WakeHost();
            }
        }

        public bool IsAnimating
        {
            get => isAnimating;
            set
            {
                var started = value && !isAnimating;

                isAnimating = value;

                if (started)
                    WakeHost();
            }
        }

        // a creature is updated on every tick anyway
        private void WakeHost()
        {
            if (WeenieObj.IsCreature)
                return;

            WeenieObj.OnActivated();
        }

        /// <summary>
        /// The times, as the server counts them, of the last change of each kind. See <see cref="PhysicsTimeStamp"/>.
        /// </summary>
        public int[] UpdateTimes => updateTimes ??= new int[UpdateTimeLength];

        public string Name => WeenieObj.Name;

        public bool IsPlayer => Id >= 0x50000001 && Id <= 0x5FFFFFFF;

        public bool IsGrounded => (TransientState & TransientStateFlags.OnWalkable) != 0 && CachedVelocity.Equals(Vector3.Zero);

        /// <summary>
        /// Makes an object from a setup or a model of the portal dat. It is not in the world yet.
        /// </summary>
        /// <returns>Null when the dat has no such setup or model, or one of its parts could not be made.</returns>
        /// <param name="dynamic">Whether the object can move.</param>
        public static PhysicsObj MakeObject(PhysicsWorld world, uint dataId, uint objectId, bool dynamic, bool sightObj = false)
        {
            var obj = new PhysicsObj(world);

            if (!obj.InitObjectBegin(objectId, dynamic) || !obj.InitPartArrayObject(dataId, true) || !obj.InitObjectEnd())
                return null;

            obj.IsSightObj = sightObj;

            return obj;
        }

        /// <summary>
        /// Gives an object that was made bare its parts from a setup. Its state is left as it is: the caller sets it.
        /// </summary>
        public bool MakeAnimObject(uint setupId, bool createParts)
        {
            PartArray = PartArray.CreateSetup(this, setupId, createParts);

            return PartArray != null;
        }

        protected bool InitObjectBegin(uint objectId, bool dynamic)
        {
            Id = objectId;

            if (!dynamic)
                State |= PhysicsState.Static;
            else
                State &= ~PhysicsState.Static;

            TransientState &= ~TransientStateFlags.Active;
            UpdateTime = World.CurrentTime;

            return true;
        }

        protected bool InitObjectEnd()
        {
            if (PartArray != null)
            {
                PartArray.SetPlacementFrame(0x65);

                if ((State & PhysicsState.ParticleEmitter) == 0)
                    PartArray.SetFrame(Position.Frame);
            }

            return true;
        }

        protected bool InitPartArrayObject(uint dataId, bool createParts)
        {
            if (dataId == 0)
                return false;

            var ethereal = false;

            var type = dataId >> 24;

            if (type == 0x01)
                PartArray = PartArray.CreateMesh(this, dataId);
            else if (type == 0x02)
                PartArray = PartArray.CreateSetup(this, dataId, createParts);
            else
            {
                // a bare number is taken as a setup, for an object that cannot be touched
                if (type != 0)
                    return false;

                ethereal = true;

                PartArray = PartArray.CreateSetup(this, dataId | 0x2000000, createParts);
            }

            if (PartArray == null)
                return false;

            CacheHasPhysicsBsp();

            if (ethereal)
            {
                State |= PhysicsState.Ethereal;
                TransientState &= ~TransientStateFlags.CheckEthereal;
                State |= PhysicsState.IgnoreCollisions;
            }

            return true;
        }

        /// <summary>
        /// Takes over what a setup says an object starts with. Called while the parts are made.
        /// </summary>
        public void InitDefaults(Setup setup)
        {
            if (setup.Dat.DefaultScript != 0)
                PlayScriptInternal(setup.Dat.DefaultScript);

            if (setup.Dat.DefaultMotionTable != 0)
                SetMotionTableId(setup.Dat.DefaultMotionTable);

            if (setup.Dat.DefaultScriptTable != 0 && PlaysScripts)
                SetScriptTableId(setup.Dat.DefaultScriptTable);

            if ((State & PhysicsState.Static) != 0)
            {
                if (setup.Dat.DefaultAnimation != 0)
                    State |= PhysicsState.HasDefaultAnim;

                if (setup.Dat.DefaultScript != 0)
                    State |= PhysicsState.HasDefaultScript;
            }
        }

        public bool CacheHasPhysicsBsp()
        {
            if (PartArray != null && PartArray.HasPhysicsBsp())
            {
                State |= PhysicsState.HasPhysicsBSP;
                return true;
            }

            State &= ~PhysicsState.HasPhysicsBSP;
            return false;
        }

        public void SetWeenieObj(WeenieObject weenie)
        {
            weenie ??= WeenieObject.None;

            WeenieObj = weenie;
            ManagersSetWeenieObj(weenie);
        }

        /// <summary>
        /// Gives the object its id and makes it findable by it in the world.
        /// </summary>
        public void SetObjectId(uint id)
        {
            Id = id;
            World.AddObject(this);
        }

        public uint GetDataId()
        {
            return PartArray == null ? 0 : PartArray.GetDataId();
        }

        public uint GetSetupId()
        {
            return PartArray == null ? 0 : PartArray.GetSetupId();
        }

        public float GetHeight()
        {
            return PartArray == null ? 0.0f : PartArray.GetHeight();
        }

        public float GetRadius()
        {
            return PartArray == null ? 0.0f : PartArray.GetRadius();
        }

        /// <summary>
        /// The radius of the first cylinder or sphere the object collides with, or 0 for an object with a collision tree.
        /// </summary>
        public float GetPhysicsRadius()
        {
            if ((State & PhysicsState.HasPhysicsBSP) != 0)
                return 0.0f;

            if (PartArray.GetNumCylsphere() > 0)
                return PartArray.GetCylSphere()[0].Radius * Scale;

            if (PartArray.GetNumSphere() > 0)
                return PartArray.GetSphere()[0].Radius * Scale;

            return 0.0f;
        }

        public float GetStepDownHeight()
        {
            return PartArray == null ? 0 : PartArray.GetStepDownHeight();
        }

        public float GetStepUpHeight()
        {
            return PartArray == null ? 0 : PartArray.GetStepUpHeight();
        }

        public float GetWalkableZ()
        {
            return PhysicsGlobals.FloorZ;
        }

        public static bool IsValidWalkable(Vector3 normal)
        {
            return normal.Z >= PhysicsGlobals.FloorZ;
        }

        public double GetAutonomyBlipDistance()
        {
            if ((Position.Cell & 0xFFFF) < 0x100)
                return 100.0f;

            return IsPlayer ? 25.0f : 20.0f;
        }

        public double GetMaxConstraintDistance()
        {
            return (Position.Cell & 0xFFFF) < 0x100 ? 50.0f : 20.0f;
        }

        public double GetStartConstraintDistance()
        {
            return (Position.Cell & 0xFFFF) < 0x100 ? 10.0f : 5.0f;
        }

        public float GetHeading()
        {
            return Position.Frame.GetHeading();
        }

        public Vector3 GetVelocity()
        {
            return CachedVelocity;
        }

        public Vector3 GetLocalPhysicsVelocity()
        {
            return Position.GlobalToLocalVec(Velocity);
        }

        public double GetDistanceToObject(PhysicsObj obj, bool useCyls)
        {
            if (!useCyls)
                return Position.Distance(obj.Position);

            return WorldPosition.CylinderDistance(GetRadius(), GetHeight(), Position, obj.GetRadius(), obj.GetHeight(), obj.Position);
        }

        public double GetDistanceSqToObject(PhysicsObj obj, bool useCyls)
        {
            if (!useCyls)
                return Position.DistanceSquared(obj.Position);

            return WorldPosition.CylinderDistanceSq(GetRadius(), GetHeight(), Position, obj.GetRadius(), obj.GetHeight(), obj.Position);
        }

        public bool OnGround()
        {
            return (TransientState & TransientStateFlags.Contact) != 0 && (TransientState & TransientStateFlags.OnWalkable) != 0;
        }

        public bool IsActive()
        {
            return (TransientState & TransientStateFlags.Active) != 0;
        }

        public bool SetActive(bool active)
        {
            if (active)
            {
                if ((State & PhysicsState.Static) != 0)
                    return false;

                if ((TransientState & TransientStateFlags.Active) == 0)
                    UpdateTime = World.CurrentTime;

                TransientState |= TransientStateFlags.Active;

                return true;
            }

            TransientState &= ~TransientStateFlags.Active;

            return true;
        }

        public bool SetElasticity(float elasticity)
        {
            if (elasticity < 0.0f)
                Elasticity = 0.0f;
            else if (elasticity < PhysicsGlobals.MaxElasticity)
                Elasticity = elasticity;
            else
                Elasticity = PhysicsGlobals.MaxElasticity;

            return true;
        }

        /// <returns>False when the object cannot become solid now because it overlaps another. It stays ethereal and tries again as it is updated.</returns>
        public bool SetEthereal(bool ethereal, bool sendEvent)
        {
            if (ethereal)
            {
                State |= PhysicsState.Ethereal;
                TransientState &= ~TransientStateFlags.CheckEthereal;
                return true;
            }

            State &= ~PhysicsState.Ethereal;

            if (Parent != null || CurCell == null || !EtherealCheckForCollisions())
            {
                TransientState &= ~TransientStateFlags.CheckEthereal;
                return true;
            }

            State |= PhysicsState.Ethereal;
            TransientState |= TransientStateFlags.CheckEthereal;

            return false;
        }

        public void SetScaleStatic(float scale)
        {
            Scale = scale;

            if (PartArray != null)
                PartArray.SetScaleInternal(new Vector3(scale, scale, scale));
        }

        public bool SetMotionTableId(uint motionTableId)
        {
            if (PartArray == null)
                return false;

            if (!PartArray.SetMotionTableId(motionTableId))
                return false;

            ManagersMotionTableChanged(motionTableId);

            return true;
        }

        public bool SetPlacementFrame(int placementId)
        {
            var result = false;

            if (PartArray != null)
            {
                result = PartArray.SetPlacementFrame(placementId);

                if ((State & PhysicsState.ParticleEmitter) == 0)
                    PartArray.SetFrame(Position.Frame);
            }

            return result;
        }

        public void SetOmega(Vector3 omega)
        {
            Omega = omega;
        }

        public void SetVelocity(Vector3 velocity, bool sendEvent)
        {
            if (!velocity.Equals(Velocity))
            {
                Velocity = velocity;

                if (Velocity.Length() > PhysicsGlobals.MaxVelocity)
                {
                    Velocity /= Velocity.Length();
                    Velocity *= PhysicsGlobals.MaxVelocity;
                }

                JumpedThisFrame = true;
            }

            if ((State & PhysicsState.Static) == 0)
            {
                if ((TransientState & TransientStateFlags.Active) == 0)
                    UpdateTime = World.CurrentTime;

                TransientState |= TransientStateFlags.Active;
            }
        }

        public void SetLocalVelocity(Vector3 newVel, bool sendEvent)
        {
            SetVelocity(Position.LocalToGlobalVec(newVel), sendEvent);
        }

        public void SetHeading(float degrees, bool sendEvent)
        {
            Position.Frame.SetHeading(degrees);
            SetFrame(Position.Frame);
        }

        /// <summary>
        /// Whether a change the server sends is newer than the last one of its kind.
        /// The server's counters are 16 bits wide and wrap around.
        /// </summary>
        /// <returns>Whether it is newer. It is the last one of its kind from then on.</returns>
        public bool NewerEvent(PhysicsTimeStamp stamp, int newTime)
        {
            // retail: CPhysicsObj::newer_event
            if (!IsNewer(UpdateTimes[(int)stamp], newTime))
                return false;

            UpdateTimes[(int)stamp] = newTime;

            return true;
        }

        public static bool IsNewer(int timestamp, int newTime)
        {
            if (System.Math.Abs(newTime - timestamp) > short.MaxValue)
                return newTime < timestamp;

            return timestamp < newTime;
        }

        public override string ToString()
        {
            return $"{Name} ({Id:X8})";
        }
    }
}
