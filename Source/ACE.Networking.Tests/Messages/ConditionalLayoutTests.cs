using System;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameEvents;
using ACE.Networking.Common.Messages.GameMessages;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Tests.Messages
{
    /// <summary>
    /// Definitions whose layout depends on their values, and the layouts that are refused.
    /// </summary>
    [TestClass]
    public class ConditionalLayoutTests
    {
        [TestMethod]
        public void AMemberOfAnAllegiance_SendsItsLevelAndItsAge_OnlyWhenItHasThem()
        {
            const ulong longTime = 0x100000002;

            var cases = new (uint? Level, uint? Age, AllegianceIndex Layout, int Size, ulong TimeOnline)[]
            {
                (null, null, 0, 40, longTime),
                (126, null, AllegianceIndex.HasPackedLevel, 44, longTime),
                (null, 5000, AllegianceIndex.HasAllegianceAge, 40, 2),
                (126, 5000, AllegianceIndex.HasPackedLevel | AllegianceIndex.HasAllegianceAge, 44, 2),
            };

            foreach (var (level, age, layout, size, timeOnline) in cases)
            {
                // The flags of the layout that are given don't count: they are made from the values
                var given = AllegianceIndex.LoggedIn | (layout ^ (AllegianceIndex.HasPackedLevel | AllegianceIndex.HasAllegianceAge));
                var member = new AllegianceData(0x50000001, 10, 20, given, Gender.Female, HeritageGroup.Sho, 3, level, 100, 200, longTime, age, "Ann");

                var written = Pack(member);

                Assert.AreEqual(size, written.Length, $"{level}, {age}");
                Assert.AreEqual(AllegianceIndex.LoggedIn | layout, (AllegianceIndex)BitConverter.ToUInt32(written, 12), $"{level}, {age}");

                var back = Unpack<AllegianceData>(written);

                Assert.AreEqual(level, back.Level);
                Assert.AreEqual(age, back.AllegianceAge);

                // With an age the time is sent in 32 bits
                Assert.AreEqual(timeOnline, back.TimeOnline, $"{level}, {age}");
                Assert.AreEqual("Ann", back.Name);
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Pack(back)));
            }
        }

        [TestMethod]
        public void AnAllegiance_CountsItsMonarchWithItsMembers_AndHasNoMembersWithoutOne()
        {
            var monarch = new AllegianceData(0x50000001, 0, 0, AllegianceIndex.LoggedIn, Gender.Male, HeritageGroup.Aluvian, 5, 200, 1, 2, 3, 4, "Monarch");
            var records = new[] { new AllegianceRecord(0x50000001, monarch with { CharacterId = 0x50000002, Name = "Vassal" }) };

            var written = Pack(new AllegianceHierarchy { Monarch = monarch, Records = records });

            Assert.AreEqual(2, BitConverter.ToUInt16(written, 0));
            Assert.AreEqual(AllegianceHierarchy.Version, BitConverter.ToUInt16(written, 2));

            var back = Unpack<AllegianceHierarchy>(written);

            Assert.AreEqual("Monarch", back.Monarch.GetValueOrDefault().Name);
            Assert.HasCount(1, back.Records);
            Assert.AreEqual("Vassal", back.Records[0].Data.Name);
            Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Pack(back)));

            // Members can't be sent without the monarch that they are under
            var alone = Pack(new AllegianceHierarchy { Records = records });

            Assert.AreEqual(0, BitConverter.ToUInt16(alone, 0));

            var none = Unpack<AllegianceHierarchy>(alone);

            Assert.IsNull(none.Monarch);
            Assert.IsEmpty(none.Records);
        }

        [TestMethod]
        public void LayoutsThatTheEndOfRetailDidNotSend_AreRefused()
        {
            // The version of an allegiance, after the count of its members
            var allegiance = Pack(new AllegianceHierarchy());

            Unpack<AllegianceHierarchy>(allegiance);

            allegiance[2] = 0x0A;

            Assert.IsTrue(Refused<AllegianceHierarchy>(allegiance));

            // The version of the list of who may enter a house
            var access = Pack(new HouseAccess(HARBitfield.OpenHouse, 0, null, null));

            Assert.AreEqual(HouseAccess.Version, BitConverter.ToUInt32(access, 0));

            Unpack<HouseAccess>(access);

            access[0] = 0x01;

            Assert.IsTrue(Refused<HouseAccess>(access));

            // The mark of a page of a book, after its author and the author's name and account
            var page = Pack(new PageData(0x50000001, "", "", false, "text"));

            Assert.AreEqual(0xFFFF0002, BitConverter.ToUInt32(page, 12));

            Unpack<PageData>(page);

            page[12] = 0x01;

            Assert.IsTrue(Refused<PageData>(page));

            // The layout of a new character
            var character = Pack(default(CharacterGenerationResult));

            Assert.AreEqual(CharacterGenerationResult.MinSize, character.Length);
            Assert.AreEqual(1u, BitConverter.ToUInt32(character, 0));

            Unpack<CharacterGenerationResult>(character);

            character[0] = 0x02;

            Assert.IsTrue(Refused<CharacterGenerationResult>(character));
        }

        [TestMethod]
        public void APage_SendsItsText_OnlyWhenItHasOne()
        {
            var listed = new PageData(0x50000001, "Ann", "", true, null);
            var whole = listed with { Text = "Once" };

            var writtenListed = Pack(listed);
            var writtenWhole = Pack(whole);

            // A text of four letters is its length and the letters, padded to a multiple of four
            Assert.AreEqual(writtenListed.Length + 8, writtenWhole.Length);

            Assert.AreEqual(listed, Unpack<PageData>(writtenListed));
            Assert.AreEqual(whole, Unpack<PageData>(writtenWhole));

            // A text that is empty is still a text
            Assert.AreEqual(string.Empty, Unpack<PageData>(Pack(listed with { Text = string.Empty })).Text);
        }

        [TestMethod]
        public void TheAnswerToANewCharacter_HasTheCharacter_OnlyWithOk()
        {
            var made = new GameMessageCharacterCreateResponse(CharacterGenerationVerificationResponse.Ok, new CharacterIdentity(0x50000001, "Ann", 0));
            var taken = new GameMessageCharacterCreateResponse(CharacterGenerationVerificationResponse.NameInUse, null);

            var writtenMade = Write(made);
            var writtenTaken = Write(taken);

            Assert.AreEqual(20, writtenMade.Length);
            Assert.AreEqual(4, writtenTaken.Length);

            Assert.AreEqual(made, Read<GameMessageCharacterCreateResponse>(writtenMade));
            Assert.AreEqual(taken, Read<GameMessageCharacterCreateResponse>(writtenTaken));

            Assert.ThrowsExactly<InvalidOperationException>(() => Write(made with { Character = null }));
            Assert.ThrowsExactly<InvalidOperationException>(() => Write(taken with { Character = made.Character }));

            // Ok without the character is not a whole message
            var reader = new MessageReader(writtenMade.AsSpan(0, 4));

            Assert.IsFalse(GameMessageCharacterCreateResponse.TryRead(ref reader, out _));
        }

        [TestMethod]
        public void ABootAndABan_MayComeWithoutTheirText()
        {
            Assert.IsEmpty(Write(new GameMessageAccountBoot(null)));
            Assert.IsNull(Read<GameMessageAccountBoot>(Array.Empty<byte>()).Reason);
            Assert.AreEqual(" because of this", Read<GameMessageAccountBoot>(Write(new GameMessageAccountBoot(" because of this"))).Reason);

            var banned = new GameMessageAccountBanned(3600, null);
            var written = Write(banned);

            Assert.AreEqual(4, written.Length);
            Assert.AreEqual(banned, Read<GameMessageAccountBanned>(written));
            Assert.AreEqual(banned with { Reason = "why" }, Read<GameMessageAccountBanned>(Write(banned with { Reason = "why" })));

            // A text that is cut short is not a text that was left out
            var cut = new MessageReader(Write(banned with { Reason = "why" }).AsSpan(0, 6));

            Assert.IsFalse(GameMessageAccountBanned.TryRead(ref cut, out _));
        }

        [TestMethod]
        public void ADatFile_IsSentWithALengthThatCountsItself()
        {
            var data = new byte[] { 1, 2, 3, 4, 5 };
            var written = Write(new GameMessageDDDDataMessage(0, 1, 6, 0x06001234, 982, true, 3, data));

            // Five numbers, the byte that says whether it is compressed, the version, the length and the data
            Assert.AreEqual(20 + 1 + 4 + 4 + 5, written.Length);
            Assert.AreEqual(9u, BitConverter.ToUInt32(written, 25));

            var back = Read<GameMessageDDDDataMessage>(written);

            Assert.AreEqual(0x06001234u, back.DataId);
            Assert.AreEqual(982u, back.Iteration);
            Assert.IsTrue(back.IsCompressed);
            Assert.AreEqual(3, back.Version);
            CollectionAssert.AreEqual(data, back.Data.ToArray());

            // No data at all is a length of four
            var empty = Write(new GameMessageDDDDataMessage(0, 1, 6, 0x06001234, 982, false, 3, ReadOnlyMemory<byte>.Empty));

            Assert.AreEqual(4u, BitConverter.ToUInt32(empty, 25));
            Assert.IsTrue(Read<GameMessageDDDDataMessage>(empty).Data.IsEmpty);

            foreach (var length in new uint[] { 0, 3, 10, 0x80000000, 0xFFFFFFFF })
            {
                BitConverter.TryWriteBytes(written.AsSpan(25), length);

                var reader = new MessageReader(written);

                Assert.IsFalse(GameMessageDDDDataMessage.TryRead(ref reader, out _), $"A length of {length}");
            }
        }

        [TestMethod]
        public void AnItemOfASale_SendsItsAmountIn24Bits_WithItsSign()
        {
            foreach (var amount in new[] { -1, 0, 1, 250, ItemProfile.MinAmount, ItemProfile.MaxAmount })
            {
                var written = Pack(new ItemProfile(amount, 0x80000001));

                Assert.AreEqual(8, written.Length);
                Assert.AreEqual((uint)amount & 0xFFFFFF, BitConverter.ToUInt32(written, 0), $"{amount}");
                Assert.AreEqual(new ItemProfile(amount, 0x80000001), Unpack<ItemProfile>(written), $"{amount}");
            }

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Pack(new ItemProfile(ItemProfile.MaxAmount + 1, 0x80000001)));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Pack(new ItemProfile(ItemProfile.MinAmount - 1, 0x80000001)));
        }

        [TestMethod]
        public void AnItemOfASale_SaysWhetherItsDescriptionFollows()
        {
            var described = (ItemProfile)MessageDefinitions.CreateSample(typeof(ItemProfile));
            var written = Pack(described);

            Assert.IsNotNull(described.Description);
            Assert.AreEqual(0xFF, written[3]);

            var back = Unpack<ItemProfile>(written);

            Assert.AreEqual(described.Amount, back.Amount);
            Assert.IsNotNull(back.Description);
            Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Pack(back)));

            // Without it there is nothing after the object's id
            var plain = Pack(new ItemProfile(described.Amount, described.ObjectId));

            Assert.AreEqual(0, plain[3]);
            Assert.AreEqual(Convert.ToHexString(written.AsSpan(4, 4)), Convert.ToHexString(plain.AsSpan(4, 4)));

            // 1 is for the description of an older layout, and nothing else is known
            foreach (var kind in new byte[] { 1, 2, 0x7F, 0xFE })
            {
                plain[3] = kind;

                Assert.IsTrue(Refused<ItemProfile>(plain), $"{kind}");
            }
        }

        [TestMethod]
        public void AChessMove_SendsTheValuesOfItsKind_AndNoOthers()
        {
            // The kinds by the numbers that the client has for them
            var cases = new (uint Kind, int Size, GameMoveData Expected)[]
            {
                (1, 8, new GameMoveData(ChessMoveType.Pass, 0x50000001, 0, 0, 0, 0, 0)),
                (4, 16, new GameMoveData(ChessMoveType.Grid, 0x50000001, 0, 0, 3, 4, 0)),
                (5, 24, new GameMoveData(ChessMoveType.FromTo, 0x50000001, 1, 2, 3, 4, 0)),
                (6, 12, new GameMoveData(ChessMoveType.SelectedPiece, 0x50000001, 0, 0, 0, 0, 0x80000005)),
            };

            foreach (var (kind, size, expected) in cases)
            {
                var written = Pack(new GameMoveData(expected.Type, 0x50000001, 1, 2, 3, 4, 0x80000005));

                Assert.AreEqual(kind, BitConverter.ToUInt32(written, 0), $"{expected.Type}");
                Assert.AreEqual(size, written.Length, $"{expected.Type}");
                Assert.AreEqual(expected, Unpack<GameMoveData>(written), $"{expected.Type}");
            }
        }

        [TestMethod]
        public void ANewCharacter_EndsWithTheSumOfNineteenFields()
        {
            // Not in the sum: the colours of the clothes, the shades, the slot, the class, the skills, the name and the town
            var appearance = new CharacterAppearance(1, 2, 3, 4, 5, 6, 7, 1000, 8, 2000, 9, 3000, 10, 4000, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6);
            var character = new CharacterGenerationResult(
                (HeritageGroup)11, 12, appearance, 13, 14, 15, 16, 17, 18, 19, 5000, 6000, new[] { SkillAdvancementClass.Trained }, "Name", 7000, true, true);

            var written = Pack(character);

            Assert.AreEqual(190u, BitConverter.ToUInt32(written, written.Length - 4));
            Assert.AreEqual("Name", Unpack<CharacterGenerationResult>(written).Name);

            // The heritage changed, and the sum left as it was
            written[4]++;

            Assert.IsTrue(Refused<CharacterGenerationResult>(written));
        }

        [TestMethod]
        public void ASquelchList_GivesItsAccountsBuckets_OnlyWhenItHasAccounts()
        {
            var nobody = new SquelchInfo(Array.Empty<uint>(), "", false);
            var characters = new[] { new SquelchedCharacter(0x50000001, new SquelchInfo(new uint[] { 1 }, "Ann", false)) };

            // The table of accounts as retail servers sent it: no entries and no buckets
            var written = Pack(new SquelchList(null, characters, nobody));

            Assert.AreEqual(0u, BitConverter.ToUInt32(written, 0));
            Assert.AreEqual((ushort)1, BitConverter.ToUInt16(written, 4));
            Assert.AreEqual((ushort)32, BitConverter.ToUInt16(written, 6));

            // The retail client refuses a table that has entries and no buckets
            written = Pack(new SquelchList(new[] { new SquelchedAccount("account", 1) }, characters, nobody));

            Assert.AreEqual((ushort)1, BitConverter.ToUInt16(written, 0));
            Assert.AreEqual((ushort)32, BitConverter.ToUInt16(written, 2));
            Assert.HasCount(1, Unpack<SquelchList>(written).Accounts);
        }

        /// <summary>
        /// retail: HAR::HAR of the last client (11.6096) makes the table of guests with 128 buckets, where the client of 2013 made 64
        /// </summary>
        [TestMethod]
        public void AHousesGuests_AreSentInATableOfTheLastClientsSize()
        {
            var access = Pack(new HouseAccess(HARBitfield.OpenHouse, 0, new[] { new HouseAccessGuest(0x50000001, false, "Guest") }, null));

            // After the version, the flags and the monarch: one guest in 128 buckets
            Assert.AreEqual("01008000", Convert.ToHexString(access.AsSpan(12, 4)));

            Assert.HasCount(1, Unpack<HouseAccess>(access).Guests);
        }

        [TestMethod]
        public void ATableWithEntries_NeedsBuckets()
        {
            static byte[] Table(HouseGuest[] guests, ushort buckets)
            {
                var writer = new MessageWriter(new byte[64], growable: true);

                try
                {
                    writer.WriteTable(guests, buckets);

                    return writer.WrittenSpan.ToArray();
                }
                finally
                {
                    writer.Dispose();
                }
            }

            Assert.ThrowsExactly<ArgumentException>(() => Table(new[] { new HouseGuest(0x50000001, false) }, 0));

            Assert.AreEqual("00000000", Convert.ToHexString(Table(null, 0)));
            Assert.AreEqual("01004000", Convert.ToHexString(Table(new[] { new HouseGuest(0x50000001, false) }, 64).AsSpan(0, 4)));
        }

        /// <summary>
        /// retail: CM_Qualities::DispatchUI_PrivateUpdateSkillAC, DispatchUI_UpdateSkillAC and DispatchUI_PrivateRemoveInstanceIDEvent
        /// read a byte and then 32-bit values that are not aligned.
        /// </summary>
        [TestMethod]
        public void TheKindsThatOnlyRetailServersSent_HaveTheClientsLayout()
        {
            Assert.AreEqual(
                "07" + "06000000" + "03000000",
                Convert.ToHexString(Write(new GameMessagePrivateUpdateSkillAC(7, Skill.MeleeDefense, SkillAdvancementClass.Specialized))));

            Assert.AreEqual(
                "07" + "01000050" + "06000000" + "02000000",
                Convert.ToHexString(Write(new GameMessagePublicUpdateSkillAC(7, 0x50000001, Skill.MeleeDefense, SkillAdvancementClass.Trained))));

            Assert.AreEqual(
                "07" + "02000000",
                Convert.ToHexString(Write(new GameMessagePrivateRemovePropertyInstanceID(7, PropertyInstanceId.Container))));

            // The restrictions of a house are the same fields as a message of its own, which retail sent, and as an event, which ACE.Server sends
            var restrictions = new HouseRestrictions(1, 0x50000002, new[] { new HouseGuest(0x50000003, true) });

            CollectionAssert.AreEqual(
                Write(new GameEventHouseUpdateRestrictions(7, 0x70000001, restrictions)),
                Write(new GameMessageHouseUpdateRestrictions(7, 0x70000001, restrictions)));
        }

        /// <summary>
        /// retail: CPlayerSystem::RestoreCharacter sends the character and two empty texts, through Proto_UI::SendAdminRestoreCharacter
        /// </summary>
        [TestMethod]
        public void ARestoreRequest_CarriesTwoTexts_ThatAPlayersClientLeavesEmpty()
        {
            Assert.AreEqual("01000050" + "00000000" + "00000000", Convert.ToHexString(Write(new GameMessageCharacterRestore(0x50000001, null, null))));

            var asAdmin = Read<GameMessageCharacterRestore>(Write(new GameMessageCharacterRestore(0x50000001, "Ann", "account")));

            Assert.AreEqual("Ann", asAdmin.Name);
            Assert.AreEqual("account", asAdmin.Account);
        }

        private static byte[] Write<T>(T message) where T : IMessageBody<T>
        {
            var writer = new MessageWriter(new byte[64], growable: true);

            try
            {
                message.Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        private static T Read<T>(byte[] written) where T : IMessageBody<T>
        {
            var reader = new MessageReader(written);

            Assert.IsTrue(T.TryRead(ref reader, out var message), typeof(T).Name);
            Assert.AreEqual(0, reader.Remaining, typeof(T).Name);

            return message;
        }

        private static byte[] Pack<T>(T structure) where T : IMessageStructure<T>
        {
            var writer = new MessageWriter(new byte[64], growable: true);

            try
            {
                structure.Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        private static T Unpack<T>(byte[] written) where T : IMessageStructure<T>
        {
            var reader = new MessageReader(written);
            var structure = T.Read(ref reader);

            Assert.IsFalse(reader.Failed, typeof(T).Name);
            Assert.AreEqual(0, reader.Remaining, typeof(T).Name);

            return structure;
        }

        private static bool Refused<T>(byte[] written) where T : IMessageStructure<T>
        {
            var reader = new MessageReader(written);

            T.Read(ref reader);

            return reader.Failed;
        }
    }
}
