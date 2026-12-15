using System.Collections.Generic;

namespace ACE.Physics.Client
{
    /// <summary>
    /// The commands of one kind that a player holds at the same time: the keys held down, and at most one command from the mouse.
    /// The newest is the one that counts.
    /// </summary>
    internal sealed class CommandList
    {
        // the newest is the last
        private readonly List<CommandListElement> commands = new List<CommandListElement>();

        public bool IsEmpty => commands.Count == 0;

        public CommandListElement Head => commands[commands.Count - 1];

        public bool HeadIsMouse => commands.Count != 0 && commands[commands.Count - 1].Mouse;

        public void AddCommand(uint command, float speed, bool mouse, bool holdRun)
        {
            if (mouse)
                RemoveCommand(command, true);

            commands.Add(new CommandListElement(command, speed, mouse, holdRun));
        }

        /// <summary>
        /// Takes out the newest key with the command, or the mouse's command whatever it is.
        /// </summary>
        /// <returns>Whether the one taken out was the one that counted.</returns>
        public bool RemoveCommand(uint command, bool mouse)
        {
            for (var i = commands.Count - 1; i >= 0; i--)
            {
                var element = commands[i];

                if (element.Mouse != mouse || !mouse && element.Command != command)
                    continue;

                commands.RemoveAt(i);

                return i == commands.Count;
            }

            return false;
        }

        public void ClearAllCommands()
        {
            commands.Clear();
        }

        public void ClearKeyboardCommands()
        {
            commands.RemoveAll(static element => !element.Mouse);
        }
    }
}
