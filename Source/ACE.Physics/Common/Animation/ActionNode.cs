namespace ACE.Physics.Common
{
    /// <summary>
    /// An action in a movement state: a motion that is played once.
    /// </summary>
    public readonly struct ActionNode
    {
        public readonly uint Action;

        public readonly float Speed;

        /// <summary>
        /// The number the sender gave the action, to tell it from its other actions.
        /// </summary>
        public readonly int Stamp;

        /// <summary>
        /// Whether the object's own player asked for it, and not the server.
        /// </summary>
        public readonly bool Autonomous;

        public ActionNode(uint action, float speed, int stamp, bool autonomous)
        {
            Action = action;
            Speed = speed;
            Stamp = stamp;
            Autonomous = autonomous;
        }
    }
}
