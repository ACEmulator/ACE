using ACE.DatLoader;
using ACE.Entity;
using ACE.Physics.Common;
using ACE.Server.Entity;

namespace ACE.Server.Managers
{
    /// <summary>
    /// The server's physics world: its landblocks and cells, its objects and its clock.
    /// </summary>
    public static class PhysicsManager
    {
        private static readonly object worldLock = new object();

        private static PhysicsWorld world;

        /// <summary>
        /// Made from the dat files when it is first asked for.
        /// </summary>
        public static PhysicsWorld World
        {
            get
            {
                if (world != null)
                    return world;

                lock (worldLock)
                {
                    if (world == null)
                    {
                        var data = new PhysicsData(DatManager.PortalDat, DatManager.CellDat);

                        world = new PhysicsWorld(data)
                        {
                            CurrentTime = Timers.PortalYearTicks,

                            // the server keeps the landblocks: a physics landblock is its server landblock's
                            LandblockSource = id => LandblockManager.GetLandblock(new LandblockId(id), false, false).PhysicsLandblock
                        };
                    }

                    return world;
                }
            }
        }

        public static PhysicsData Data => World.Data;

        /// <summary>
        /// The time of the physics, which is Timers.PortalYearTicks.
        /// </summary>
        public static double CurrentTime => Timers.PortalYearTicks;

        // Timers.PortalYearTicks tells of every change
        internal static void SetTime(double time)
        {
            var current = world;

            if (current != null)
                current.CurrentTime = time;
        }
    }
}
