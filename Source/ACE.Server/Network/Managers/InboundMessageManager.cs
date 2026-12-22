using System;
using System.Buffers.Binary;
using System.Reflection;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.Networking.Common.Messages;
using ACE.Server.Entity.Actions;
using ACE.Server.Network.Enum;
using ACE.Server.Network.GameAction;
using ACE.Server.Network.GameMessages;

using GameActionType = ACE.Server.Network.GameAction.GameActionType;
using GameMessageOpcode = ACE.Server.Network.GameMessages.GameMessageOpcode;

namespace ACE.Server.Network.Managers
{
    /// <summary>
    /// Hands each message from a client to its handler: a public static method with a GameMessage or a GameAction attribute.<para />
    /// A handler takes the library's definition of its message, (Session session, in TMessage message), and the message is read by that
    /// definition where it arrives, on the network's thread: a message that its definition refuses reaches no handler.
    /// A handler can also take the fields as they came, (ClientMessage message, Session session), and read them itself.<para />
    /// Every handler runs later, on the world's thread, from NetworkManager.InboundMessageQueue.
    /// </summary>
    public static class InboundMessageManager
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public delegate void MessageHandler(ClientMessage message, Session session);
        public delegate void ActionHandler(ClientMessage message, Session session);

        private static MessageDispatcher<Session> dispatcher;

        public static void Initialize()
        {
            dispatcher = new MessageDispatcher<Session>();

            foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
            {
                foreach (var methodInfo in type.GetMethods())
                {
                    foreach (var messageHandlerAttribute in methodInfo.GetCustomAttributes<GameMessageAttribute>())
                        AddHandler(methodInfo, (uint)messageHandlerAttribute.Opcode, messageHandlerAttribute.State, false);

                    foreach (var actionHandlerAttribute in methodInfo.GetCustomAttributes<GameActionAttribute>())
                        AddHandler(methodInfo, (uint)actionHandlerAttribute.Opcode, SessionState.WorldConnected, true);
                }
            }
        }

        private static void AddHandler(MethodInfo methodInfo, uint kind, SessionState state, bool isAction)
        {
            var parameters = methodInfo.GetParameters();

            var needsPlayer = state == SessionState.WorldConnected;

            if (parameters.Length == 2 && parameters[0].ParameterType == typeof(ClientMessage))
            {
                var handler = methodInfo.CreateDelegate<MessageHandler>();

                if (isAction)
                {
                    dispatcher.RegisterAction((ACE.Networking.Common.Messages.GameActionType)kind, (session, fields) =>
                    {
                        if (session.State == state)
                            NetworkManager.InboundMessageQueue.EnqueueAction(new QueuedFields(session, kind, true, needsPlayer, new ClientMessage((uint)GameMessageOpcode.GameAction, fields.ToArray()), handler));
                    });
                }
                else
                {
                    dispatcher.Register((ACE.Networking.Common.Messages.GameMessageOpcode)kind, (session, fields) =>
                    {
                        if (session.State == state)
                            NetworkManager.InboundMessageQueue.EnqueueAction(new QueuedFields(session, kind, false, needsPlayer, new ClientMessage(kind, fields.ToArray()), handler));
                    });
                }

                return;
            }

            if (parameters.Length != 2 || parameters[0].ParameterType != typeof(Session) || !parameters[1].ParameterType.IsByRef)
                throw new InvalidOperationException($"{methodInfo.DeclaringType.Name}.{methodInfo.Name} is no message handler: it takes neither (ClientMessage, Session) nor (Session, in TMessage).");

            var add = typeof(InboundMessageManager).GetMethod(isAction ? nameof(AddAction) : nameof(AddMessage), BindingFlags.NonPublic | BindingFlags.Static);

            add.MakeGenericMethod(parameters[1].ParameterType.GetElementType()).Invoke(null, new object[] { methodInfo, kind, state });
        }

        private static void AddMessage<T>(MethodInfo methodInfo, uint kind, SessionState state) where T : IGameMessage<T>
        {
            if ((uint)T.Opcode != kind)
                throw new InvalidOperationException($"{methodInfo.DeclaringType.Name}.{methodInfo.Name} is the handler of {(GameMessageOpcode)kind}, and takes {typeof(T).Name}.");

            var handler = methodInfo.CreateDelegate<MessageHandler<Session, T>>();
            var needsPlayer = state == SessionState.WorldConnected;

            dispatcher.Register((Session session, in T message) =>
            {
                if (session.State == state)
                    NetworkManager.InboundMessageQueue.EnqueueAction(new QueuedMessage<T>(session, kind, false, needsPlayer, in message, handler));
            });
        }

        private static void AddAction<T>(MethodInfo methodInfo, uint kind, SessionState state) where T : IGameAction<T>
        {
            if ((uint)T.ActionType != kind)
                throw new InvalidOperationException($"{methodInfo.DeclaringType.Name}.{methodInfo.Name} is the handler of {(GameActionType)kind}, and takes {typeof(T).Name}.");

            var handler = methodInfo.CreateDelegate<MessageHandler<Session, T>>();

            dispatcher.RegisterAction((Session session, in T message) =>
            {
                if (session.State == state)
                    NetworkManager.InboundMessageQueue.EnqueueAction(new QueuedMessage<T>(session, kind, true, true, in message, handler));
            });
        }

        /// <summary>
        /// Called where a message arrives. The message's bytes are not kept.
        /// </summary>
        public static void HandleClientMessage(Session session, ReadOnlySpan<byte> message)
        {
            var result = dispatcher.Dispatch(session, message);

            if (result == DispatchResult.Handled || message.Length < MessageHeader.Size)
                return;

            var opcode = BinaryPrimitives.ReadUInt32LittleEndian(message);
            var isAction = opcode == (uint)GameMessageOpcode.GameAction;

            if (isAction)
            {
                // as before: an action counts only in the world
                if (session.State != SessionState.WorldConnected || message.Length < MessageHeader.GameActionSize)
                    return;

                opcode = BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(MessageHeader.GameActionSize - 4));
            }

            if (result == DispatchResult.Malformed)
            {
                if (isAction)
                    log.LogWarning("Received malformed GameAction from account: {AccountId}:{Account}, player: {Name}, opcode: 0x{Opcode:X4}:{Opcode2}, {Length} bytes", session.AccountId, session.Account, session.Player?.Name, (int)opcode, (GameActionType)opcode, message.Length);
                else
                    log.LogWarning("Received malformed GameMessage from account: {AccountId}:{Account}, player: {Name}, opcode: 0x{Opcode:X4}:{Opcode2}, {Length} bytes", session.AccountId, session.Account, session.Player?.Name, (int)opcode, (GameMessageOpcode)opcode, message.Length);
            }
            else if (isAction)
                log.LogWarning("Received unhandled GameActionType: 0x{Opcode:X4} - {Opcode2}", (int)opcode, (GameActionType)opcode);
            else
                log.LogWarning("Received unhandled fragment opcode: 0x{Opcode:X4} - {Opcode2}", (int)opcode, (GameMessageOpcode)opcode);
        }

        /// <summary>
        /// A message that waits for the world's thread.
        /// </summary>
        private abstract class Queued : ActionEventBase
        {
            protected readonly Session Session;

            private readonly uint kind;
            private readonly bool isAction;
            private readonly bool needsPlayer;

            protected Queued(Session session, uint kind, bool isAction, bool needsPlayer)
            {
                Session = session;

                this.kind = kind;
                this.isAction = isAction;
                this.needsPlayer = needsPlayer;
            }

            protected abstract void Handle();

            public override Tuple<IActor, IAction> Act()
            {
                // It's possible that before this work is executed by WorldManager, and after it was enqueued here, the session.Player was set to null
                // To avoid null reference exceptions, we make sure that the player is valid before the message handler is invoked.
                if (needsPlayer && Session.Player == null)
                    return base.Act();

                try
                {
                    Handle();
                }
                catch (Exception ex)
                {
                    if (isAction)
                        log.LogError("Received GameAction packet that threw an exception from account: {AccountId}:{Account}, player: {Name}, opcode: 0x{Opcode:X4}:{Opcode2}", Session.AccountId, Session.Account, Session.Player?.Name, (int)kind, (GameActionType)kind);
                    else
                        log.LogError("Received GameMessage packet that threw an exception from account: {AccountId}:{Account}, player: {Name}, opcode: 0x{Opcode:X4}:{Opcode2}", Session.AccountId, Session.Account, Session.Player?.Name, (int)kind, (GameMessageOpcode)kind);

                    log.LogError(ex, "{Message:l}", ex.Message);
                }

                return base.Act();
            }
        }

        private sealed class QueuedMessage<T> : Queued
        {
            private readonly T message;
            private readonly MessageHandler<Session, T> handler;

            public QueuedMessage(Session session, uint kind, bool isAction, bool needsPlayer, in T message, MessageHandler<Session, T> handler) : base(session, kind, isAction, needsPlayer)
            {
                this.message = message;
                this.handler = handler;
            }

            protected override void Handle()
            {
                handler(Session, in message);
            }
        }

        private sealed class QueuedFields : Queued
        {
            private readonly ClientMessage message;
            private readonly MessageHandler handler;

            public QueuedFields(Session session, uint kind, bool isAction, bool needsPlayer, ClientMessage message, MessageHandler handler) : base(session, kind, isAction, needsPlayer)
            {
                this.message = message;
                this.handler = handler;
            }

            protected override void Handle()
            {
                handler(message, Session);
            }
        }
    }
}
