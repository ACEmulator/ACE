using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Networking.Common.Connection;
using ACE.Networking.Server;
using ACE.Physics.Common;
using ACE.Server.Entity;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Tests.Network.Outbound;
using ACE.Server.Tests.Physics.Library;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Managers;

using Position = ACE.Entity.Position;

namespace ACE.Server.Tests.WorldObjects
{
    /// <summary>
    /// The game code that walks what the physics knows of an object: the players that know it, its targets and what it sees.
    /// </summary>
    [TestClass]
    public class KnownObjectWalkTests
    {
        private static readonly GameMessage one = new GameMessageSystemChat("one", ChatMessageType.Broadcast);
        private static readonly GameMessage two = new GameMessageSystemChat("two", ChatMessageType.Broadcast);

        // A physics object holds its world object weakly
        private readonly List<WorldObject> alive = new List<WorldObject>();

        private PhysicsWorld world;

        [TestInitialize]
        public void MakeWorld()
        {
            world = new PhysicsWorld(DatFiles.Require());

            OutboundBytes.SetSetting("mob_awareness_range", 1.0);
        }

        [TestMethod]
        public void ABroadcast_ReachesThePlayersThatKnowTheObject()
        {
            var player = NewPlayer(1);
            var near = NewPlayer(2);
            var admin = NewPlayer(3);
            var stranger = NewPlayer(4);

            admin.Adminvision = true;

            Knows(player, near, admin);

            player.EnqueueBroadcast(one);
            Received(player, one);
            Received(near, one);
            Received(admin, one);

            player.EnqueueBroadcast(false, one, two);
            Received(player);
            Received(near, one, two);
            Received(admin, one, two);

            player.Visibility = true;       // seen with admin vision only

            player.EnqueueBroadcast(false, two);
            Received(near);
            Received(admin, two);

            Received(stranger);
        }

        /// <summary>
        /// The form that a mod calls that was built when the server had no other.
        /// </summary>
        [TestMethod]
        public void ABroadcastOfAnArray_ReturnsThePlayers()
        {
            var player = NewPlayer(1);
            var near = NewPlayer(2);

            Knows(player, near);

            CollectionAssert.AreEqual(new[] { near }, player.EnqueueBroadcast(new[] { one, two }));
            Received(player, one, two);
            Received(near, one, two);

            CollectionAssert.AreEqual(new[] { near }, player.EnqueueBroadcast(false, new[] { two }));
            Received(player);
            Received(near, two);
        }

        [TestMethod]
        public void ABroadcastOfAThingInAPack_ComesFromThePack()
        {
            var pack = Put(OutboundBytes.NewObject<Container>(0x80000001), 0);
            var near = NewPlayer(2);
            var thing = OutboundBytes.NewObject<GenericObject>(0x80000002);

            Knows(pack, near);

            thing.EnqueueBroadcast(one);        // nowhere
            Received(near);

            thing.Container = pack;

            thing.EnqueueBroadcast(one);
            Received(near, one);
        }

        [TestMethod]
        public void APlayerWhoMoves_WakesTheMonstersInRange()
        {
            var player = NewPlayer(1);
            var near = NewMonster(1, 10);
            var far = NewMonster(2, 60);
            var other = NewPlayer(2);

            player.PhysicsObj.ObjMaint.AddVisibleObjects(new List<PhysicsObj> { other.PhysicsObj, far.PhysicsObj, near.PhysicsObj }, new List<PhysicsObj>());

            player.CheckMonsters();

            Assert.AreEqual(Creature.State.Awake, near.MonsterState);
            Assert.AreSame(player, near.AttackTarget);
            Assert.AreEqual(Creature.State.Idle, far.MonsterState);

            // the list that is kept for the next time holds nothing that could leave the world meanwhile
            var kept = (List<PhysicsObj>)typeof(Player).GetField("visibleObjectsScratch", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

            Assert.AreEqual(0, kept.Count);
        }

        [TestMethod]
        public void AMonster_ChoosesAmongTheTargetsInRange()
        {
            var monster = NewMonster(1, 0);
            var near = NewPlayer(1);
            var far = NewPlayer(2, 60);
            var teleporting = NewPlayer(3);

            teleporting.Teleporting = true;

            monster.PhysicsObj.ObjMaint.AddVisibleTargets(new List<PhysicsObj> { far.PhysicsObj, teleporting.PhysicsObj, near.PhysicsObj });

            Assert.AreEqual(3, monster.PhysicsObj.ObjMaint.GetVisibleTargetsCount());
            CollectionAssert.AreEqual(new Creature[] { near }, monster.GetAttackTargets());

            monster.CheckTargets_Inner();

            Assert.AreSame(near, monster.AttackTarget);
        }

        private static void Knows(WorldObject worldObject, params Player[] players)
        {
            worldObject.PhysicsObj.ObjMaint.AddKnownPlayers(players.Select(p => p.PhysicsObj).ToList());
        }

        /// <summary>
        /// Takes what waits to be sent to a player, and compares it.
        /// </summary>
        private static void Received(Player player, params GameMessage[] messages)
        {
            var waiting = (OutboundMessageQueue)typeof(ServerConnection).GetField("waiting", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player.Session.Network.Connection);
            var received = new List<string>();

            while (waiting.TryPeek(out _, out var bytes))
            {
                received.Add(Convert.ToHexString(bytes));
                waiting.Dequeue();
            }

            CollectionAssert.AreEqual(messages.Select(m => Convert.ToHexString(m.Data.ToArray())).ToList(), received);
        }

        private Player NewPlayer(uint number, float distance = 5)
        {
            var player = OutboundBytes.NewFullPlayer(0x50001000 + number);
            var connection = new ServerConnection(new NoTransport(), player.Session, new ServerConnectionOptions(), 1, 1, 1, 1, 1);

            OutboundBytes.SetMember(player.Session, "Network", new NetworkSession(connection));

            player.Attackable = true;

            return Put(player, distance);
        }

        private Creature NewMonster(uint number, float distance)
        {
            var monster = OutboundBytes.NewObject<Creature>(0x80001000 + number);

            monster.Biota.WeenieType = WeenieType.Creature;
            monster.Attackable = true;
            monster.SetProperty(PropertyFloat.VisualAwarenessRange, 30);

            OutboundBytes.SetMember(monster, "IsMonster", true);
            OutboundBytes.SetMember(monster, "EmoteManager", new EmoteManager(monster));

            return Put(monster, distance);
        }

        private T Put<T>(T worldObject, float distance) where T : WorldObject
        {
            var place = new Vector3(20 + distance, 20, 94);

            OutboundBytes.Place(worldObject, new Position(0xA9B40001, place, Quaternion.Identity));

            var physicsObj = new PhysicsObj(world) { Position = new WorldPosition(0xA9B40001, place, Quaternion.Identity) };

            physicsObj.SetObjectId(worldObject.Guid.Full);
            physicsObj.SetWeenieObj(new WorldObjectWeenie(worldObject));

            OutboundBytes.SetMember(worldObject, "PhysicsObj", physicsObj);

            alive.Add(worldObject);

            return worldObject;
        }

        private sealed class NoTransport : IServerConnectionTransport
        {
            public void SendDatagram(ReadOnlySpan<byte> datagram)
            {
            }
        }
    }
}
