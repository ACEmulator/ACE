using System;
using System.IO;

using ACE.Entity.Enum;

namespace ACE.DatLoader.Entity
{
    public class BSPTree : IUnpackable, IPackable
    {
        public BSPNode RootNode { get; set; } = new BSPNode();

        /// <summary>
        /// You must use the Unpack(BinaryReader reader, BSPType treeType) method.
        /// </summary>
        /// <exception cref="NotSupportedException">You must use the Unpack(BinaryReader reader, BSPType treeType) method.</exception>
        public void Unpack(BinaryReader reader)
        {
            throw new NotSupportedException();
        }

        public void Unpack(BinaryReader reader, BSPType treeType)
        {
            RootNode = BSPNode.ReadNode(reader, treeType);
        }

        public void Pack(BinaryWriter writer)
        {
            throw new NotSupportedException();
        }

        public void Pack(BinaryWriter writer, BSPType treeType)
        {
            RootNode.Pack(writer, treeType);
        }
    }
}
