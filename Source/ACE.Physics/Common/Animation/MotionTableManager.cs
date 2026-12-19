using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What one object does with its motion table: the motions it is in, and the motions it has started and whose animations are still to be played.
    /// </summary>
    public sealed class MotionTableManager
    {
        private readonly PhysicsData data;

        /// <summary>
        /// The object that is told when a motion is done.
        /// </summary>
        public PhysicsObj PhysicsObj;

        public MotionTable Table;

        public readonly MotionState State = new MotionState();

        /// <summary>
        /// The animations that have ended since the motion at the head of <see cref="PendingAnimations"/> was started.
        /// </summary>
        public uint AnimationCounter;

        public readonly LinkedList<AnimNode> PendingAnimations = new LinkedList<AnimNode>();

        public MotionTableManager(PhysicsData data)
        {
            this.data = data;
        }

        public MotionTableManager(PhysicsData data, uint motionTableId)
        {
            this.data = data;

            if (motionTableId != 0)
                SetMotionTableId(motionTableId);
        }

        /// <summary>
        /// One of the sequence's animations has ended. Every motion at the head of the queue whose animations have all ended is done.
        /// </summary>
        public void AnimationDone(bool success)
        {
            var node = PendingAnimations.First;

            if (node != null)
            {
                AnimationCounter++;

                do
                {
                    var entry = node.Value;

                    if (entry.NumAnims > AnimationCounter)
                        break;

                    if ((entry.Motion & (uint)CommandMask.Action) != 0)
                        State.RemoveActionHead();

                    var motionId = entry.Motion;
                    PhysicsObj.MotionDone(motionId, success);
                    AnimationCounter -= entry.NumAnims;

                    if (PendingAnimations.First != null)
                        NodePool<AnimNode>.Remove(PendingAnimations, PendingAnimations.First);

                    PhysicsObj.WeenieObj.OnMotionDone(motionId, success);

                    node = PendingAnimations.First;
                }
                while (node != null);

                if (AnimationCounter != 0 && node == null)
                    AnimationCounter = 0;
            }
        }

        /// <summary>
        /// The motions at the head of the queue that have no animation to wait for are done.
        /// </summary>
        public void CheckForCompletedMotions()
        {
            while (PendingAnimations.First != null)
            {
                var pendingAnimation = PendingAnimations.First;

                if (pendingAnimation.Value.NumAnims != 0)
                    return;

                var motionId = pendingAnimation.Value.Motion;

                if ((motionId & (uint)CommandMask.Action) != 0)
                    State.RemoveActionHead();

                PhysicsObj.MotionDone(motionId, true);

                // the head as it is now, as in the retail client: telling of the motion can change the queue
                if (PendingAnimations.First != null)
                    NodePool<AnimNode>.Remove(PendingAnimations, PendingAnimations.First);

                PhysicsObj.WeenieObj.OnMotionDone(motionId, true);
            }
        }

        /// <summary>
        /// The id that the table itself has: 0 without a table, and for a table that the portal dat does not have.
        /// </summary>
        public uint GetMotionTableId()
        {
            return Table == null ? 0u : Table.Id;
        }

        public void SetMotionTableId(uint motionTableId)
        {
            Table = data.GetMotionTable(motionTableId);
        }

        public void SetPhysicsObject(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }

        /// <summary>
        /// The links are dropped and every pending motion is done, without success.
        /// </summary>
        public void HandleEnterWorld(Sequence sequence)
        {
            sequence.RemoveAllLinkAnimations();

            while (PendingAnimations.Count > 0)
                AnimationDone(false);
        }

        public void HandleExitWorld()
        {
            while (PendingAnimations.Count > 0)
                AnimationDone(false);
        }

        /// <summary>
        /// Starts or stops a motion on the sequence, and queues it to be told of when its animations have been played.
        /// </summary>
        /// <param name="type">An interpreted command, a stop of one, or a stop of everything. Any other type does nothing.</param>
        /// <param name="motion">Not read for a stop of everything.</param>
        /// <param name="speed">Read for an interpreted command only.</param>
        public WeenieError PerformMovement(MovementType type, uint motion, float speed, Sequence sequence)
        {
            if (Table == null)
                return WeenieError.NoAnimationTable;

            uint numAnims;

            switch (type)
            {
                case MovementType.InterpretedCommand:
                    if (!Table.DoObjectMotion(motion, State, sequence, speed, out numAnims))
                        return WeenieError.NoMtableData;

                    AddToQueue(motion, numAnims, sequence);
                    return WeenieError.None;

                case MovementType.StopInterpretedCommand:
                    if (!Table.StopObjectMotion(motion, State, sequence, out numAnims))
                        return WeenieError.NoMtableData;

                    AddToQueue((uint)MotionCommand.Ready, numAnims, sequence);
                    return WeenieError.None;

                case MovementType.StopCompletely:
                    Table.StopObjectCompletely(State, sequence, out numAnims);
                    AddToQueue((uint)MotionCommand.Ready, numAnims, sequence);
                    return WeenieError.None;

                default:
                    return WeenieError.None;
            }
        }

        public void UseTime()
        {
            CheckForCompletedMotions();
        }

        /// <summary>
        /// Puts the object in the table's default state. Without a table, or a default state in it, only the wait for it is queued.
        /// </summary>
        public void InitializeState(Sequence sequence)
        {
            uint numAnims = 0;

            if (Table != null)
                Table.SetDefaultState(State, sequence, ref numAnims);

            AddToQueue((uint)MotionCommand.Ready, numAnims, sequence);
        }

        private void AddToQueue(uint motion, uint numAnims, Sequence sequence)
        {
            NodePool<AnimNode>.AddLast(PendingAnimations, new AnimNode(motion, numAnims));
            RemoveRedundantLinks(sequence);
        }

        /// <summary>
        /// When a queued motion brings the object back to a motion that an earlier entry of the queue already leads to,
        /// the animations queued after that earlier entry are not played.
        /// </summary>
        private void RemoveRedundantLinks(Sequence sequence)
        {
            var node = PendingAnimations.Last;

            while (node != null)
            {
                var entry = node.Value;

                if (entry.NumAnims != 0)
                {
                    if ((entry.Motion & (uint)CommandMask.SubState) == 0 || (entry.Motion & (uint)CommandMask.Modifier) != 0)
                    {
                        if ((entry.Motion & (uint)CommandMask.Style) == 0)
                            return;

                        if (RemoveRedundantLinksInner(node, sequence, true))
                            return;
                    }
                    else
                    {
                        if (RemoveRedundantLinksInner(node, sequence, false))
                            return;
                    }
                }

                node = node.Previous;
            }
        }

        /// <param name="style">The entry is a change of style. Otherwise it is a substate.</param>
        /// <returns>True when the search is over: an earlier entry of the same motion was found, or one that the search does not go past.</returns>
        private bool RemoveRedundantLinksInner(LinkedListNode<AnimNode> node, Sequence sequence, bool style)
        {
            var entry = node.Value;
            var prev = node.Previous;

            // the classes of motion that end the search: for a style, substates, modifiers and actions; for a substate, styles, modifiers and actions
            var barrier = style ? 0x70000000 : 0xB0000000;

            while (prev != null)
            {
                var prevEntry = prev.Value;

                if (entry.Motion == prevEntry.Motion && (style || prevEntry.NumAnims != 0))
                {
                    TruncateAnimationList(prev, sequence);
                    return true;
                }

                if (prevEntry.NumAnims != 0 && (prevEntry.Motion & barrier) != 0)
                    return true;

                prev = prev.Previous;
            }

            return false;
        }

        /// <summary>
        /// Takes the animations of every entry after <paramref name="node"/> out of the sequence. The entries stay, with nothing to wait for.
        /// </summary>
        private void TruncateAnimationList(LinkedListNode<AnimNode> node, Sequence sequence)
        {
            if (node == null)
                return;

            uint totalAnims = 0;
            var entry = PendingAnimations.Last;

            while (entry != node)
            {
                if (entry == null)
                    return;

                totalAnims += entry.Value.NumAnims;
                entry.ValueRef.NumAnims = 0;
                entry = entry.Previous;
            }

            sequence.RemoveLinkAnimations(totalAnims);
        }
    }
}
