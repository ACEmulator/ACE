namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// What the server made of a new character.<para />
    /// retail: CG_VERIFICATION_RESPONSE
    /// </summary>
    public enum CharacterGenerationVerificationResponse : uint
    {
        Undef                = 0,
        Ok                   = 1,
        Pending              = 2,
        NameInUse            = 3,
        NameBanned           = 4,
        Corrupt              = 5,
        DatabaseDown         = 6,
        AdminPrivilegeDenied = 7,
    }
}
