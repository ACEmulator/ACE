using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common;
using ACE.Database;
using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Physics.Common;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.Network;
using ACE.Server.Network.GameEvent;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;
using ACE.Server.WorldObjects.Managers;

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

            // Some messages look at the server's settings
            if (ConfigManager.Config == null)
                ConfigManager.Initialize(new MasterConfiguration());

            SetSetting("max_chars_per_account", 11);
            SetSetting("use_turbine_chat", true);
            SetSetting("allow_highres_dat", true);
            SetSetting("house_rent_enabled", true);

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
        /// A player as NewPlayer makes one, with a character, attributes, vitals and skills too, and room for what a player has.
        /// </summary>
        public static Player NewFullPlayer(uint guid)
        {
            var player = NewPlayer(guid);

            var character = new ACE.Database.Models.Shard.Character
            {
                Id = guid,
                Name = "Zo\u00EB",
                CharacterOptions1 = 0x50C4A54A,
                CharacterOptions2 = 0x00948700,
                SpellbookFilters = 0x3FFF,
                HairTexture = 0x05001234,
                DefaultHairTexture = 0x05004321,
            };

            SetMember(player, "Character", character);
            SetMember(player, "CharacterDatabaseLock", new ReaderWriterLockSlim());
            SetMember(player, "Inventory", new Dictionary<ObjectGuid, WorldObject>());
            SetMember(player, "EquippedObjects", new Dictionary<ObjectGuid, WorldObject>());
            SetMember(player, "Children", new List<HeldItem>());
            SetMember(player, "ephemeralPositions", new Dictionary<PositionType, Position>());
            SetMember(player, "positionCache", new Dictionary<PositionType, Position>());
            SetMember(player, "EnchantmentManager", new EnchantmentManagerWithCaching(player));

            player.Biota.WeenieClassId = 1;
            player.Biota.WeenieType = ACE.Entity.Enum.WeenieType.Creature;
            player.Biota.PropertiesEnchantmentRegistry = new List<PropertiesEnchantmentRegistry>();

            var attributes = new Dictionary<PropertyAttribute, CreatureAttribute>();
            var vitals = new Dictionary<PropertyAttribute2nd, CreatureVital>();
            var skills = new Dictionary<ACE.Entity.Enum.Skill, CreatureSkill>();

            for (var i = 1u; i <= 6; i++)
                attributes[(PropertyAttribute)i] = NewAttribute(i * 10);

            for (var i = 1u; i <= 5; i += 2)
                vitals[(PropertyAttribute2nd)i] = NewVital(i * 100);

            foreach (var skill in new[] { 6u, 38u, 7u, 21u, 54u, 1u })
                skills[(ACE.Entity.Enum.Skill)skill] = NewSkill(skill);

            SetMember(player, "Attributes", attributes);
            SetMember(player, "Vitals", vitals);
            SetMember(player, "Skills", skills);

            foreach (var part in attributes.Values.Concat<object>(vitals.Values).Concat(skills.Values))
                SetMember(part, "creature", player);

            return player;
        }

        /// <summary>
        /// Sets a field, or the field behind a property, of the object's class or one that it comes from.
        /// </summary>
        public static void SetMember(object target, string name, object value)
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, flags) ?? type.GetField($"<{name}>k__BackingField", flags);

                if (field == null)
                    continue;

                field.SetValue(target, value);
                return;
            }

            Assert.Fail($"{target.GetType().Name} has no {name}.");
        }

        public static void SetPosition(WorldObject worldObject, PositionType type, Position position)
        {
            var field = typeof(WorldObject).GetField("positionCache", BindingFlags.Instance | BindingFlags.NonPublic);

            ((Dictionary<PositionType, Position>)field.GetValue(worldObject))[type] = position;
        }

        /// <summary>
        /// Gives a setting of the server a value, so that no database is asked for it.
        /// </summary>
        public static void SetSetting(string key, bool value) => SetSetting("CachedBooleanSettings", key, value);

        public static void SetSetting(string key, long value) => SetSetting("CachedLongSettings", key, value);

        public static void SetSetting(string key, double value) => SetSetting("CachedDoubleSettings", key, value);

        private static void SetSetting<T>(string cache, string key, T value)
        {
            var settings = (System.Collections.IDictionary)typeof(PropertyManager).GetField(cache, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var entryType = settings.GetType().GetGenericArguments()[1];

            settings[key] = Activator.CreateInstance(entryType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { false, value, "" }, null);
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
