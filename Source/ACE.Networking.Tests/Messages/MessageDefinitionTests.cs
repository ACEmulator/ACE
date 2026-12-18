using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameMessages;

namespace ACE.Networking.Tests.Messages
{
    /// <summary>
    /// What holds for every message definition in the library, whatever it is. The definitions are found by reflection, so a new one is tested from the start.
    /// </summary>
    [TestClass]
    public class MessageDefinitionTests
    {
        /// <summary>
        /// Definitions whose fields depend on one another, such as a field that is sent only when a flag says so.
        /// A message with a different value in every field is not one that they can write and read back, so they have tests of their own.
        /// </summary>
        private static readonly HashSet<Type> WithDependentFields = new HashSet<Type>
        {
            // An event or a response, and never both
            typeof(GameMessageTurbineChat),

            // A room by its id or by its name, and never both
            typeof(GameMessageTurbineChatRequest),

            // A character with Ok, and with no other response
            typeof(GameMessageCharacterCreateResponse),
        };

        // A message that ends with a text that may be left out is a whole message without it
        private static readonly HashSet<Type> WithTextThatMayBeLeftOut = new HashSet<Type>
        {
            typeof(GameMessageAccountBanned),
            typeof(GameMessageAccountBoot),
        };

        [TestMethod]
        public void EveryDefinition_HasItsOwnKind_AndIsNamedAfterIt()
        {
            Assert.IsGreaterThan(0, MessageDefinitions.All.Count);

            var seen = new HashSet<(MessageKind, uint, bool)>();

            foreach (var definition in MessageDefinitions.All)
            {
                Assert.IsTrue(seen.Add((definition.Kind, definition.Id, definition.IsClientForm)), $"{definition.Type.Name} has the kind of another definition: {definition.IdName}");

                var prefix = definition.Kind == MessageKind.Message ? "GameMessage" : definition.Kind == MessageKind.GameEvent ? "GameEvent" : "GameAction";
                var suffix = definition.IsClientForm ? "Request" : "";

                CollectionAssert.Contains(definition.IdNames.Select(name => prefix + name.Replace("_", "") + suffix).ToArray(), definition.Type.Name);
                Assert.AreEqual("ACE.Networking.Common.Messages." + prefix + "s", definition.Type.Namespace);
                Assert.IsTrue(definition.Type.IsValueType, $"{definition.Type.Name} is not a struct.");
            }

            // The two opcodes that every event and every action is under have no definition of their own
            Assert.IsNull(MessageDefinitions.Find(MessageKind.Message, (uint)GameMessageOpcode.GameEvent, fromServer: true));
            Assert.IsNull(MessageDefinitions.Find(MessageKind.Message, (uint)GameMessageOpcode.GameAction, fromServer: false));
        }

        [TestMethod]
        public void EveryMessage_ComesBackAsItWasWritten()
        {
            var tested = 0;

            foreach (var definition in MessageDefinitions.All)
            {
                if (WithDependentFields.Contains(definition.Type))
                    continue;

                var sample = MessageDefinitions.CreateSample(definition.Type);
                var written = definition.Write(sample);

                Assert.IsTrue(definition.TryRewrite(written, out var rewritten, out var read, out _, out var back), $"{definition.Type.Name} doesn't read what it wrote.");
                Assert.AreEqual(written.Length, read, $"{definition.Type.Name} read less than it wrote.");
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(rewritten), definition.Type.Name);

                if (MessageDefinitions.ComparesByValue(definition.Type))
                    Assert.AreEqual(sample, back, definition.Type.Name);

                tested++;
            }

            Console.WriteLine($"{tested} definitions: {MessageDefinitions.All.Count(d => d.Kind == MessageKind.Message)} messages, "
                + $"{MessageDefinitions.All.Count(d => d.Kind == MessageKind.GameEvent)} game events, {MessageDefinitions.All.Count(d => d.Kind == MessageKind.GameAction)} game actions");
        }

        [TestMethod]
        public void EveryMessage_CutShort_IsRefused()
        {
            foreach (var definition in MessageDefinitions.All)
            {
                if (WithDependentFields.Contains(definition.Type) || WithTextThatMayBeLeftOut.Contains(definition.Type))
                    continue;

                var sample = MessageDefinitions.CreateSample(definition.Type);
                var written = definition.Write(sample);

                for (var length = 0; length < written.Length; length++)
                {
                    if (!definition.TryRewrite(written.AsSpan(0, length), out var rewritten, out _, out _, out _))
                        continue;

                    // A message may end without the padding of its last field, and is the same message then
                    Assert.IsGreaterThanOrEqualTo(written.Length - 3, length, $"{definition.Type.Name} was read from {length} of its {written.Length} bytes.");
                    Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(rewritten), $"{definition.Type.Name}, from {length} of its {written.Length} bytes");
                }
            }
        }

        [TestMethod]
        public void EveryMessage_OfNoise_IsReadOrRefused_AndNeverThrows()
        {
            var random = new Random(20261214);
            var noise = new byte[600];

            foreach (var definition in MessageDefinitions.All)
            {
                for (var round = 0; round < 200; round++)
                {
                    var length = random.Next(0, noise.Length);

                    random.NextBytes(noise.AsSpan(0, length));

                    // The lengths and counts in noise are huge more often than not, and must be refused before anything is allocated for them
                    definition.TryRewrite(noise.AsSpan(0, length), out _, out _, out _, out _);
                }
            }
        }
    }
}
