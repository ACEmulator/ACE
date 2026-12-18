using System;
using System.Collections.Generic;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    public partial class PhysicsObj
    {
        // the objects this one touches, by id. Null while it never touched one.
        private Dictionary<uint, CollisionRecord> collisionTable;

        [ThreadStatic]
        private static List<uint> endsScratch;

        /// <summary>
        /// The objects this one touches, by id. Null while it never touched one.
        /// </summary>
        public IReadOnlyDictionary<uint, CollisionRecord> CollisionTable => collisionTable;

        /// <summary>
        /// Whether the object that a transition moves runs into this one.
        /// </summary>
        public TransitionState FindObjCollisions(Transition transition)
        {
            var ethereal = false;

            if ((State & PhysicsState.Ethereal) != 0 && (State & PhysicsState.IgnoreCollisions) != 0)
                return TransitionState.OK;

            if ((transition.ObjectInfo.State & ObjectInfoState.IsViewer) != 0 && WeenieObj.IsCreature)
                return TransitionState.OK;

            if ((State & PhysicsState.Ethereal) != 0 || (State & PhysicsState.Static) == 0 && transition.ObjectInfo.Ethereal)
            {
                if (transition.SpherePath.StepDown)
                    return TransitionState.OK;

                ethereal = true;
            }

            transition.SpherePath.ObstructionEthereal = ethereal;

            var state = transition.ObjectInfo.State;

            // players pass through each other, unless one of them cannot be passed or both fight other players
            var exemption = !(DatObject || !WeenieObj.IsPlayer || (state & ObjectInfoState.IsPlayer) == 0 ||
                (state & ObjectInfoState.IsImpenetrable) != 0 || WeenieObj.IsImpenetrable ||
                (state & ObjectInfoState.IsPK) != 0 && WeenieObj.IsPK || (state & ObjectInfoState.IsPKLite) != 0 && WeenieObj.IsPKLite);

            var missileIgnore = transition.ObjectInfo.MissileIgnore(this);

            var isCreature = (State & PhysicsState.Missile) != 0 || WeenieObj.IsCreature;

            if ((State & PhysicsState.HasPhysicsBSP) == 0 || missileIgnore || exemption)
            {
                if (PartArray == null || PartArray.GetNumCylsphere() == 0 || missileIgnore || exemption)
                {
                    if (PartArray != null && PartArray.GetNumSphere() != 0 && !missileIgnore && !exemption)
                    {
                        var spheres = PartArray.GetSphere();

                        for (var i = 0; i < spheres.Length; i++)
                        {
                            var intersects = spheres[i].IntersectsSphere(Position, Scale, transition, isCreature);

                            if (intersects != TransitionState.OK)
                                return FindObjCollisionsInner(transition, intersects, ethereal, isCreature);
                        }
                    }
                }
                else
                {
                    var cylSpheres = PartArray.GetCylSphere();

                    for (var i = 0; i < cylSpheres.Length; i++)
                    {
                        var intersects = cylSpheres[i].IntersectsSphere(Position, Scale, transition);

                        if (intersects != TransitionState.OK)
                            return FindObjCollisionsInner(transition, intersects, ethereal, isCreature);
                    }
                }
            }
            else if (PartArray != null)
            {
                var collided = PartArray.FindObjCollisions(transition);

                if (collided != TransitionState.OK)
                    return FindObjCollisionsInner(transition, collided, ethereal, isCreature);
            }

            transition.SpherePath.ObstructionEthereal = false;

            return TransitionState.OK;
        }

        private TransitionState FindObjCollisionsInner(Transition transition, TransitionState result, bool ethereal, bool isCreature)
        {
            if (!transition.SpherePath.StepDown)
            {
                if ((State & PhysicsState.Static) != 0)
                {
                    if ((transition.ObjectInfo.State & ObjectInfoState.Contact) == 0)
                        transition.CollisionInfo.CollidedWithEnvironment = true;
                }
                else if (ethereal || isCreature && (transition.ObjectInfo.State & ObjectInfoState.IgnoreCreatures) != 0)
                {
                    result = TransitionState.OK;
                    transition.CollisionInfo.CollisionNormalValid = false;
                    transition.CollisionInfo.AddObject(this, TransitionState.OK);
                }
                else
                    transition.CollisionInfo.AddObject(this, result);
            }

            transition.SpherePath.ObstructionEthereal = false;

            return result;
        }

        /// <summary>
        /// Whether the spheres of this object reach a sphere or a cylinder of the other. Both must be in the same landblock.
        /// </summary>
        public bool IsTouching(PhysicsObj obj)
        {
            if (CurLandblock != obj.CurLandblock)
                return false;

            var ownSpheres = PartArray.GetSphere();
            var spheres = obj.PartArray.GetSphere();
            var cylSpheres = obj.PartArray.GetCylSphere();

            if (ownSpheres.Length == 0 || spheres.Length == 0 && cylSpheres.Length == 0)
                return false;

            foreach (var ownSphere in ownSpheres)
            {
                foreach (var sphere in spheres)
                {
                    var ownGlobal = new Sphere(Position.Frame.LocalToGlobal(ownSphere.Center), ownSphere.Radius);
                    var otherGlobal = new Sphere(obj.Position.Frame.LocalToGlobal(sphere.Center), sphere.Radius);

                    if (ownGlobal.Intersects(otherGlobal))
                        return true;
                }

                foreach (var cylSphere in cylSpheres)
                {
                    var center = Position.Frame.LocalToGlobal(ownSphere.Center);
                    var lowPoint = obj.Position.Frame.LocalToGlobal(cylSphere.LowPoint);

                    var disp = center - lowPoint;
                    var radsum = ownSphere.Radius + cylSphere.Radius - PhysicsGlobals.Epsilon;

                    if (cylSphere.CollidesWithSphere(ownSphere, disp, radsum))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether the object, where it stands, overlaps the other.
        /// </summary>
        public bool CheckCollision(PhysicsObj obj)
        {
            if ((State & PhysicsState.Static) != 0)
                return false;

            var trans = Transition.MakeTransition();

            trans.InitObject(this, GetObjectInfoState(trans, false));

            if (PartArray != null && PartArray.GetNumSphere() != 0)
                trans.InitSphere(PartArray.GetNumSphere(), PartArray.GetSphere(), Scale);
            else
                trans.InitSphere(1, Sphere.Dummy, Scale);

            trans.InitPath(CurCell, Position, Position);

            var result = trans.CheckCollisions(obj);

            Transition.Release(trans);

            return result;
        }

        public bool CheckContact(bool contact)
        {
            if ((TransientState & TransientStateFlags.Contact) != 0 && Vector3.Dot(Velocity, ContactPlane.Normal) > PhysicsGlobals.Epsilon)
                return false;

            return contact;
        }

        /// <summary>
        /// Whether the object, which cannot be touched now, would overlap another object if it could.
        /// </summary>
        public bool EtherealCheckForCollisions()
        {
            foreach (var shadowObj in shadowObjects)
            {
                if (shadowObj.Cell != null && shadowObj.Cell.CheckCollisions(this))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// What a transition of this object starts from: how it stands and what it touched last. The contact plane and the sliding normal go into the transition.
        /// </summary>
        private ObjectInfoState GetObjectInfoState(Transition transition, bool adminMove)
        {
            var state = ObjectInfoState.Default;

            if ((State & PhysicsState.EdgeSlide) != 0)
                state |= ObjectInfoState.EdgeSlide;

            if (!adminMove)
            {
                if ((TransientState & TransientStateFlags.Contact) != 0)
                {
                    var isWater = (TransientState & TransientStateFlags.WaterContact) != 0;

                    if (CheckContact(true))
                    {
                        transition.InitContactPlane(ContactPlaneCellId, ContactPlane, isWater);

                        state |= ObjectInfoState.Contact;

                        if ((TransientState & TransientStateFlags.OnWalkable) != 0)
                            state |= ObjectInfoState.OnWalkable;
                    }
                    else
                        transition.InitLastKnownContactPlane(ContactPlaneCellId, ContactPlane, isWater);
                }

                if ((TransientState & TransientStateFlags.Sliding) != 0)
                    transition.InitSlidingNormal(SlidingNormal);
            }

            if (PartArray != null && PartArray.AllowsFreeHeading())
                state |= ObjectInfoState.FreeRotate;

            if ((State & PhysicsState.Missile) != 0)
                state |= ObjectInfoState.PathClipped;

            return state;
        }

        /// <summary>
        /// Moves the object from one place to another through whatever is in the way.
        /// </summary>
        /// <returns>The transition, which holds where the object ends up and what it ran into, or null when there is no way.
        /// The caller hands it back with <see cref="Transition.Release"/>.</returns>
        public Transition FindTransition(in WorldPosition oldPos, in WorldPosition newPos, bool adminMove)
        {
            var trans = Transition.MakeTransition();

            trans.InitObject(this, GetObjectInfoState(trans, adminMove));

            if (PartArray == null || PartArray.GetNumSphere() == 0)
                trans.InitSphere(1, Sphere.Dummy, 1.0f);
            else
                trans.InitSphere(PartArray.GetNumSphere(), PartArray.GetSphere(), Scale);

            trans.InitPath(CurCell, oldPos, newPos);

            if ((TransientState & TransientStateFlags.StationaryStuck) != 0)
                trans.CollisionInfo.FramesStationaryFall = 3;
            else if ((TransientState & TransientStateFlags.StationaryStop) != 0)
                trans.CollisionInfo.FramesStationaryFall = 2;
            else if ((TransientState & TransientStateFlags.StationaryFall) != 0)
                trans.CollisionInfo.FramesStationaryFall = 1;

            if (!trans.FindValidPosition())
            {
                Transition.Release(trans);
                return null;
            }

            return trans;
        }

        /// <summary>
        /// Takes over what a transition ran into: reports the collisions and bounces the object off what it hit.
        /// </summary>
        /// <returns>Whether a collision was reported to a host.</returns>
        private bool HandleAllCollisions(CollisionInfo collisions, bool prevHasContact, bool prevOnWalkable)
        {
            var applyBounce = true;

            if (prevOnWalkable && (TransientState & TransientStateFlags.OnWalkable) != 0 && (State & PhysicsState.Sledding) == 0)
                applyBounce = false;

            var retval = false;

            foreach (var collideObject in collisions.CollideObject)
            {
                if (collideObject != null && TrackObjectCollision(collideObject, prevHasContact))
                    retval = true;
            }

            ReportCollisionEnd(false);

            if (CollidingWithEnvironment)
            {
                CollidingWithEnvironment = collisions.CollidedWithEnvironment;
            }
            else if (collisions.CollidedWithEnvironment || !prevOnWalkable && (TransientState & TransientStateFlags.OnWalkable) != 0)
            {
                if (ReportEnvironmentCollision(prevHasContact))
                    retval = true;
            }

            if (collisions.FramesStationaryFall <= 1)
            {
                if (applyBounce && collisions.CollisionNormalValid)
                {
                    if ((State & PhysicsState.Inelastic) != 0)
                    {
                        Velocity = Vector3.Zero;

                        // an object that does not bounce ends its flight here: the host hears of it even when there was a report before
                        ReportEnvironmentCollision(prevHasContact);
                    }
                    else
                    {
                        var collisionAngle = Vector3.Dot(Velocity, collisions.CollisionNormal);

                        if (collisionAngle < 0.0f)
                        {
                            var elasticAngle = -(collisionAngle * (Elasticity + 1.0f));

                            Velocity += collisions.CollisionNormal * elasticAngle;
                        }
                    }
                }
            }
            else
            {
                Velocity = Vector3.Zero;

                if (collisions.FramesStationaryFall == 3)
                {
                    TransientState &= ~TransientStateFlags.StationaryComplete;
                    return retval;
                }
            }

            if (collisions.FramesStationaryFall == 0)
                TransientState &= ~TransientStateFlags.StationaryComplete;
            else if (collisions.FramesStationaryFall == 1)
                TransientState |= TransientStateFlags.StationaryFall;
            else if (collisions.FramesStationaryFall == 2)
                TransientState |= TransientStateFlags.StationaryStop;
            else
                TransientState |= TransientStateFlags.StationaryStuck;

            return retval;
        }

        public bool TrackObjectCollision(PhysicsObj obj, bool prevHasContact)
        {
            if ((obj.State & PhysicsState.Static) != 0)
                return ReportEnvironmentCollision(prevHasContact);

            collisionTable ??= new Dictionary<uint, CollisionRecord>();

            collisionTable[obj.Id] = new CollisionRecord(World.CurrentTime, (obj.State & PhysicsState.Ethereal) != 0);

            return ReportObjectCollision(obj, prevHasContact);
        }

        /// <summary>
        /// Ends the collisions with objects that were not touched for a second, or at once with those that can be passed through.
        /// </summary>
        /// <param name="forceEnd">Ends them all.</param>
        public void ReportCollisionEnd(bool forceEnd)
        {
            if (collisionTable == null || collisionTable.Count == 0)
                return;

            // The list is taken for the call: telling of an end can come back here for another object.
            var ends = endsScratch ?? new List<uint>();

            endsScratch = null;

            foreach (var kvp in collisionTable)
            {
                var deltaTime = World.CurrentTime - kvp.Value.TouchedTime;

                if (deltaTime > 1.0f || kvp.Value.Ethereal && deltaTime > 0.0f || forceEnd)
                    ends.Add(kvp.Key);
            }

            try
            {
                foreach (var end in ends)
                {
                    collisionTable.Remove(end);
                    ReportObjectCollisionEnd(end);
                }
            }
            finally
            {
                ends.Clear();
                endsScratch = ends;
            }
        }

        /// <summary>
        /// Reports again the collisions with the objects this one still touches.
        /// </summary>
        public void ReportCollisionStart()
        {
            if (collisionTable == null)
                return;

            foreach (var objectId in collisionTable.Keys)
            {
                var obj = World.GetObject(objectId);

                if (obj != null)
                    ReportObjectCollision(obj, (TransientState & TransientStateFlags.Contact) != 0);
            }
        }

        private bool ReportEnvironmentCollision(bool prevHasContact)
        {
            if (CollidingWithEnvironment)
                return false;

            var result = false;

            if ((State & PhysicsState.ReportCollisions) != 0 && HasWeenie)
            {
                WeenieObj.DoCollision(new EnvCollisionProfile { Velocity = Velocity, MyContact = prevHasContact });
                result = true;
            }

            CollidingWithEnvironment = true;

            State &= ~PhysicsState.Missile;

            return result;
        }

        private bool ReportObjectCollision(PhysicsObj obj, bool prevHasContact)
        {
            if ((obj.State & PhysicsState.ReportCollisionsAsEnvironment) != 0)
                return ReportEnvironmentCollision(prevHasContact);

            var velocityCollide = Velocity - obj.Velocity;

            var collided = false;

            if ((obj.State & PhysicsState.IgnoreCollisions) == 0)
            {
                if ((State & PhysicsState.ReportCollisions) != 0 && HasWeenie)
                {
                    TellOfCollision(obj, prevHasContact, velocityCollide, obj);
                    collided = true;
                }

                if ((State & PhysicsState.Missile) != 0)
                    State &= ~(PhysicsState.Missile | PhysicsState.AlignPath | PhysicsState.PathClipped);
            }

            if ((obj.State & PhysicsState.ReportCollisions) != 0 && (State & PhysicsState.IgnoreCollisions) == 0 && obj.HasWeenie)
            {
                // the other object is told that it hit itself, as it is today; a host that ignores a collision of an object with itself drops this
                obj.TellOfCollision(this, (obj.TransientState & TransientStateFlags.Contact) != 0, velocityCollide, obj);
                collided = true;
            }

            return collided;
        }

        private void ReportObjectCollisionEnd(uint objectId)
        {
            var collision = World.GetObject(objectId);

            if (collision == null || (collision.State & PhysicsState.ReportCollisionsAsEnvironment) != 0)
                return;

            if ((State & PhysicsState.ReportCollisions) != 0 && HasWeenie)
                WeenieObj.DoCollisionEnd(objectId);

            if ((collision.State & PhysicsState.ReportCollisions) != 0 && collision.HasWeenie)
                collision.WeenieObj.DoCollisionEnd(Id);
        }

        /// <summary>
        /// Tells the host what this object has run into: a missile where it struck, any other object what it met.
        /// </summary>
        /// <param name="target">The object the host is told was hit.</param>
        private void TellOfCollision(PhysicsObj obj, bool amIInContact, Vector3 velocityCollide, PhysicsObj target)
        {
            if ((State & PhysicsState.Missile) != 0)
            {
                WeenieObj.DoCollision(new AtkCollisionProfile(obj.Id, -1, obj.Position.DetermineQuadrant(obj.GetHeight(), Position)), target);
                return;
            }

            var profile = new ObjCollisionProfile(obj.Id, velocityCollide, (obj.State & PhysicsState.Missile) != 0, (obj.TransientState & TransientStateFlags.Contact) != 0, amIInContact);

            WeenieObj.InqCollisionProfile(ref profile);

            WeenieObj.DoCollision(profile, target);
        }
    }
}
