using System;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common.Cryptography;

namespace ACE.Networking.Tests
{
    [TestClass]
    public class Hash32Tests
    {
        /// <summary>
        /// The overload for a read-only span is the one that this library uses. The other two are the ones that packets have always been summed with.
        /// </summary>
        [TestMethod]
        public void TheReadOnlySpanOverload_SumsAsTheOthersDo()
        {
            var random = new Random(2017);
            var data = new byte[1024];

            for (var i = 0; i < 20000; i++)
            {
                random.NextBytes(data);

                // Every length up to 64, so that every count of left-over bytes comes up often
                var length = i < 6500 ? i % 65 : random.Next(data.Length + 1);
                var offset = random.Next(data.Length - length + 1);

                var expected = Hash32.Calculate(data, offset, length);

                Assert.AreEqual(expected, Hash32.Calculate(data.AsSpan(offset, length), length), $"Length {length}");
                Assert.AreEqual(expected, Hash32.Calculate(new ReadOnlySpan<byte>(data, offset, length)), $"Length {length}");
            }
        }
    }
}
