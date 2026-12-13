using System;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Server.Network.Sequence;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// GetCurrentSequenceValue and GetNextSequenceValue return a sequence's value without a byte array.
    /// They must give what GetCurrentSequence and GetNextSequence give, and move the sequence the same way.
    /// </summary>
    [TestClass]
    public class SequenceManagerTests
    {
        private static readonly SequenceType[] PositionUpdateSequences = { SequenceType.ObjectInstance, SequenceType.ObjectPosition, SequenceType.ObjectTeleport, SequenceType.ObjectForcePosition };

        [TestMethod]
        public void ValuesMatchTheByteArrays()
        {
            foreach (var type in PositionUpdateSequences)
            {
                foreach (var start in new ushort[] { 0, 1, 255, 256, 0x7FFF, 0x8000, 0xFFFE, 0xFFFF })
                {
                    var bytes = new SequenceManager();
                    var values = new SequenceManager();

                    bytes.SetSequence(type, new UShortSequence(start));
                    values.SetSequence(type, new UShortSequence(start));

                    Assert.AreEqual(BitConverter.ToUInt16(bytes.GetCurrentSequence(type)), values.GetCurrentSequenceValue(type));

                    // three steps, so that a sequence that starts at 0xFFFE passes its wrap
                    for (var i = 0; i < 3; i++)
                    {
                        Assert.AreEqual(BitConverter.ToUInt16(bytes.GetNextSequence(type)), values.GetNextSequenceValue(type));
                        Assert.AreEqual(BitConverter.ToUInt16(bytes.GetCurrentSequence(type)), values.GetCurrentSequenceValue(type));
                    }
                }
            }
        }

        [TestMethod]
        public void ANewSequenceStartsTheSame()
        {
            foreach (var type in PositionUpdateSequences)
            {
                var bytes = new SequenceManager();
                var values = new SequenceManager();

                Assert.AreEqual(BitConverter.ToUInt16(bytes.GetCurrentSequence(type)), values.GetCurrentSequenceValue(type));
                Assert.AreEqual(BitConverter.ToUInt16(bytes.GetNextSequence(type)), values.GetNextSequenceValue(type));
            }
        }
    }
}
