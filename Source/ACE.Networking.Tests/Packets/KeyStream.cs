using System;
using System.Collections.Generic;

using ACE.Common.Cryptography;

namespace ACE.Networking.Tests.Packets
{
    /// <summary>
    /// The checksum keys of one direction of a connection.<para />
    /// The sender takes one key from its generator for each new packet sequence, in order, and its first sequenced packet is number 2.
    /// </summary>
    internal sealed class KeyStream
    {
        private readonly ISAAC generator;
        private readonly List<uint> keys = new List<uint>();

        public KeyStream(uint seed)
        {
            generator = new ISAAC(BitConverter.GetBytes(seed));
        }

        public uint this[uint sequence]
        {
            get
            {
                var index = checked((int)(sequence - 2));

                while (keys.Count <= index)
                    keys.Add(generator.Next());

                return keys[index];
            }
        }
    }
}
