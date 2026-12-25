namespace ACE.Server.Network.Structure
{
    /// <summary>
    /// Set of information related to a house guest
    /// </summary>
    public class GuestInfo
    {
        public bool ItemStoragePermission;  // False = access to house, True = access to house+storage
        public string GuestName;            // Name of the guest

        public GuestInfo()
        {
        }

        public GuestInfo(bool itemStoragePermission, string name)
        {
            ItemStoragePermission = itemStoragePermission;
            GuestName = name;
        }
    }
}
