using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A motion that an object has started and that has not ended yet.
    /// </summary>
    public readonly struct MotionNode
    {
        public readonly int ContextId;

        public readonly uint Motion;

        public readonly WeenieError JumpErrorCode;

        public MotionNode(int contextId, uint motion, WeenieError jumpErrorCode)
        {
            ContextId = contextId;
            Motion = motion;
            JumpErrorCode = jumpErrorCode;
        }
    }
}
