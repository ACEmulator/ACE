using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Database;
using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Physics.Common;
using ACE.Server.Network;
using ACE.Server.Network.GameEvent;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.Tests.Network.Outbound
{
    /// <summary>
    /// For the tests beside this file. Each has the statements that a message class wrote its bytes with before it moved to
    /// its definition in ACE.Networking, and compares what they write with what the class makes now.
    /// </summary>
    public static class OutboundBytes
    {
        static OutboundBytes()
        {
            // The old statements ask for code page 1252 by its number, which works once this is done: the server does it when it starts
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // The first use of Player asks the world database for the weenies of eleven portals. With "there is none" in the cache,
            // a test can make a player without a database.
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var world = DatabaseManager.World;

            var classIds = (ConcurrentDictionary<string, uint>)typeof(WorldDatabaseWithEntityCache).GetField("weenieClassNameToClassIdCache", flags).GetValue(world);
            var weenies = (ConcurrentDictionary<uint, Weenie>)typeof(WorldDatabaseWithEntityCache).GetField("weenieCache", flags).GetValue(world);

            weenies.TryAdd(NoWeenie, null);

            classIds.TryAdd("portalmarketplace", NoWeenie);

            for (var i = 1; i <= 5; i++)
            {
                classIds.TryAdd("portalpkarenanew" + i, NoWeenie);
                classIds.TryAdd("portalpklarenanew" + i, NoWeenie);
            }
        }

        private const uint NoWeenie = 0xFFFFFFF0;

        /// <summary>
        /// A message as GameMessage's constructor and then the class's own statements wrote it.
        /// </summary>
        public static byte[] Message(GameMessageOpcode opcode, Action<BinaryWriter> statements)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);

            if (opcode != GameMessageOpcode.None)
                writer.Write((uint)opcode);

            statements(writer);

            return stream.ToArray();
        }

        /// <summary>
        /// An event as GameEventMessage's constructor and then the class's own statements wrote it.
        /// </summary>
        public static byte[] Event(Session session, GameEventType eventType, Action<BinaryWriter> statements)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);

            writer.Write((uint)GameMessageOpcode.GameEvent);

            var guid = session.Player != null ? session.Player.Guid : new ObjectGuid(0);

            writer.WriteGuid(guid);
            writer.Write(session.GameEventSequence++);
            writer.Write((uint)eventType);

            statements(writer);

            return stream.ToArray();
        }

        public static void Same(byte[] expected, GameMessage actual)
        {
            Assert.AreEqual(Convert.ToHexString(expected), Convert.ToHexString(actual.Data.ToArray()));
        }

        /// <summary>
        /// A session with events sent before, whose player has an id, its sequences and a few properties.
        /// </summary>
        public static Session NewSession()
        {
            return NewPlayer(0x50000ABC).Session;
        }

        /// <summary>
        /// A player as NewObject makes a world object, with a session of its own.
        /// </summary>
        public static Player NewPlayer(uint guid)
        {
            var player = NewObject<Player>(guid);
            var session = new Session(new IPEndPoint(IPAddress.Loopback, 9000)) { GameEventSequence = 0x1234 };

            session.SetPlayer(player);

            typeof(Player).GetField("<Session>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, session);

            return player;
        }

        /// <summary>
        /// A world object with an id, its sequences and a few properties, and nothing else: no constructor runs, so it needs no weenie and no database.
        /// </summary>
        public static T NewObject<T>(uint guid) where T : WorldObject
        {
            var worldObject = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

            var biota = new Biota
            {
                Id = guid,
                PropertiesString = new Dictionary<PropertyString, string>
                {
                    [PropertyString.Name] = "Thing \u00FC",
                    [PropertyString.Inscription] = "An inscription",
                    [PropertyString.ScribeName] = "Scribe",
                    [PropertyString.ScribeAccount] = "Account",
                },
                PropertiesInt = new Dictionary<PropertyInt, int>
                {
                    [PropertyInt.StackSize] = 7,
                    [PropertyInt.Value] = 1234,
                    [PropertyInt.PlacementPosition] = 3,
                    [PropertyInt.Placement] = 0x65,
                    [PropertyInt.ParentLocation] = 2,
                },
            };

            Set(worldObject, "Guid", new ObjectGuid(guid));
            Set(worldObject, "Sequences", new SequenceManager());
            Set(worldObject, "Biota", biota);

            typeof(WorldObject).GetField("BiotaDatabaseLock", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(worldObject, new ReaderWriterLockSlim());

            return worldObject;
        }

        /// <summary>
        /// Puts a world object of NewObject at a place.
        /// </summary>
        public static void Place(WorldObject worldObject, Position location)
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;

            typeof(WorldObject).GetField("ephemeralPositions", flags).SetValue(worldObject, new Dictionary<PositionType, Position>());
            typeof(WorldObject).GetField("positionCache", flags).SetValue(worldObject, new Dictionary<PositionType, Position> { [PositionType.Location] = location });
        }

        /// <summary>
        /// Gives a world object of NewObject a physics object with a velocity and a state, and nothing else.
        /// </summary>
        public static void GivePhysics(WorldObject worldObject, Vector3 velocity, TransientStateFlags state)
        {
            var physicsObj = (PhysicsObj)RuntimeHelpers.GetUninitializedObject(typeof(PhysicsObj));

            physicsObj.Velocity = velocity;

            typeof(PhysicsObj).GetField("transientState", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(physicsObj, state);

            Set(worldObject, "PhysicsObj", physicsObj);
        }

        /// <summary>
        /// A vital with its four numbers and no creature.
        /// </summary>
        public static CreatureVital NewVital(uint seed)
        {
            var vital = (CreatureVital)RuntimeHelpers.GetUninitializedObject(typeof(CreatureVital));

            SetField(vital, "Vital", PropertyAttribute2nd.Stamina);
            SetField(vital, "propertiesAttribute2nd", new PropertiesAttribute2nd { InitLevel = seed + 1, LevelFromCP = seed + 2, CPSpent = seed + 3, CurrentLevel = seed + 4 });

            return vital;
        }

        /// <summary>
        /// An attribute with its three numbers and no creature.
        /// </summary>
        public static CreatureAttribute NewAttribute(uint seed)
        {
            var attribute = (CreatureAttribute)RuntimeHelpers.GetUninitializedObject(typeof(CreatureAttribute));

            SetField(attribute, "Attribute", PropertyAttribute.Coordination);
            SetField(attribute, "propertiesAttribute", new PropertiesAttribute { InitLevel = seed + 1, LevelFromCP = seed + 2, CPSpent = seed + 3 });

            return attribute;
        }

        /// <summary>
        /// A skill with its numbers and no creature.
        /// </summary>
        public static CreatureSkill NewSkill(uint seed)
        {
            var skill = (CreatureSkill)RuntimeHelpers.GetUninitializedObject(typeof(CreatureSkill));

            var properties = new PropertiesSkill
            {
                LevelFromPP = (ushort)(seed + 1),
                SAC = ACE.Entity.Enum.SkillAdvancementClass.Specialized,
                PP = seed + 2,
                InitLevel = seed + 3,
                ResistanceAtLastCheck = seed + 4,
                LastUsedTime = seed + 0.5
            };

            SetField(skill, "Skill", ACE.Entity.Enum.Skill.Healing);
            SetField(skill, "PropertiesSkill", properties);

            return skill;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            field.SetValue(target, value);
        }

        private static void Set(WorldObject worldObject, string property, object value)
        {
            var field = typeof(WorldObject).GetField($"<{property}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

            field.SetValue(worldObject, value);
        }
    }
}
