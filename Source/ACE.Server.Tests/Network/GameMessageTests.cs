using System;
using System.IO;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// A message can be built before its constructor runs: StartBuild, FinishBuild and the constructor that takes the array.
    /// It must be the message that a stream constructor makes of the same writes, and Data and Writer must still work on it.
    /// </summary>
    [TestClass]
    public class GameMessageTests
    {
        private class StreamMessage : GameMessage
        {
            public StreamMessage(GameMessageOpcode opcode, byte[] body)
                : base(opcode, GameMessageGroup.SmartboxQueue)
            {
                Writer.Write(body);
            }

            public void Append(byte[] more)
            {
                Writer.Write(more);
            }
        }

        private class BuiltMessage : GameMessage
        {
            public BuiltMessage(GameMessageOpcode opcode, byte[] body, Action duringBuild = null)
                : base(opcode, GameMessageGroup.UIQueue, Build(opcode, body, duringBuild))
            {
            }

            public BuiltMessage(byte[] data)
                : base(GameMessageOpcode.None, GameMessageGroup.UIQueue, data)
            {
            }

            public void Append(byte[] more)
            {
                Writer.Write(more);
            }

            private static byte[] Build(GameMessageOpcode opcode, byte[] body, Action duringBuild)
            {
                var writer = StartBuild(opcode);

                var half = body.Length / 2;

                writer.Write(body, 0, half);
                duringBuild?.Invoke();
                writer.Write(body, half, body.Length - half);

                return FinishBuild(writer);
            }
        }

        private static byte[] Body(int length, int seed)
        {
            var body = new byte[length];
            new Random(seed).NextBytes(body);
            return body;
        }

        [TestMethod]
        public void BuiltMessageIsTheStreamMessage()
        {
            // 252 and 253: with the opcode, the last length that fits the build writer's first buffer and the first that does not.
            // The order matters too: a short message follows a long one, and must have nothing of it.
            foreach (var length in new[] { 0, 1, 12, 2000, 3, 252, 253, 448, 449, 64 })
            {
                foreach (var opcode in new[] { GameMessageOpcode.None, GameMessageOpcode.Sound })
                {
                    var body = Body(length, length);

                    var expected = new StreamMessage(opcode, body).Data.ToArray();
                    var built = new BuiltMessage(opcode, body);

                    Assert.AreEqual(opcode, built.Opcode);
                    Assert.AreEqual(GameMessageGroup.UIQueue, built.Group);
                    Assert.AreEqual(length + (opcode == GameMessageOpcode.None ? 0 : 4), expected.Length);

                    var data = built.Data;

                    Assert.AreSame(data, built.Data);
                    CollectionAssert.AreEqual(expected, data.ToArray());
                    Assert.AreEqual(data.Length, data.Position);
                }
            }
        }

        [TestMethod]
        public void WriterAppendsToABuiltMessage()
        {
            var body = Body(40, 1);
            var more = Body(300, 2);

            var stream = new StreamMessage(GameMessageOpcode.Sound, body);
            var built = new BuiltMessage(GameMessageOpcode.Sound, body);

            stream.Append(more);
            built.Append(more);
            built.Append(more);
            stream.Append(more);

            CollectionAssert.AreEqual(stream.Data.ToArray(), built.Data.ToArray());
            Assert.AreEqual(4 + 40 + 300 + 300, built.Data.Length);
        }

        [TestMethod]
        public void MessageBuiltDuringAnotherBuild()
        {
            var outerBody = Body(100, 3);
            var innerBody = Body(30, 4);
            var innermostBody = Body(500, 5);

            BuiltMessage inner = null;
            BuiltMessage innermost = null;

            var outer = new BuiltMessage(GameMessageOpcode.Sound, outerBody,
                () => inner = new BuiltMessage(GameMessageOpcode.PlayEffect, innerBody,
                    () => innermost = new BuiltMessage(GameMessageOpcode.None, innermostBody)));

            CollectionAssert.AreEqual(new StreamMessage(GameMessageOpcode.Sound, outerBody).Data.ToArray(), outer.Data.ToArray());
            CollectionAssert.AreEqual(new StreamMessage(GameMessageOpcode.PlayEffect, innerBody).Data.ToArray(), inner.Data.ToArray());
            CollectionAssert.AreEqual(innermostBody, innermost.Data.ToArray());

            // and the build after them
            CollectionAssert.AreEqual(innerBody, new BuiltMessage(GameMessageOpcode.None, innerBody).Data.ToArray());
        }

        [TestMethod]
        public void BuildAfterAFailedBuild()
        {
            var body = Body(60, 6);

            Assert.ThrowsExactly<InvalidOperationException>(() => new BuiltMessage(GameMessageOpcode.Sound, Body(200, 7), () => throw new InvalidOperationException()));

            CollectionAssert.AreEqual(new StreamMessage(GameMessageOpcode.Sound, body).Data.ToArray(), new BuiltMessage(GameMessageOpcode.Sound, body).Data.ToArray());
            CollectionAssert.AreEqual(body, new BuiltMessage(GameMessageOpcode.None, body).Data.ToArray());
        }

        [TestMethod]
        public void DataIsACopyThatCanGrow()
        {
            var bytes = Body(20, 8);
            var message = new BuiltMessage(bytes);

            CollectionAssert.AreEqual(bytes, message.Data.ToArray());

            message.Append(Body(1000, 9));

            Assert.AreEqual(1020, message.Data.Length);
            CollectionAssert.AreEqual(Body(20, 8), bytes);
        }

        [TestMethod]
        public void TheArrayIsRequired()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new BuiltMessage(null));
        }

        /// <summary>
        /// The sound and the script are built this way. Their bytes: the opcode, the object, the sound or the script, and the volume or the speed.
        /// </summary>
        [TestMethod]
        public void SoundAndScriptBytes()
        {
            var guid = new ObjectGuid(0x80001234);

            var expected = new MemoryStream();
            var writer = new BinaryWriter(expected);

            writer.Write((uint)GameMessageOpcode.Sound);
            writer.Write(guid.Full);
            writer.Write((uint)Sound.HitFlesh1);
            writer.Write(0.25f);

            var sound = new GameMessageSound(guid, Sound.HitFlesh1, 0.25f);

            Assert.AreEqual(GameMessageOpcode.Sound, sound.Opcode);
            Assert.AreEqual(GameMessageGroup.SmartboxQueue, sound.Group);
            CollectionAssert.AreEqual(expected.ToArray(), sound.Data.ToArray());

            expected.SetLength(0);

            writer.Write((uint)GameMessageOpcode.PlayEffect);
            writer.Write(guid.Full);
            writer.Write((uint)PlayScript.Launch);
            writer.Write(1.0f);

            var script = new GameMessageScript(guid, PlayScript.Launch);

            Assert.AreEqual(GameMessageOpcode.PlayEffect, script.Opcode);
            Assert.AreEqual(GameMessageGroup.SmartboxQueue, script.Group);
            CollectionAssert.AreEqual(expected.ToArray(), script.Data.ToArray());
        }
    }
}
