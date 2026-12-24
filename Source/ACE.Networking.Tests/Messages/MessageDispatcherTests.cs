using System;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameActions;
using ACE.Networking.Common.Messages.GameEvents;
using ACE.Networking.Common.Messages.GameMessages;

namespace ACE.Networking.Tests.Messages
{
    [TestClass]
    public class MessageDispatcherTests
    {
        /// <summary>
        /// Keeps what is sent through it, as a connection would put it on the wire.
        /// </summary>
        private sealed class Sender : IMessageSender
        {
            public readonly List<(GameMessageGroup Queue, byte[] Message)> Sent = new List<(GameMessageGroup, byte[])>();

            public void Send(GameMessageGroup queue, ReadOnlySpan<byte> message)
            {
                Sent.Add((queue, message.ToArray()));
            }
        }

        private sealed class Session
        {
            public readonly List<object> Received = new List<object>();
        }

        private readonly Sender sender = new Sender();
        private readonly Session session = new Session();

        [TestMethod]
        public void AMessage_IsSentWithItsOpcode_InItsQueue()
        {
            sender.Send(new GameMessageServerMessage("Hi", ChatMessageType.Tell));

            Assert.AreEqual(GameMessageGroup.UIQueue, sender.Sent[0].Queue);

            CollectionAssert.AreEqual(new byte[] { 0xE0, 0xF7, 0, 0, 2, 0, (byte)'H', (byte)'i', (byte)ChatMessageType.Tell, 0, 0, 0 }, sender.Sent[0].Message);
        }

        [TestMethod]
        public void AGameEvent_IsSentUnderItsHeader()
        {
            sender.SendEvent(0x50000001, 7, new GameEventWeenieError(WeenieError.YouCantUseThatChannel));

            Assert.AreEqual(GameMessageGroup.UIQueue, sender.Sent[0].Queue);

            var message = sender.Sent[0].Message;

            Assert.HasCount(20, message);
            Assert.IsTrue(MessageHeader.TryReadGameEvent(message, out var objectId, out var sequence, out var type));
            Assert.AreEqual(0x50000001u, objectId);
            Assert.AreEqual(7u, sequence);
            Assert.AreEqual(GameEventType.WeenieError, type);
            Assert.AreEqual((uint)WeenieError.YouCantUseThatChannel, BitConverter.ToUInt32(message, 16));

            Assert.IsFalse(MessageHeader.TryReadGameAction(message, out _, out _));
            Assert.IsTrue(MessageHeader.TryReadOpcode(message, out var opcode));
            Assert.AreEqual(GameMessageOpcode.GameEvent, opcode);
        }

        [TestMethod]
        public void AGameAction_IsSentUnderItsHeader()
        {
            sender.SendAction(3, new GameActionTalk("Hello"));

            Assert.AreEqual(GameMessageGroup.WeenieQueue, sender.Sent[0].Queue);

            var message = sender.Sent[0].Message;

            Assert.HasCount(20, message);
            Assert.IsTrue(MessageHeader.TryReadGameAction(message, out var sequence, out var type));
            Assert.AreEqual(3u, sequence);
            Assert.AreEqual(GameActionType.Talk, type);

            Assert.IsFalse(MessageHeader.TryReadGameEvent(message, out _, out _, out _));
            Assert.IsFalse(MessageHeader.TryReadGameAction(message.AsSpan(0, 11), out _, out _));
        }

        [TestMethod]
        public void EachMessage_ReachesTheHandlerOfItsKind()
        {
            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.Register<GameMessageServerMessage>((Session context, in GameMessageServerMessage message) => context.Received.Add(message));
            dispatcher.RegisterEvent<GameEventTell>((Session context, in GameEventTell message) => context.Received.Add(message));
            dispatcher.RegisterAction<GameActionTalk>((Session context, in GameActionTalk message) => context.Received.Add(message));

            var tell = new GameEventTell("psst", "Someone", 0x50000002, 0x50000001, ChatMessageType.Tell, 0);

            sender.Send(new GameMessageServerMessage("Hi", ChatMessageType.Broadcast));
            sender.SendEvent(0x50000001, 1, tell);
            sender.SendAction(1, new GameActionTalk("Hello"));

            foreach (var (_, message) in sender.Sent)
                Assert.AreEqual(DispatchResult.Handled, dispatcher.Dispatch(session, message));

            Assert.HasCount(3, session.Received);
            Assert.AreEqual(new GameMessageServerMessage("Hi", ChatMessageType.Broadcast), session.Received[0]);
            Assert.AreEqual(tell, session.Received[1]);
            Assert.AreEqual(new GameActionTalk("Hello"), session.Received[2]);
        }

        [TestMethod]
        public void AMessageWithNoHandler_IsReportedSo()
        {
            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.RegisterEvent<GameEventTell>((Session context, in GameEventTell message) => context.Received.Add(message));

            sender.Send(new GameMessageServerMessage("Hi", ChatMessageType.Broadcast));
            sender.SendEvent(0x50000001, 1, new GameEventPopupString("Read me"));
            sender.SendAction(1, new GameActionTalk("Hello"));

            foreach (var (_, message) in sender.Sent)
                Assert.AreEqual(DispatchResult.NoHandler, dispatcher.Dispatch(session, message));

            Assert.IsEmpty(session.Received);
        }

        [TestMethod]
        public void AMalformedMessage_ReachesNoHandler()
        {
            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.Register<GameMessageServerMessage>((Session context, in GameMessageServerMessage message) => context.Received.Add(message));
            dispatcher.RegisterAction<GameActionTalkDirect>((Session context, in GameActionTalkDirect message) => context.Received.Add(message));

            sender.Send(new GameMessageServerMessage("A line of text", ChatMessageType.Broadcast));
            sender.SendAction(1, new GameActionTalkDirect("Hello", 0x50000002));

            foreach (var (_, message) in sender.Sent)
            {
                // Cut anywhere, the message is refused: no opcode, no header, or not all of its fields
                for (var length = 0; length < message.Length; length++)
                    Assert.AreEqual(DispatchResult.Malformed, dispatcher.Dispatch(session, message.AsSpan(0, length)), $"{length} of {message.Length} bytes");
            }

            // A text that claims more characters than the message has
            var claim = sender.Sent[0].Message;

            claim[4] = 200;

            Assert.AreEqual(DispatchResult.Malformed, dispatcher.Dispatch(session, claim));
            Assert.IsEmpty(session.Received);
        }

        [TestMethod]
        public void AKindWithoutADefinition_CanBeHandledAsBytes()
        {
            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.Register(GameMessageOpcode.ServerMessage, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add(fields.ToArray()));
            dispatcher.RegisterAction(GameActionType.Talk, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add(fields.ToArray()));

            // With no game event registered, the opcode of all of them can be
            dispatcher.Register(GameMessageOpcode.GameEvent, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add(fields.ToArray()));

            sender.Send(new GameMessageServerMessage("Hi", ChatMessageType.Broadcast));
            sender.SendAction(1, new GameActionTalk("Hello"));
            sender.SendEvent(0x50000001, 9, new GameEventPopupString("Read"));

            foreach (var (_, message) in sender.Sent)
                Assert.AreEqual(DispatchResult.Handled, dispatcher.Dispatch(session, message));

            // The fields come without the header
            CollectionAssert.AreEqual(sender.Sent[0].Message.AsSpan(4).ToArray(), (byte[])session.Received[0]);
            CollectionAssert.AreEqual(sender.Sent[1].Message.AsSpan(12).ToArray(), (byte[])session.Received[1]);

            // The opcode of all game events gets the rest of its header too
            CollectionAssert.AreEqual(sender.Sent[2].Message.AsSpan(4).ToArray(), (byte[])session.Received[2]);
        }

        /// <summary>
        /// The last retail client (11.6096) takes 0x0317 and 0x0318 with one string each, as a message of its own and as a game event.<para />
        /// retail: UIQueueManager::ProcessNetBlobData, which gets a game event without its header (WOrderHdr::UnPack)
        /// </summary>
        [TestMethod]
        public void TheLastClientsTwoStrings_AreHandledAsBytes_InEitherForm()
        {
            static string Text(ReadOnlySpan<byte> fields)
            {
                var reader = new MessageReader(fields);

                return reader.ReadString16();
            }

            static byte[] Written(bool asGameEvent, uint number, string text)
            {
                var writer = new MessageWriter(new byte[64]);

                if (asGameEvent)
                {
                    writer.WriteUInt32(0xF7B0);
                    writer.WriteUInt32(0x50000001);
                    writer.WriteUInt32(1);
                }

                writer.WriteUInt32(number);
                writer.WriteString16(text);

                return writer.WrittenSpan.ToArray();
            }

            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.Register(GameMessageOpcode.CommunicationTransientStringEoR, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add("message, in passing: " + Text(fields)));
            dispatcher.Register(GameMessageOpcode.PopupStringEoR, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add("message, in a window: " + Text(fields)));
            dispatcher.RegisterEvent(GameEventType.CommunicationTransientStringEoR, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add("event, in passing: " + Text(fields)));
            dispatcher.RegisterEvent(GameEventType.PopupStringEoR, (Session context, ReadOnlySpan<byte> fields) => context.Received.Add("event, in a window: " + Text(fields)));

            Assert.AreEqual(DispatchResult.Handled, dispatcher.Dispatch(session, Written(false, 0x0317, "one")));
            Assert.AreEqual(DispatchResult.Handled, dispatcher.Dispatch(session, Written(false, 0x0318, "two")));
            Assert.AreEqual(DispatchResult.Handled, dispatcher.Dispatch(session, Written(true, 0x0317, "three")));
            Assert.AreEqual(DispatchResult.Handled, dispatcher.Dispatch(session, Written(true, 0x0318, "four")));

            CollectionAssert.AreEqual(new object[] { "message, in passing: one", "message, in a window: two", "event, in passing: three", "event, in a window: four" }, session.Received);
        }

        [TestMethod]
        public void AKind_IsRegisteredOnce()
        {
            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.Register<GameMessageServerMessage>((Session context, in GameMessageServerMessage message) => { });

            Assert.ThrowsExactly<InvalidOperationException>(() => dispatcher.Register<GameMessageServerMessage>((Session context, in GameMessageServerMessage message) => { }));
            Assert.ThrowsExactly<InvalidOperationException>(() => dispatcher.Register(GameMessageOpcode.ServerMessage, (Session context, ReadOnlySpan<byte> fields) => { }));
            Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.RegisterEvent<GameEventTell>(null));
        }

        [TestMethod]
        public void WhatAHandlerThrows_ComesOutOfDispatch()
        {
            var dispatcher = new MessageDispatcher<Session>();

            dispatcher.RegisterAction<GameActionTalk>((Session context, in GameActionTalk message) => throw new NotSupportedException(message.Text));

            sender.SendAction(1, new GameActionTalk("Hello"));

            var thrown = Assert.ThrowsExactly<NotSupportedException>(() => dispatcher.Dispatch(session, sender.Sent[0].Message));

            Assert.AreEqual("Hello", thrown.Message);
        }

        [TestMethod]
        public void SendingAndDispatching_NumbersOnly_AllocatesNothing()
        {
            var counter = new CountingSender();
            var dispatcher = new MessageDispatcher<CountingSender>();
            var handled = 0;

            dispatcher.RegisterEvent<GameEventWeenieError>((CountingSender context, in GameEventWeenieError message) => handled += (int)message.Error);

            Span<byte> message = stackalloc byte[20];

            for (var round = 0; round < 3; round++)
            {
                counter.SendEvent(0x50000001, 1, new GameEventWeenieError((WeenieError)1));
                counter.Last.CopyTo(message);
                dispatcher.Dispatch(counter, message);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var round = 0; round < 1000; round++)
            {
                counter.SendEvent(0x50000001, (uint)round, new GameEventWeenieError((WeenieError)1));
                counter.Last.CopyTo(message);
                dispatcher.Dispatch(counter, message);
            }

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.AreEqual(1003, handled);
            Assert.AreEqual(1003, counter.Count);
        }

        private sealed class CountingSender : IMessageSender
        {
            private readonly byte[] last = new byte[64];
            private int lastLength;

            public int Count { get; private set; }

            public ReadOnlySpan<byte> Last => last.AsSpan(0, lastLength);

            public void Send(GameMessageGroup queue, ReadOnlySpan<byte> message)
            {
                message.CopyTo(last);

                lastLength = message.Length;
                Count++;
            }
        }
    }
}
