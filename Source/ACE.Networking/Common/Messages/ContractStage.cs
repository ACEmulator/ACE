namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// How far the player's character is with a contract.
    /// </summary>
    public enum ContractStage : uint
    {
        Available           = 0x1,
        InProgress          = 0x2,
        DoneOrPendingRepeat = 0x3,
        ProgressCounter     = 0x4,
    }
}
