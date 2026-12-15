namespace ACE.Physics.Client
{
    /// <summary>
    /// A command that a player holds: a key held down, or what the mouse asks for.
    /// </summary>
    internal readonly struct CommandListElement
    {
        public readonly uint Command;
        public readonly float Speed;
        public readonly bool Mouse;
        public readonly bool HoldRun;

        public CommandListElement(uint command, float speed, bool mouse, bool holdRun)
        {
            Command = command;
            Speed = speed;
            Mouse = mouse;
            HoldRun = holdRun;
        }
    }
}
