using ACE.Physics.Common;

namespace ACE.Physics.Client
{
    /// <summary>
    /// The four counters of the server that a client sends back with its player's movement, so that the server can tell what the client
    /// had seen when it sent it.
    /// </summary>
    public readonly struct MovementStamps
    {
        public readonly ushort Instance;
        public readonly ushort ServerControlledMove;
        public readonly ushort Teleport;
        public readonly ushort ForcePosition;

        public MovementStamps(PhysicsObj obj)
        {
            var times = obj.UpdateTimes;

            Instance = (ushort)times[(int)PhysicsTimeStamp.Instance];
            ServerControlledMove = (ushort)times[(int)PhysicsTimeStamp.ServerControlledMove];
            Teleport = (ushort)times[(int)PhysicsTimeStamp.Teleport];
            ForcePosition = (ushort)times[(int)PhysicsTimeStamp.ForcePosition];
        }
    }
}
