using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common;
using ACE.Database.Models.Shard;
using ACE.DatLoader;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Chess;
using ACE.Server.Managers;
using ACE.Server.Network;
using ACE.Server.Network.Enum;
using ACE.Server.Network.GameEvent;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.Tests.Physics.Library;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

using Position = ACE.Entity.Position;

namespace ACE.Server.Tests.Network.Outbound
{
    /// <summary>
    /// The messages with a structure of the server in them, or whose class had more than plain writes. The structures' own writers in
    /// ACE.Server.Network.Structure are no longer used by the server: here they are the old statements.
    /// </summary>
    [TestClass]
    public class OutboundStructureTests
    {
        private static void SameEvent(Session session, GameEventType type, Action<BinaryWriter> statements, Func<GameMessage> make)
        {
            var expected = OutboundBytes.Event(session, type, statements);

            session.GameEventSequence--;

            OutboundBytes.Same(expected, make());
        }

        [TestMethod]
        public void Allegiance_TheSameBytesAsBefore()
        {
            DatFiles.Require();         // the skills are worked out by the formulas in them

            var session = OutboundBytes.NewFullPlayer(0x50000ABC).Session;
            var online = OnlinePlayers();

            try
            {
                var players = new[] { session.Player }.Concat(new[] { 0x50001000u, 0x50001025u, 0x5000104Au, 0x5000106Fu }.Select(OutboundBytes.NewFullPlayer)).ToList();

                var allegiance = OutboundBytes.NewObject<Allegiance>(0x80000BBB);
                OutboundBytes.Place(allegiance, null);
                allegiance.SetProperty(PropertyString.AllegianceName, "The Allegiance");
                allegiance.SetProperty(PropertyString.AllegianceMotd, "Welcome");

                var monarch = new AllegianceNode(players[1].Guid, allegiance) { Rank = 5 };
                var patron = new AllegianceNode(players[2].Guid, allegiance, monarch, monarch) { Rank = 3 };
                var node = new AllegianceNode(players[0].Guid, allegiance, monarch, patron) { Rank = 2 };
                var vassals = players.Skip(3).Select(p => new AllegianceNode(p.Guid, allegiance, monarch, node) { Rank = 1, Vassals = new Dictionary<uint, AllegianceNode>() }).ToList();

                monarch.Vassals = new Dictionary<uint, AllegianceNode> { [patron.PlayerGuid.Full] = patron };
                patron.Vassals = new Dictionary<uint, AllegianceNode> { [node.PlayerGuid.Full] = node };
                node.Vassals = vassals.ToDictionary(v => v.PlayerGuid.Full);

                allegiance.Monarch = monarch;
                allegiance.Members = vassals.Append(monarch).Append(patron).Append(node).ToDictionary(n => n.PlayerGuid);
                allegiance.Officers = new Dictionary<ObjectGuid, AllegianceNode>();

                foreach (var player in players)
                {
                    online[player.Guid.Full] = player;

                    player.Level = 126;
                    player.Gender = 2;
                    player.Heritage = 3;
                    player.Allegiance = allegiance;
                    player.AllegianceNode = allegiance.Members[player.Guid];
                    player.AllegianceXPCached = 5_000_000_000;      // more than 32 bits
                    player.AllegianceXPGenerated = 77;

                    foreach (var skill in new[] { Skill.Leadership, Skill.Loyalty })
                        player.Skills[skill] = new CreatureSkill(player, skill, new PropertiesSkill { InitLevel = (uint)skill, SAC = SkillAdvancementClass.Trained });
                }

                // the monarch, a patron who is one, someone between and one at the end; and then nobody
                foreach (var member in allegiance.Members.Values.Append(null))
                {
                    var with = member != null ? allegiance : null;

                    SameEvent(session, GameEventType.AllegianceUpdate, writer =>
                    {
                        writer.Write(member?.Rank ?? 0u);
                        writer.Write(new AllegianceProfile(with, member));
                    }, () => new GameEventAllegianceUpdate(session, with, member));

                    SameEvent(session, GameEventType.AllegianceInfoResponse, writer =>
                    {
                        writer.Write(0x50001000u);
                        writer.Write(new AllegianceProfile(with, member));
                    }, () => new GameEventAllegianceInfoResponse(session, 0x50001000, new AllegianceProfile(with, member)));
                }
            }
            finally
            {
                online.Clear();
            }
        }

        [TestMethod]
        [DataRow(PropertyBool.IsAdmin, new[] { "Abuse", "Admin", "Audit", "Av1", "Av2", "Av3", "Sentinel", "Help" })]
        [DataRow(PropertyBool.IsArch, new[] { "Abuse", "Audit", "Av1", "Av2", "Av3", "Sentinel", "Help" })]
        [DataRow(PropertyBool.IsSentinel, new[] { "Abuse", "Audit", "Av1", "Av2", "Av3", "Sentinel", "Help" })]
        [DataRow(PropertyBool.IsAdvocate, new[] { "Abuse", "Av1", "Av2", "Av3", "Help" })]
        [DataRow(PropertyBool.IsPsr, new string[0])]        // had no count before: the message ended at its header
        public void ChannelIndex_TheSameBytesAsBefore(PropertyBool role, string[] channels)
        {
            var session = OutboundBytes.NewSession();

            session.Player.SetProperty(role, true);

            SameEvent(session, GameEventType.ChannelIndex, writer =>
            {
                writer.Write((uint)channels.Length);

                foreach (var channel in channels)
                    writer.WriteString16L(channel);
            }, () => new GameEventChannelIndex(session));
        }

        [TestMethod]
        public void ChannelIndex_OneListForAPlayerWithTwoRoles()
        {
            var session = OutboundBytes.NewSession();

            session.Player.SetProperty(PropertyBool.IsAdmin, true);
            var expected = new GameEventChannelIndex(session).Data.ToArray();

            session.Player.SetProperty(PropertyBool.IsAdvocate, true);
            session.GameEventSequence--;

            OutboundBytes.Same(expected, new GameEventChannelIndex(session));
        }

        [TestMethod]
        public void FriendsAndChannelList_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewFullPlayer(0x50000ABC).Session;
            var online = OnlinePlayers();

            try
            {
                var here = OutboundBytes.NewFullPlayer(0x50001000);
                here.Name = "Here";
                here.ChannelsActive = Channel.Help | Channel.Admin;

                var hiding = OutboundBytes.NewFullPlayer(0x50001025);
                hiding.Name = "Hiding";
                hiding.ChannelsActive = Channel.Admin;
                hiding.Character.CharacterOptions2 |= (int)CharacterOptions2.AppearOffline;

                online[here.Guid.Full] = here;
                online[hiding.Guid.Full] = hiding;

                SameEvent(session, GameEventType.ChannelList, writer =>
                {
                    writer.Write(1u);
                    writer.WriteString16L("Here");
                }, () => new GameEventChannelList(session, Channel.Help));

                static void Friend(BinaryWriter writer, uint id, bool isOnline, string name)
                {
                    writer.Write(id);
                    writer.Write(isOnline ? 1u : 0u);
                    writer.Write(0u);
                    writer.WriteString16L(name);
                    writer.Write(0u);
                    writer.Write(0u);
                }

                var friends = session.Player.Character.CharacterPropertiesFriendList;

                foreach (var id in new[] { 0x50001000u, 0x50001025u, 0x5000FFFFu })
                    friends.Add(new CharacterPropertiesFriendList { FriendId = id });

                SameEvent(session, GameEventType.FriendsListUpdate, writer =>
                {
                    writer.Write(3u);
                    Friend(writer, 0x50001000, true, "Here");
                    Friend(writer, 0x50001025, false, "Hiding");
                    Friend(writer, 0x5000FFFF, false, "");
                    writer.Write(0u);
                }, () => new GameEventFriendsListUpdate(session));

                SameEvent(session, GameEventType.FriendsListUpdate, writer =>
                {
                    writer.Write(1u);
                    Friend(writer, 0x50001000, false, "Here");
                    writer.Write(4u);
                }, () => new GameEventFriendsListUpdate(session, GameEventFriendsListUpdate.FriendsUpdateTypeFlag.FriendStatusChanged, friends.First(), true, false));
            }
            finally
            {
                online.Clear();
            }
        }

        [TestMethod]
        public void Fellowship_TheSameBytesAsBefore()
        {
            DatFiles.Require();         // the vitals are worked out by the formulas in them

            var player = OutboundBytes.NewFullPlayer(0x50000ABC);
            var session = player.Session;

            SameEvent(session, GameEventType.FellowshipFullUpdate, writer => { }, () => new GameEventFellowshipFullUpdate(session));

            var fellowship = new Fellowship(player, "The Fellowship", true);
            player.Fellowship = fellowship;
            player.Level = 126;

            for (var i = 1u; i < 5; i++)
            {
                var fellow = OutboundBytes.NewFullPlayer(0x50001000 + i * 37);
                fellow.Fellowship = fellowship;
                fellowship.FellowshipMembers[fellow.Guid.Full] = new WeakReference<Player>(fellow);
                KeepAlive.Add(fellow);
            }

            for (var i = 1u; i < 9; i++)
                fellowship.DepartedMembers[0x50001000 + i * 97] = (int)i;

            fellowship.FellowshipLocks["second"] = new FellowshipLockData(12345678.5) { Sequence = 2 };
            fellowship.FellowshipLocks["first"] = new FellowshipLockData(5);

            static void Fellow(BinaryWriter writer, Player fellow, uint shareLoot)
            {
                writer.WriteGuid(fellow.Guid);
                writer.Write(0u);
                writer.Write(0u);
                writer.Write(fellow.Level ?? 1);
                writer.Write(fellow.Health.MaxValue);
                writer.Write(fellow.Stamina.MaxValue);
                writer.Write(fellow.Mana.MaxValue);
                writer.Write(fellow.Health.Current);
                writer.Write(fellow.Stamina.Current);
                writer.Write(fellow.Mana.Current);
                writer.Write(shareLoot);
                writer.WriteString16L(fellow.Name);
            }

            SameEvent(session, GameEventType.FellowshipFullUpdate, writer =>
            {
                var fellows = fellowship.GetFellowshipMembers();

                PackableHashTable.WriteHeader(writer, fellows.Count, 16);

                foreach (var fellow in new SortedDictionary<uint, Player>(fellows, new HashComparer(16)).Values)
                    Fellow(writer, fellow, 0x10);

                writer.WriteString16L("The Fellowship");
                writer.Write(player.Guid.Full);
                writer.Write(1u);
                writer.Write(0u);
                writer.Write(0u);
                writer.Write(0u);
                writer.Write(fellowship.DepartedMembers);
                writer.Write(fellowship.FellowshipLocks);
            }, () => new GameEventFellowshipFullUpdate(session));

            foreach (var shareLoot in new[] { false, true })
            {
                SameEvent(session, GameEventType.FellowshipUpdateFellow, writer =>
                {
                    Fellow(writer, player, shareLoot ? 2u : 0u);
                    writer.Write((uint)FellowUpdateType.Vitals);
                }, () => new GameEventFellowshipUpdateFellow(session, player, shareLoot, FellowUpdateType.Vitals));
            }
        }

        private static readonly List<Player> KeepAlive = new List<Player>();

        [TestMethod]
        public void HousePanels_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();

            var buy = new List<HousePayment> { new HousePayment { Num = 3, Paid = 1, WeenieID = 9, Name = "Pyreal", PluralName = "Pyreals" }, new HousePayment { Num = 1, WeenieID = 10, Name = "Writ of Ref\u00FCge", PluralName = "Writs" } };
            var rent = new List<HousePayment> { buy[1] };

            var data = new HouseData { BuyTime = 1, RentTime = 2, Type = HouseType.Villa, MaintenanceFree = true, Position = new Position(0xA9B40021, 1, 2, 3, 0, 0, 0.6f, 0.8f), Buy = buy, Rent = rent };

            SameEvent(session, GameEventType.HouseData, writer => writer.Write(data), () => new GameEventHouseData(session, data));

            var profile = new HouseProfile { DwellingID = 12, OwnerID = session.Player.Guid, Bitmask = HouseBitfield.RequiresMonarch, MinLevel = -1, MaxLevel = 5, MinAllegRank = -1, MaxAllegRank = 6, MaintenanceFree = true, Type = HouseType.Mansion, OwnerName = "Zo\u00EB", Buy = buy, Rent = rent };

            SameEvent(session, GameEventType.HouseProfile, writer =>
            {
                writer.Write(0x70001234u);
                writer.Write(profile);
            }, () => new GameEventHouseProfile(session, new ObjectGuid(0x70001234), profile));

            SameEvent(session, GameEventType.UpdateRentPayment, writer => writer.Write(new List<HousePayment>()), () => new GameEventHouseUpdateRentPayment(session));

            var locations = new List<uint> { 0xA9B40021, 0x12340001 };

            SameEvent(session, GameEventType.AvailableHouses, writer =>
            {
                writer.Write((uint)HouseType.Villa);
                writer.Write(locations);
                writer.Write(17);
            }, () => new GameEventHouseAvailableHouses(session, HouseType.Villa, locations, 17));
        }

        [TestMethod]
        public void HousePermissions_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewFullPlayer(0x50000ABC).Session;
            var online = OnlinePlayers();

            try
            {
                foreach (var guests in new[] { 0, 1, 24 })
                {
                    var house = OutboundBytes.NewObject<House>(0x70005555);
                    house.Guests = new Dictionary<ObjectGuid, bool>();
                    house.OpenToEveryone = guests == 1;
                    house.MonarchId = guests == 1 ? 0x50000001u : null;

                    for (var i = 0u; i < guests; i++)
                    {
                        var guest = OutboundBytes.NewPlayer(0x50005000 + i * 37);

                        online[guest.Guid.Full] = guest;
                        house.Guests[guest.Guid] = i % 3 == 0;
                    }

                    var restrictions = new RestrictionDB(house);

                    SameEvent(session, GameEventType.HouseUpdateRestrictions, writer =>
                    {
                        var other = OutboundBytes.NewObject<House>(0x70005555);

                        writer.Write(other.Sequences.GetNextSequence(SequenceType.UpdateRestrictionDB));
                        writer.Write(other.Guid.Full);
                        writer.Write(restrictions);
                    }, () => new GameEventHouseUpdateRestrictions(session, house, restrictions));

                    var access = OutboundBytes.Event(session, GameEventType.UpdateHAR, writer => writer.Write(new HouseAccess(house)));

                    // the table's size is 128, as in the last retail client, and was 64; the guests' order is that of 64 still
                    Assert.AreEqual(64, access[30]);
                    access[30] = 128;

                    session.GameEventSequence--;

                    OutboundBytes.Same(access, new GameEventUpdateHAR(session, house));
                }
            }
            finally
            {
                online.Clear();
            }
        }

        [TestMethod]
        public void Enchantments_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();

            var enchantments = new List<Enchantment>();

            for (var i = 1; i < 4; i++)
            {
                var enchantment = (Enchantment)RuntimeHelpers.GetUninitializedObject(typeof(Enchantment));

                enchantment.SpellID = i == 3 ? (ushort)SpellId.Vitae : (ushort)(i * 1000);
                enchantment.Layer = (ushort)i;
                enchantment.HasSpellSetID = 1;
                enchantment.SpellCategory = (ushort)(i * 7);
                enchantment.PowerLevel = 300;
                enchantment.StartTime = -5.5;
                enchantment.Duration = 1800;
                enchantment.CasterGuid = 0x80000001;
                enchantment.DegradeModifier = 0.5f;
                enchantment.DegradeLimit = -666;
                enchantment.LastTimeDegraded = 3;
                enchantment.StatModType = EnchantmentTypeFlags.SingleStat | EnchantmentTypeFlags.Beneficial;
                enchantment.StatModKey = 6;
                enchantment.StatModValue = 1.5f;
                enchantment.SpellSetID = 13;

                enchantments.Add(enchantment);
            }

            foreach (var enchantment in enchantments)
                SameEvent(session, GameEventType.MagicUpdateEnchantment, writer => writer.Write(enchantment), () => new GameEventMagicUpdateEnchantment(session, enchantment));

            SameEvent(session, GameEventType.MagicUpdateMultipleEnchantments, writer => writer.Write(enchantments), () => new GameEventMagicUpdateMultipleEnchantments(session, enchantments));

            var spells = enchantments.Select(e => new LayeredSpell(e.SpellID, e.Layer)).ToList();

            SameEvent(session, GameEventType.MagicRemoveMultipleEnchantments, writer => writer.Write(spells), () => new GameEventMagicRemoveMultipleEnchantments(session, spells));
            SameEvent(session, GameEventType.MagicDispelMultipleEnchantments, writer => writer.Write(spells), () => new GameEventMagicDispelMultipleEnchantments(session, spells));

            var entries = enchantments.Select(e => new PropertiesEnchantmentRegistry { SpellId = e.SpellID, LayerId = e.Layer }).ToList();

            SameEvent(session, GameEventType.MagicDispelMultipleEnchantments, writer => writer.Write(entries), () => new GameEventMagicDispelMultipleEnchantments(session, entries));
        }

        [TestMethod]
        public void IdentifyObjectResponse_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();

            // the event's own constructors make the profile from an object, which needs more of the server than a test has
            foreach (var success in new[] { false, true })
            {
                var info = NewAppraiseInfo(success);
                var definition = info.ToDefinition(0x80001234);

                var expected = OutboundBytes.Message(GameMessageOpcode.None, writer =>
                {
                    writer.Write(0x80001234u);
                    writer.Write(info);
                });

                var bytes = new byte[2048];
                var messageWriter = new ACE.Networking.Common.Messages.MessageWriter(bytes);

                definition.Write(ref messageWriter);

                Assert.AreEqual(Convert.ToHexString(expected), Convert.ToHexString(messageWriter.WrittenSpan));
            }

            SameEvent(session, GameEventType.IdentifyObjectResponse, writer =>
            {
                writer.Write(0x80001234u);
                writer.Write(new AppraiseInfo());
            }, () => new GameEventIdentifyObjectResponse(session, 0x80001234));
        }

        private static AppraiseInfo NewAppraiseInfo(bool success)
        {
            var info = new AppraiseInfo
            {
                Success = success,
                Flags = (IdentifyResponseFlags)0x7FFF,        // all of them
                PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.Value] = 5, [PropertyInt.EncumbranceVal] = 6, [PropertyInt.Bonded] = 1, [PropertyInt.ItemWorkmanship] = 7 },
                PropertiesInt64 = new Dictionary<PropertyInt64, long> { [PropertyInt64.ItemTotalXp] = 5_000_000_000, [PropertyInt64.ItemBaseXp] = 1 },
                PropertiesBool = new Dictionary<PropertyBool, bool> { [PropertyBool.Inscribable] = true, [PropertyBool.IsSellable] = false },
                PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.ManaRate] = -0.05, [PropertyFloat.WeaponDefense] = 1.1 },
                PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.LongDesc] = "A l\u00F6n thing", [PropertyString.Use] = "" },
                PropertiesDID = new Dictionary<PropertyDataId, uint> { [PropertyDataId.Spell] = 2054 },
                PropertiesIID = new Dictionary<PropertyInstanceId, uint> { [PropertyInstanceId.Wielder] = 0x50000ABC },
                SpellBook = new List<uint> { 2054, 0x80000001 },
                ArmorProfile = Filled<ArmorProfile>(),
                CreatureProfile = Filled<CreatureProfile>(),
                WeaponProfile = Filled<WeaponProfile>(),
                HookProfile = Filled<HookProfile>(),
                ArmorLevels = Filled<ArmorLevel>(),
                ArmorHighlight = ArmorMask.ArmorLevel | ArmorMask.FireProtection,
                ArmorColor = ArmorMask.FireProtection,
                WeaponHighlight = WeaponMask.Damage,
                WeaponColor = WeaponMask.Damage,
                ResistHighlight = ResistMask.ResistAcid | ResistMask.ResistFire,
                ResistColor = ResistMask.ResistFire,
            };

            return info;
        }

        /// <summary>
        /// A structure whose every field and property has a value of its own.
        /// </summary>
        private static T Filled<T>()
        {
            var structure = RuntimeHelpers.GetUninitializedObject(typeof(T));
            var next = 1;

            foreach (var field in typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var type = field.FieldType;

                if (type.IsEnum)
                    field.SetValue(structure, Enum.ToObject(type, type == typeof(CreatureProfileFlags) ? 9 : next++));
                else if (type == typeof(bool))
                    field.SetValue(structure, true);
                else if (type.IsPrimitive)
                    field.SetValue(structure, Convert.ChangeType(next++, type));
            }

            return (T)structure;
        }

        [TestMethod]
        public void Squelches_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();
            var db = new SquelchDB(new List<CharacterPropertiesSquelch>(), SquelchMask.None);

            SameEvent(session, GameEventType.SetSquelchDB, writer => writer.Write(db), () => new GameEventSetSquelchDB(session, db));

            db.Accounts["account"] = 0x50000002;
            db.Accounts["another"] = 0x50000003;

            for (var i = 0u; i < 5; i++)
                db.Characters[0x50001000 + i * 37] = new SquelchInfo(SquelchMask.Speech | SquelchMask.Tell, "Other" + i, i == 2);

            db.Globals.Filters.Add(SquelchMask.Combat);

            SameEvent(session, GameEventType.SetSquelchDB, writer => writer.Write(db), () => new GameEventSetSquelchDB(session, db));
        }

        [TestMethod]
        public void Books_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();

            var pages = new List<PropertiesBookPageData>
            {
                new PropertiesBookPageData { AuthorId = 0x50000001, AuthorName = "Zo\u00EB", AuthorAccount = "account", PageText = null },
                new PropertiesBookPageData { AuthorId = 0xFFFFFFFF, AuthorName = "", AuthorAccount = "", IgnoreAuthor = true, PageText = "It w\u00E4s a dark night." },
            };

            foreach (var isAdmin in new[] { false, true })
            {
                session.Player.SetProperty(PropertyBool.IsAdmin, isAdmin);

                SameEvent(session, GameEventType.BookDataResponse, writer =>
                {
                    writer.Write(0x80000001u);
                    writer.Write(5);
                    writer.Write(5);
                    writer.Write(1000);
                    writer.Write(pages.Count);

                    foreach (var page in pages)
                    {
                        writer.Write(page.AuthorId);
                        writer.WriteString16L(page.AuthorName);
                        writer.WriteString16L(isAdmin ? page.AuthorAccount : "beer good");
                        writer.Write(0xFFFF0002);
                        writer.Write(page.PageText != null ? 1 : 0);
                        writer.Write(isAdmin ? 1 : 0);

                        if (page.PageText != null)
                            writer.WriteString16L(page.PageText);
                    }

                    writer.WriteString16L("Inscribed");
                    writer.Write(isAdmin ? 0x50000001u : 0u);
                    writer.WriteString16L("Author");
                }, () => new GameEventBookDataResponse(session, 0x80000001, 1000, 5, pages, "Inscribed", isAdmin ? 0x50000001 : 0xFFFFFFFF, "Author", isAdmin));

                foreach (var page in pages)
                {
                    SameEvent(session, GameEventType.BookPageDataResponse, writer =>
                    {
                        writer.Write(0x80000001u);
                        writer.Write(3);
                        writer.Write(page.AuthorId);
                        writer.WriteString16L(page.AuthorName);
                        writer.WriteString16L(isAdmin ? page.AuthorAccount : "Password is cheese");
                        writer.Write(0xFFFF0002);
                        writer.Write(1);
                        writer.Write(page.IgnoreAuthor ? 1 : 0);
                        writer.WriteString16L(page.PageText);
                    }, () => new GameEventBookPageDataResponse(session, 0x80000001, 3, page));
                }
            }
        }

        [TestMethod]
        public void ChessAndSalvage_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();

            foreach (var type in Enum.GetValues<ChessMoveType>())
            {
                var move = new ChessMoveData { Type = type, PlayerGuid = session.Player.Guid, Color = ChessColor.Black, PieceGuid = new ObjectGuid(0x80000010), From = new ChessPieceCoord(1, 2), To = new ChessPieceCoord(3, 4) };

                SameEvent(session, GameEventType.OpponentTurn, writer =>
                {
                    writer.Write(0x80000009u);
                    writer.Write((int)ChessColor.Black);
                    writer.Write(move);
                }, () => new GameEventOpponentTurn(session, new ObjectGuid(0x80000009), move));
            }

            var messages = new List<SalvageMessage>
            {
                new SalvageMessage(MaterialType.Gold, Skill.Salvaging) { Amount = 5, Workmanship = 12.5f, NumItemsInMaterial = 3 },
                new SalvageMessage(MaterialType.Iron, Skill.Salvaging) { Amount = 100, Workmanship = 7, NumItemsInMaterial = 1 },
            };

            session.Player.AugmentationBonusSalvage = 3;

            foreach (var (skill, bonus) in new[] { (Skill.Salvaging, 75), (Skill.WeaponTinkering, 0) })
            {
                SameEvent(session, GameEventType.SalvageOperationsResult, writer =>
                {
                    writer.Write((uint)skill);
                    writer.Write(0);
                    writer.Write(messages.Count);

                    foreach (var message in messages)
                        writer.Write(new SalvageResult(message));

                    writer.Write(bonus);
                }, () => new GameEventSalvageOperationsResult(session, skill, messages));
            }
        }

        [TestMethod]
        public void TheCharacterSheet_TheSameBytesAsBefore()
        {
            var player = OutboundBytes.NewFullPlayer(0x50000ABC);
            var session = player.Session;
            var titles = player.Character.CharacterPropertiesTitleBook;

            foreach (var id in new[] { 5u, 77u, 300u })
                titles.Add(new CharacterPropertiesTitleBook { TitleId = id });

            player.CharacterTitleId = 77;

            SameEvent(session, GameEventType.CharacterTitle, writer =>
            {
                writer.Write(1u);
                writer.Write(77);
                writer.Write(3);

                foreach (var title in titles)
                    writer.Write(title.TitleId);
            }, () => new GameEventCharacterTitle(session));

            Assert.AreEqual(3, player.NumCharacterTitles);

            for (var i = 0u; i < 6; i++)
            {
                var item = OutboundBytes.NewObject<GenericObject>(0x80000100 + i);

                item.Biota.WeenieType = i % 3 == 0 ? WeenieType.Container : WeenieType.Generic;
                item.RequiresPackSlot = i % 3 == 1;
                item.PlacementPosition = (int)(i * 5 % 6);

                player.Inventory[item.Guid] = item;
            }

            SameEvent(session, GameEventType.ViewContents, writer =>
            {
                writer.Write(player.Guid.Full);
                writer.Write(6u);

                foreach (var item in player.Inventory.Values.OrderBy(i => i.PlacementPosition))
                {
                    writer.Write(item.Guid.Full);
                    writer.Write((uint)(item.WeenieType == WeenieType.Container ? ContainerType.Container : item.RequiresPackSlot ? ContainerType.Foci : ContainerType.NonContainer));
                }
            }, () => new GameEventViewContents(session, player));

            var appearance = new uint[] { 0x0400007E, 0x01000055, 0x05001234, 0x05004321, 0x05000111, 0x05000112, 0x05000113, 0x05000114, 0x05000115, 0x05000116, 0x04001999, 0x04002000, 0x04001111, 0x02000001 };

            player.PaletteBaseDID = appearance[0];
            player.HeadObjectDID = appearance[1];
            player.EyesTextureDID = appearance[4];
            player.DefaultEyesTextureDID = appearance[5];
            player.NoseTextureDID = appearance[6];
            player.DefaultNoseTextureDID = appearance[7];
            player.MouthTextureDID = appearance[8];
            player.DefaultMouthTextureDID = appearance[9];
            player.SkinPaletteDID = appearance[10];
            player.HairPaletteDID = appearance[11];
            player.EyesPaletteDID = appearance[12];
            player.SetupTableId = appearance[13];

            foreach (var isEmpyrean in new[] { false, true })
            {
                player.MotionTableId = isEmpyrean ? 0x0900020Eu : 0x09000001;

                SameEvent(session, GameEventType.StartBarber, writer =>
                {
                    foreach (var id in appearance)
                        writer.Write(id);

                    writer.Write(isEmpyrean ? 1 : 0);
                    writer.Write(0);
                }, () => new GameEventStartBarber(session));
            }
        }

        [TestMethod]
        [DataRow(false, AccessLevel.Admin, "Zo\u00EB", "+Admin")]        // the character says who has a "+"
        [DataRow(true, AccessLevel.Admin, "+Zo\u00EB", "+Admin")]        // the account does
        [DataRow(true, AccessLevel.Player, "Zo\u00EB", "Admin")]
        public void CharacterList_TheSameBytesAsBefore(bool byAccount, AccessLevel accessLevel, string first, string second)
        {
            var session = OutboundBytes.NewSession();

            OutboundBytes.SetMember(session, "Account", "account");
            OutboundBytes.SetMember(session, "AccessLevel", accessLevel);

            var characters = new List<Character>
            {
                new Character { Id = 0x50000001, Name = "Zo\u00EB" },
                new Character { Id = 0x50000002, Name = "Admin", IsPlussed = true, DeleteTime = 99999999999 },      // in the future: 1 second
            };

            var expected = OutboundBytes.Message(GameMessageOpcode.CharacterList, writer =>
            {
                writer.Write(0u);
                writer.Write(2);
                writer.Write(0x50000001u);
                writer.WriteString16L(first);
                writer.Write(0u);
                writer.Write(0x50000002u);
                writer.WriteString16L(second);
                writer.Write(1u);
                writer.Write(0u);
                writer.Write(11u);
                writer.WriteString16L("account");
                writer.Write(1u);
                writer.Write(1u);
            });

            var accounts = ConfigManager.Config.Server.Accounts;
            var before = accounts.OverrideCharacterPermissions;

            try
            {
                accounts.OverrideCharacterPermissions = byAccount;

                OutboundBytes.Same(expected, new GameMessageCharacterList(characters, session));
            }
            finally
            {
                accounts.OverrideCharacterPermissions = before;
            }
        }

        [TestMethod]
        public void CharacterRestore_TheSameBytesAsBefore()
        {
            var expected = OutboundBytes.Message(GameMessageOpcode.CharacterRestoreResponse, writer =>
            {
                writer.Write(1u);
                writer.Write(0x50000001u);
                writer.WriteString16L("Zo\u00EB");
                writer.Write(5u);
            });

            OutboundBytes.Same(expected, new GameMessageCharacterRestore(0x50000001, "Zo\u00EB", 5));
        }

        [TestMethod]
        public void DatPatching_TheSameBytesAsBefore()
        {
            var expected = OutboundBytes.Message(GameMessageOpcode.DDD_Interrogation, writer =>
            {
                foreach (var value in new[] { 1u, 1u, 5u, 2u, 0u, 1u })
                    writer.Write(value);
            });

            OutboundBytes.Same(expected, new GameMessageDDDInterrogation());

            var missing = new Dictionary<DatDatabaseType, Dictionary<uint, List<uint>>>
            {
                [DatDatabaseType.HighRes] = new Dictionary<uint, List<uint>> { [497] = new List<uint> { 9, 8 } },
                [DatDatabaseType.Cell] = new Dictionary<uint, List<uint>> { [980] = new List<uint> { 1, 2, 3 }, [982] = new List<uint> { 4 } },
                [DatDatabaseType.Language] = new Dictionary<uint, List<uint>> { [992] = new List<uint> { 7 } },
                [DatDatabaseType.Portal] = new Dictionary<uint, List<uint>> { [2070] = new List<uint> { 5, 6 } },
            };

            expected = OutboundBytes.Message(GameMessageOpcode.DDD_BeginDDD, writer =>
            {
                foreach (var value in new[] { 123456, 5 })
                    writer.Write(value);

                foreach (var value in new[] { 0, 1, 2070, 2, 5, 6, 0 })
                    writer.Write(value);

                foreach (var value in new[] { 1, 3, 992, 1, 7, 0 })
                    writer.Write(value);

                // the cells' files are to be purged, and the others downloaded
                foreach (var value in new[] { 1, 2, 980, 0, 3, 1, 2, 3, 1, 2, 982, 0, 1, 4 })
                    writer.Write(value);

                foreach (var value in new[] { DDDManager.HiFi_String_As_Int, 1, 497, 2, 9, 8, 0 })
                    writer.Write(value);
            });

            OutboundBytes.Same(expected, new GameMessageDDDBeginDDD(5, 123456, missing));
        }

        [TestMethod]
        public void DatFile_TheSameBytesAsBefore()
        {
            DatFiles.Require();

            var before = DDDManager.DatFileSizes;

            try
            {
                DDDManager.DatFileSizes = new() { [DatDatabaseType.Portal] = new() { [0x02000001] = (0, 0) } };

                var contents = DDDManager.TryGetDatFileContentsForTransmission(0x02000001, DatDatabaseType.Portal, out var datFile, out _);

                var expected = OutboundBytes.Message(GameMessageOpcode.DDD_DataMessage, writer =>
                {
                    writer.Write(0u);
                    writer.Write(1u);
                    writer.Write((uint)datFile.GetFileType(DatDatabaseType.Portal));
                    writer.Write(0x02000001u);
                    writer.Write(datFile.Iteration);
                    writer.Write(false);
                    writer.Write(3);
                    writer.Write(contents.Length + 4);
                    writer.Write(contents);
                });

                OutboundBytes.Same(expected, new GameMessageDDDDataMessage(0x02000001, DatDatabaseType.Portal));

                // a file that there is none of: the message ends at its header
                OutboundBytes.Same(OutboundBytes.Message(GameMessageOpcode.DDD_DataMessage, writer => { }), new GameMessageDDDDataMessage(0x02FFFFFF, DatDatabaseType.Portal));
            }
            finally
            {
                DDDManager.DatFileSizes = before;
            }
        }

        [TestMethod]
        public void TurbineChat_TheSameBytesAsBefore()
        {
            foreach (var isEvent in new[] { true, false })
            {
                var blobType = isEvent ? ChatNetworkBlobType.NETBLOB_EVENT_BINARY : ChatNetworkBlobType.NETBLOB_RESPONSE_BINARY;

                // one text of more than 127 letters, whose length has two bytes
                foreach (var text in new[] { "", "hello", new string('x', 200) })
                {
                    var payload = OutboundBytes.Message(GameMessageOpcode.None, writer =>
                    {
                        writer.Write(7u);

                        if (!isEvent)
                        {
                            writer.Write(2u);
                            writer.Write(2u);
                            writer.Write(0u);
                            return;
                        }

                        foreach (var value in new[] { "Zo\u00EB", text })
                        {
                            if (value.Length < 128)
                                writer.Write((byte)value.Length);
                            else
                                writer.Write((ushort)((value.Length >> 8 | 0x80) | (value.Length & 0xFF) << 8));

                            writer.Write(System.Text.Encoding.Unicode.GetBytes(value));
                        }

                        writer.Write(0x0Cu);
                        writer.Write(0x50000001u);
                        writer.Write(0u);
                        writer.Write((uint)ChatType.General);
                    });

                    var expected = OutboundBytes.Message(GameMessageOpcode.TurbineChat, writer =>
                    {
                        writer.Write((uint)(payload.Length + 32));

                        foreach (var value in new[] { (uint)blobType, 1u, 1u, 0x000B00B5u, 1u, 0x000B00B5u, 0u, (uint)payload.Length })
                            writer.Write(value);

                        writer.Write(payload);
                    });

                    OutboundBytes.Same(expected, new GameMessageTurbineChat(blobType, ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYNAME, 7, "Zo\u00EB", text, 0x50000001, ChatType.General));
                }
            }
        }

        private static Dictionary<uint, Player> OnlinePlayers()
        {
            return (Dictionary<uint, Player>)typeof(PlayerManager).GetField("onlinePlayers", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        }
    }
}
