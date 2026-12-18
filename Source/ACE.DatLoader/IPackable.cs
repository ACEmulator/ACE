using System.IO;

namespace ACE.DatLoader
{
    /// <summary>
    /// Writes an object the way its Unpack reads it.
    /// </summary>
    public interface IPackable
    {
        void Pack(BinaryWriter writer);
    }
}
