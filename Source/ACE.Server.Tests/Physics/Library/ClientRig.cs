using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Physics.Common;

using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;
using TransientStateFlags = global::ACE.Physics.Common.TransientStateFlags;
using WeenieObject = global::ACE.Physics.Common.WeenieObject;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// A client's world for a test: humans on a level piece of land without buildings, and a clock.
    /// </summary>
    internal sealed class ClientRig : IDisposable
    {
        public const double Tick = 1.0 / 60;
        public const uint Human = 0x02000001;
        public const uint HumanMotionTable = 0x09000001;

        public readonly PhysicsWorld World;

        private readonly List<PhysicsObj> objects = new List<PhysicsObj>();
        private readonly uint land;

        private double now;
        private uint nextId;

        public ClientRig(double startTime, uint firstId)
        {
            World = Worlds.RequireClient();

            now = startTime;
            nextId = firstId;

            World.CurrentTime = now;
            World.PlayerObject = null;

            land = LevelLand();
        }

        public double Now => now;

        public void Dispose()
        {
            World.PlayerObject = null;

            foreach (var obj in objects)
                obj.DestroyObject();
        }

        /// <summary>
        /// A human at rest on the ground, on the line through the middle of the land from west to east.
        /// </summary>
        /// <param name="heading">Where it looks: 0 is north, 90 is east.</param>
        public PhysicsObj Place(float x, WeenieObject weenie = null, float heading = 0.0f)
        {
            var obj = TryPlace(land, x, weenie, heading);

            Assert.IsNotNull(obj, "the object found no place to stand");

            return obj;
        }

        private PhysicsObj TryPlace(uint landblockId, float x, WeenieObject weenie, float heading)
        {
            var point = new Vector3(x, 96.0f, 0);

            point.Z = World.GetLandblock(landblockId).GetZ(point) + 0.05f;

            var frame = new WorldFrame(point, Quaternion.Identity);

            frame.SetHeading(heading);

            var obj = new PhysicsObj(World);

            obj.MakeAnimObject(Human, true);
            obj.SetObjectId(nextId++);

            if (weenie != null)
                obj.SetWeenieObj(weenie);

            obj.SetMotionTableId(HumanMotionTable);
            obj.State = PhysicsState.Gravity | PhysicsState.ReportCollisions;

            var cellId = LandDefs.GetOutdoorCell(landblockId, point);

            obj.Position.Cell = cellId;

            objects.Add(obj);

            if (!obj.EnterWorld(new WorldPosition(cellId, frame)) || obj.CurCell == null)
                return null;

            Simulate(1.0);

            // on the ground, and not in water: there the ground is not where the land is
            if (!IsOnTheGround(obj) || (obj.TransientState & TransientStateFlags.WaterContact) != 0)
                return null;

            return obj;
        }

        /// <summary>
        /// An object that another carries.
        /// </summary>
        public PhysicsObj Carried(PhysicsObj parent)
        {
            var obj = new PhysicsObj(World);

            obj.MakeAnimObject(Human, true);
            obj.SetObjectId(nextId++);

            objects.Add(obj);

            Assert.IsTrue(obj.SetParent(parent, -1, WorldFrame.Identity), "the object could not be given to the other");

            return obj;
        }

        public static bool IsOnTheGround(PhysicsObj obj)
        {
            const TransientStateFlags onGround = TransientStateFlags.Contact | TransientStateFlags.OnWalkable;

            return (obj.TransientState & onGround) == onGround;
        }

        /// <summary>
        /// Moves the clock on and updates one object, whatever the time since its last update.
        /// </summary>
        public bool Step(PhysicsObj obj, double seconds)
        {
            now += seconds;
            World.CurrentTime = now;

            return obj.UpdateObject();
        }

        /// <summary>
        /// The frames of a client, sixty a second: the clock moves on and the world updates its objects when it is time to.
        /// </summary>
        /// <param name="afterUpdate">What a client does after its objects were updated.</param>
        public void Simulate(double seconds, Action afterUpdate = null)
        {
            for (var frames = (int)Math.Round(seconds / Tick); frames > 0; frames--)
            {
                now += Tick;
                World.CurrentTime = now;

                if (World.UpdateObjects() && afterUpdate != null)
                    afterUpdate();
            }
        }

        /// <summary>
        /// A place on the ground a distance to the east of the object.
        /// </summary>
        public WorldPosition Ahead(PhysicsObj obj, float distance)
        {
            var point = obj.Position.Frame.Origin + new Vector3(distance, 0, 0);

            Assert.IsLessThan(190.0f, point.X);

            point.Z = World.GetLandblock(land).GetZ(point) + 0.005f;

            return new WorldPosition(LandDefs.GetOutdoorCell(land, point), point, obj.Position.Frame.Orientation);
        }

        // a landblock without buildings whose line through the middle from west to east is nearly level, and dry in the middle
        private uint LevelLand()
        {
            foreach (var sample in Worlds.Samples().Where(s => s.Buildings == 0 && s.Cells == 0))
            {
                var landblock = World.GetLandblock(sample.Id);

                if (landblock == null)
                    continue;

                var lowest = float.MaxValue;
                var highest = float.MinValue;

                for (var x = 12.0f; x < 190.0f; x += 6.0f)
                {
                    var z = landblock.GetZ(new Vector3(x, 96.0f, 0));

                    lowest = Math.Min(lowest, z);
                    highest = Math.Max(highest, z);
                }

                if (highest - lowest >= 1.0f)
                    continue;

                var probe = TryPlace(sample.Id, 96.0f, null, 0.0f);

                // the probe goes again: it would stand in the way
                objects.Remove(objects[objects.Count - 1]);

                if (probe != null)
                {
                    probe.DestroyObject();

                    return sample.Id;
                }
            }

            Assert.Inconclusive("none of the sampled landblocks is level");

            return 0;
        }
    }
}
