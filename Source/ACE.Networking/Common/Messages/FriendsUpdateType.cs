namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// What an update of the friends list says.
    /// </summary>
    public enum FriendsUpdateType : uint
    {
        /// <summary>
        /// The whole list.
        /// </summary>
        FullList            = 0,
        FriendAdded         = 1,
        FriendRemoved       = 2,
        FriendStatusChanged = 4,
    }
}
