using ACE.Entity;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;

using MoveToStateMessage = ACE.Networking.Common.Messages.GameActions.GameActionMoveToState;

namespace ACE.Server.Network.Structure
{
    /// <summary>
    /// Client sends this structure in F61C - MoveToState
    /// </summary>
    public class MoveToState
    {
        public WorldObject WorldObject;

        public RawMotionState RawMotionState;       // the raw movement commands sent by the client
                                                    // these are in turn translated to an InterpretedMotionState
        public Position Position;

        public ushort InstanceSequence;
        public ushort ServerControlSequence;
        public ushort TeleportSequence;
        public ushort ForcePositionSequence;

        public byte ContactLongJump;

        // not sent in packet directly as bools, parsed from above
        public bool Contact;                // verify: contact (indicates if player is on ground), or sticky bit?
        public bool StandingLongJump;

        public MoveToState() { }

        public MoveToState(WorldObject wo, in MoveToStateMessage message)
        {
            WorldObject = wo;

            RawMotionState = new RawMotionState(this, message.State);

            Position = message.Position.ReceivedPosition();

            InstanceSequence = message.InstanceSequence;
            ServerControlSequence = message.ServerControlSequence;
            TeleportSequence = message.TeleportSequence;
            ForcePositionSequence = message.ForcePositionSequence;

            Contact = message.Contact;
            StandingLongJump = message.StandingLongJump;

            ContactLongJump = (byte)((Contact ? 0x1 : 0) | (StandingLongJump ? 0x2 : 0));
        }
    }
}
