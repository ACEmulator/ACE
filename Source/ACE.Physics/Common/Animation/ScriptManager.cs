using ACE.DatLoader.Entity;
using ACE.DatLoader.FileTypes;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Plays the scripts of an object, one after the other. A script is a list of hooks, each with the time from the script's
    /// start at which it is due.<para />
    /// Retail: ScriptManager. Retail sorts a script's hooks by their time when it reads the script. Here they are played in the
    /// file's order, which is the order of time in every script of the client's dat.
    /// </summary>
    public sealed class ScriptManager
    {
        private sealed class Entry
        {
            public double StartTime;
            public PhysicsScript Script;
            public Entry Next;
        }

        private readonly PhysicsObj physicsObj;

        private Entry current;
        private Entry last;

        // the entry of the script that was played last, for the next one: an effect that lasts starts its script again and again
        private Entry spare;

        private int hookIndex = -1;
        private double nextHookTime;

        public ScriptManager(PhysicsObj physicsObj)
        {
            this.physicsObj = physicsObj;
        }

        /// <summary>
        /// Puts a script behind the ones that wait. It starts when the one before it has played its last hook, or now.
        /// </summary>
        /// <returns>False when the dat has no such script.</returns>
        public bool AddScript(uint scriptId)
        {
            var script = physicsObj.World.Data.GetScript(scriptId);

            // retail reads a script's first hook without looking whether it has one. The dat has no script without hooks.
            if (script == null || script.ScriptData.Count == 0)
                return false;

            var entry = spare ?? new Entry();

            spare = null;
            entry.Script = script;

            if (last != null)
            {
                entry.StartTime = last.StartTime + Length(last.Script);

                last.Next = entry;
                last = entry;
            }
            else
            {
                entry.StartTime = physicsObj.World.CurrentTime;

                current = entry;
                last = entry;
                hookIndex = -1;
                nextHookTime = entry.StartTime + script.ScriptData[0].StartTime;
            }

            return true;
        }

        /// <summary>
        /// Carries out the hooks that are due.
        /// </summary>
        public void UpdateScripts()
        {
            while (current != null && physicsObj.World.CurrentTime >= nextHookTime)
            {
                var hook = NextHook();

                if (hook != null)
                {
                    physicsObj.ExecuteHook(hook);
                    continue;
                }

                // the script has played its last hook
                spare = current;
                current = current.Next;
                hookIndex = -1;

                spare.Script = null;
                spare.Next = null;

                if (current != null)
                    nextHookTime = current.StartTime + current.Script.ScriptData[0].StartTime;
                else
                {
                    nextHookTime = -1.0;
                    last = null;
                }
            }
        }

        /// <summary>
        /// The next hook of the script that is played, and the time at which the one after it is due. Null after the script's last hook.
        /// </summary>
        private AnimationHook NextHook()
        {
            hookIndex++;

            var data = current.Script.ScriptData;

            if (hookIndex >= data.Count)
                return null;

            if (hookIndex + 1 < data.Count)
                nextHookTime = current.StartTime + data[hookIndex + 1].StartTime;
            else if (current.Next != null)
                nextHookTime = current.Next.StartTime + current.Next.Script.ScriptData[0].StartTime;
            else
                nextHookTime = -1.0;

            return data[hookIndex].Hook;
        }

        // retail: PhysicsScript::length, the time of the last hook
        private static double Length(PhysicsScript script)
        {
            return script.ScriptData[script.ScriptData.Count - 1].StartTime;
        }
    }
}
