using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Tests.Messages
{
    internal enum MessageKind
    {
        Message,
        GameEvent,
        GameAction,
    }

    /// <summary>
    /// One of the library's message definitions, to be used without knowing its type.
    /// </summary>
    internal abstract class MessageDefinition
    {
        public Type Type { get; init; }

        public MessageKind Kind { get; init; }

        /// <summary>
        /// The opcode, the event type or the action type.
        /// </summary>
        public uint Id { get; init; }

        public string IdName { get; init; }

        public string[] IdNames { get; set; }

        /// <summary>
        /// A few opcodes carry one thing from the client and another from the server. The client's form has a definition of its own then, named as a request.
        /// </summary>
        public bool IsClientForm { get; set; }

        /// <summary>
        /// Reads the fields of a message and writes them again.
        /// </summary>
        /// <param name="read">How many bytes the definition read.</param>
        /// <param name="text">The message as text.</param>
        public abstract bool TryRewrite(ReadOnlySpan<byte> fields, out byte[] rewritten, out int read, out string text, out object message);

        public abstract byte[] Write(object message);
    }

    internal sealed class MessageDefinition<T> : MessageDefinition where T : IMessageBody<T>
    {
        public override bool TryRewrite(ReadOnlySpan<byte> fields, out byte[] rewritten, out int read, out string text, out object message)
        {
            var reader = new MessageReader(fields);

            if (!T.TryRead(ref reader, out var typed) || reader.Failed)
            {
                rewritten = null;
                read = reader.Position;
                text = null;
                message = null;

                return false;
            }

            read = reader.Position;
            text = typed.ToString();
            message = typed;
            rewritten = Write(typed);

            return true;
        }

        public override byte[] Write(object message)
        {
            var writer = new MessageWriter(new byte[64], growable: true);

            try
            {
                ((T)message).Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }
    }

    internal static class MessageDefinitions
    {
        /// <summary>
        /// Every definition in the library, found by the interface that it implements.
        /// </summary>
        public static readonly IReadOnlyList<MessageDefinition> All = Find();

        /// <summary>
        /// The definition for a message of a kind, as the server or as the client sends it.
        /// </summary>
        public static MessageDefinition Find(MessageKind kind, uint id, bool fromServer)
        {
            MessageDefinition found = null;

            foreach (var definition in All)
            {
                if (definition.Kind != kind || definition.Id != id)
                    continue;

                if (definition.IsClientForm == !fromServer)
                    return definition;

                // The only form of its kind is the form of both sides
                found = definition;
            }

            return found != null && All.Count(definition => definition.Kind == kind && definition.Id == id) == 1 ? found : null;
        }

        private static List<MessageDefinition> Find()
        {
            var found = new List<MessageDefinition>();

            foreach (var type in typeof(IMessageBody<>).Assembly.GetTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                if (type.IsInterface || type.IsAbstract)
                    continue;

                foreach (var implemented in type.GetInterfaces())
                {
                    if (!implemented.IsGenericType)
                        continue;

                    var generic = implemented.GetGenericTypeDefinition();

                    MessageKind kind;
                    string property;

                    if (generic == typeof(IGameMessage<>))
                    {
                        kind = MessageKind.Message;
                        property = "Opcode";
                    }
                    else if (generic == typeof(IGameEvent<>))
                    {
                        kind = MessageKind.GameEvent;
                        property = "EventType";
                    }
                    else if (generic == typeof(IGameAction<>))
                    {
                        kind = MessageKind.GameAction;
                        property = "ActionType";
                    }
                    else
                        continue;

                    var id = type.GetProperty(property, BindingFlags.Public | BindingFlags.Static).GetValue(null);

                    var definition = (MessageDefinition)typeof(MessageDefinition<>).MakeGenericType(type).GetConstructor(Type.EmptyTypes).Invoke(null);

                    found.Add(Initialize(definition, type, kind, Convert.ToUInt32(id), id.ToString()));

                    // A few values have two names
                    definition.IdNames = Enum.GetNames(id.GetType()).Where(name => Enum.Parse(id.GetType(), name).Equals(id)).ToArray();
                    definition.IsClientForm = definition.IdNames.All(name => !name.EndsWith("Request")) && type.Name.EndsWith("Request");
                }
            }

            return found;
        }

        private static MessageDefinition Initialize(MessageDefinition definition, Type type, MessageKind kind, uint id, string idName)
        {
            // The properties are init-only, and the generic type has no constructor that takes them
            typeof(MessageDefinition).GetProperty(nameof(MessageDefinition.Type)).SetValue(definition, type);
            typeof(MessageDefinition).GetProperty(nameof(MessageDefinition.Kind)).SetValue(definition, kind);
            typeof(MessageDefinition).GetProperty(nameof(MessageDefinition.Id)).SetValue(definition, id);
            typeof(MessageDefinition).GetProperty(nameof(MessageDefinition.IdName)).SetValue(definition, idName);

            return definition;
        }

        /// <summary>
        /// Makes a message with a different value in every field, from the constructor with the most parameters.
        /// </summary>
        private static readonly MovementType[] MovementTypes =
        {
            MovementType.Invalid, MovementType.MoveToObject, MovementType.MoveToPosition, MovementType.TurnToObject, MovementType.TurnToHeading,
        };

        /// <summary>
        /// The version of the archive, a table of one entry, and in it one property under its own name: an opacity of a half.
        /// </summary>
        public static readonly byte[] SampleGameplayOptions =
        {
            0x01, 0x00, 0x00, 0x00, 0x10, 0x01, 0x80, 0x00, 0x00, 0x10, 0x80, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x3F,
        };

        public static object CreateSample(Type type)
        {
            var counter = 0;

            return CreateSample(type, ref counter);
        }

        private static object CreateSample(Type type, ref int counter)
        {
            counter++;

            if (type == typeof(string))
                return "Sample text".Substring(0, 3 + (counter % 9)) + counter;

            if (type == typeof(bool))
                return true;

            if (type == typeof(byte))
                return (byte)(counter + 1);

            if (type == typeof(ushort))
                return (ushort)(0x0101 * counter + 2);

            if (type == typeof(short))
                return (short)-(0x0101 * counter + 3);

            if (type == typeof(uint))
                return (uint)(0x01010101 * counter + 4);

            if (type == typeof(int))
                return -(0x01010101 * counter + 5);

            if (type == typeof(ulong))
                return (ulong)(0x0101010101010101 * counter + 6);

            if (type == typeof(long))
                return -(0x0101010101010101 * counter + 7);

            if (type == typeof(float))
                return counter + 0.25f;

            if (type == typeof(double))
                return counter + 0.125;

            if (type == typeof(Vector3))
                return new Vector3(counter + 0.5f, counter + 1.5f, counter + 2.5f);

            if (type == typeof(Quaternion))
                return new Quaternion(0.5f, -0.5f, 0.5f, -0.5f);

            if (type == typeof(WorldPosition))
                return new WorldPosition((uint)(0x01010101 * counter), new Vector3(counter + 0.5f, counter + 1.5f, counter + 2.5f), new Quaternion(0.5f, -0.5f, 0.5f, -0.5f));

            // Its set has to add up to its count
            if (type == typeof(DatIterationList))
                return DatIterationList.UpTo(counter % 2, counter, 900 + counter);

            // One of the five kinds of movement
            if (type == typeof(MovementType))
                return MovementTypes[counter % MovementTypes.Length];

            // An amount that fits in 24 bits
            if (type == typeof(ItemProfile))
                return new ItemProfile(counter + 3, (uint)(0x01010101 * counter + 4), (WeenieDescription)CreateSample(typeof(WeenieDescription), ref counter));

            // A move with the values of its kind and no others
            if (type == typeof(GameMoveData))
                return new GameMoveData(ChessMoveType.FromTo, (uint)(0x01010101 * counter + 4), counter % 8, 1, (counter + 3) % 8, 2, 0);

            // Gameplay options, which have to be in the format of the client's archives: here one property, an opacity
            if (type == typeof(ReadOnlyMemory<byte>))
                return new ReadOnlyMemory<byte>(SampleGameplayOptions);

            // The tabs of a spell bar, of which there are 1, 5, 7 or 8
            if (type == typeof(IReadOnlyList<IReadOnlyList<uint>>))
            {
                var tabs = new IReadOnlyList<uint>[8];

                for (var i = 0; i < tabs.Length; i++)
                    tabs[i] = i % 3 == 0 ? Array.Empty<uint>() : new[] { (uint)(counter + i), 0x00010000u + (uint)i };

                return tabs;
            }

            if (type.IsEnum)
                return Enum.ToObject(type, 1 + (counter % 7));

            if (type.IsArray)
                return CreateList(type.GetElementType(), ref counter);

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
                return CreateList(type.GetGenericArguments()[0], ref counter);

            var constructor = type.GetConstructors().OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();

            // A structure with no constructor has its values set one by one
            if (constructor == null || constructor.GetParameters().Length == 0)
            {
                var instance = Activator.CreateInstance(type);

                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(candidate => candidate.CanWrite))
                    property.SetValue(instance, CreateSample(property.PropertyType, ref counter));

                return instance;
            }

            var parameters = constructor.GetParameters();
            var arguments = new object[parameters.Length];

            for (var i = 0; i < parameters.Length; i++)
                arguments[i] = CreateSample(parameters[i].ParameterType, ref counter);

            return constructor.Invoke(arguments);
        }

        private static Array CreateList(Type elementType, ref int counter)
        {
            var list = Array.CreateInstance(elementType, 2);

            for (var i = 0; i < list.Length; i++)
                list.SetValue(CreateSample(elementType, ref counter), i);

            return list;
        }

        /// <summary>
        /// Whether two messages of a type compare by their fields: a list or an array compares by reference.
        /// </summary>
        public static bool ComparesByValue(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(Vector3) || type == typeof(Quaternion) || type == typeof(WorldPosition))
                return true;

            // Memory compares by the array that it is a part of
            if (type.IsArray || type.IsInterface || type == typeof(ReadOnlyMemory<byte>))
                return false;

            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance).All(property => ComparesByValue(property.PropertyType));
        }
    }
}
