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
    [TestClass]
    public class GameMessageTests
    {
        private class BuiltMessage : GameMessage
        {
            public BuiltMessage(byte[] data)
                : base(GameMessageOpcode.None, GameMessageGroup.UIQueue, data)
            {
            }
        }

        [TestMethod]
        public void TheArrayIsRequired()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => new BuiltMessage(null));
        }

        /// <summary>
        /// The bytes of a sound and a script: the opcode, the object, the sound or the script, and the volume or the speed.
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
            CollectionAssert.AreEqual(expected.ToArray(), sound.Data);

            expected.SetLength(0);

            writer.Write((uint)GameMessageOpcode.PlayEffect);
            writer.Write(guid.Full);
            writer.Write((uint)PlayScript.Launch);
            writer.Write(1.0f);

            var script = new GameMessageScript(guid, PlayScript.Launch);

            Assert.AreEqual(GameMessageOpcode.PlayEffect, script.Opcode);
            Assert.AreEqual(GameMessageGroup.SmartboxQueue, script.Group);
            CollectionAssert.AreEqual(expected.ToArray(), script.Data);
        }
    }
}
