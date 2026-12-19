using System.Collections.Generic;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The motions an object is in, as its motion table sees them: a style (the stance), a substate (what it does in that stance),
    /// modifiers on top of the substate, and the actions that are being played.
    /// </summary>
    public sealed class MotionState
    {
        public uint Style;

        public uint Substate;

        public float SubstateMod = 1.0f;

        /// <summary>
        /// The newest first.
        /// </summary>
        public readonly LinkedList<MotionEntry> Modifiers = new LinkedList<MotionEntry>();

        /// <summary>
        /// The oldest first.
        /// </summary>
        public readonly LinkedList<MotionEntry> Actions = new LinkedList<MotionEntry>();

        /// <summary>
        /// How many times over the motion table is starting the modifiers again at the moment.
        /// </summary>
        internal int ReModifyDepth;

        /// <summary>
        /// Whether that was found to have no end. It is then given up at every level.
        /// </summary>
        internal bool ReModifyIsEndless;

        public void AddAction(uint action, float speedMod)
        {
            Actions.AddLast(new MotionEntry(action, speedMod));
        }

        /// <returns>False when the motion is the substate or a modifier already. Nothing is added then.</returns>
        public bool AddModifier(uint modifier, float speedMod)
        {
            if (Substate == modifier)
                return false;

            foreach (var entry in Modifiers)
            {
                if (entry.Id == modifier)
                    return false;
            }

            AddModifierNoCheck(modifier, speedMod);
            return true;
        }

        public void AddModifierNoCheck(uint modifier, float speedMod)
        {
            NodePool<MotionEntry>.AddFirst(Modifiers, new MotionEntry(modifier, speedMod));
        }

        public void ClearActions()
        {
            Actions.Clear();
        }

        public void ClearModifiers()
        {
            while (Modifiers.First != null)
                NodePool<MotionEntry>.Remove(Modifiers, Modifiers.First);
        }

        public void RemoveActionHead()
        {
            if (Actions.Count > 0)
                Actions.RemoveFirst();
        }

        public void RemoveModifier(LinkedListNode<MotionEntry> modifier)
        {
            if (modifier == null)
                return;

            NodePool<MotionEntry>.Remove(Modifiers, modifier);
        }
    }
}
