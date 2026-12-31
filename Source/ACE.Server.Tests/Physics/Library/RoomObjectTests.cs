using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Physics.Common;

using EnvCell = global::ACE.Physics.Common.EnvCell;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The objects that the dat places in rooms.
    /// </summary>
    [TestClass]
    public class RoomObjectTests
    {
        /// <summary>
        /// Rooms load one another, and an object can reach into one that is not there yet. Whichever room is asked for first,
        /// the objects end up in every room that they find when they look again with all of the rooms there.
        /// </summary>
        [TestMethod]
        [DataRow(PhysicsRole.Server, false)]
        [DataRow(PhysicsRole.Server, true)]
        [DataRow(PhysicsRole.Client, false)]
        public void RoomObjects_AreInEveryRoomTheyReach(PhysicsRole role, bool lastRoomFirst)
        {
            var world = new PhysicsWorld(DatFiles.Require(), role);
            var inSeveral = 0;

            foreach (var sample in Worlds.Samples().Where(s => s.Cells > 0))
            {
                var firstRoom = (sample.Id & 0xFFFF0000) | 0x100;

                string Rooms(PhysicsObj obj) => string.Join(" ", obj.ShadowObjects.Select(s => s.Cell.Id).Where(id => id >= firstRoom && id < sample.Id).Order().Select(id => id.ToString("X8")));

                for (var i = 0; i < sample.Cells; i++)
                    world.GetLandCell(firstRoom + (uint)(lastRoomFirst ? sample.Cells - 1 - i : i));

                for (var i = 0; i < sample.Cells; i++)
                {
                    foreach (var obj in ((EnvCell)world.GetLandCell(firstRoom + (uint)i)).StaticObjects)
                    {
                        Assert.IsFalse(obj.HasMissingCells, Worlds.Describe(obj));

                        var rooms = Rooms(obj);

                        obj.CalcCrossCellsStatic();

                        Assert.AreEqual(Rooms(obj), rooms, $"{Worlds.Describe(obj)} rooms it reaches into");

                        if (obj.ShadowObjects.Count > 1)
                            inSeveral++;
                    }
                }
            }

            Assert.IsGreaterThan(1000, inSeveral);
        }
    }
}
