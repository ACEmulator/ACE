using System;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class PlacementType : IUnpackable, IPackable
    {
        public AnimationFrame AnimFrame { get; set; } = new AnimationFrame();

        /// <summary>
        /// You must use the Unpack(BinaryReader reader, int numParts) method.
        /// </summary>
        /// <exception cref="NotSupportedException">You must use the Unpack(BinaryReader reader, int numParts) method.</exception>
        public void Unpack(BinaryReader reader)
        {
            throw new NotSupportedException();
        }

        public void Pack(BinaryWriter writer)
        {
            AnimFrame.Pack(writer);
        }

        public void Unpack(BinaryReader reader, uint numParts)
        {
            AnimFrame.Unpack(reader, numParts);
        }
    }
}
