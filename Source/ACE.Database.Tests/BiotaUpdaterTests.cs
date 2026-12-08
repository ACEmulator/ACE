using System;
using System.Linq;

using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Database.Adapter;
using ACE.Database.Models.Shard;

namespace ACE.Database.Tests
{
    /// <summary>
    /// These need no database. The context only tracks, and what it would write is read from its entries.
    /// </summary>
    [TestClass]
    public class BiotaUpdaterTests
    {
        private const uint CharacterId = 0x50000001;

        private static ShardDbContext CreateTrackingContext()
        {
            var options = new DbContextOptionsBuilder<ShardDbContext>()
                .UseMySql("server=127.0.0.1;database=never_opened", new MySqlServerVersion(new Version(8, 0, 36)))
                .Options;

            return new ShardDbContext(options);
        }

        private static Biota CreateDatabaseBiotaWithTwoSpells()
        {
            var biota = new Biota { Id = CharacterId };

            biota.BiotaPropertiesSpellBook.Add(new BiotaPropertiesSpellBook { ObjectId = CharacterId, Spell = 1, Probability = 2.0f });
            biota.BiotaPropertiesSpellBook.Add(new BiotaPropertiesSpellBook { ObjectId = CharacterId, Spell = 2, Probability = 2.0f });

            return biota;
        }

        [TestMethod]
        public void SpellBookNotLoaded_KeepsTheSpellRows()
        {
            var databaseBiota = CreateDatabaseBiotaWithTwoSpells();

            using (var context = CreateTrackingContext())
            {
                context.Biota.Attach(databaseBiota);

                // An offline character's biota, as ShardDatabase.GetAllPlayerBiotasInParallel gives it
                var biota = new ACE.Entity.Models.Biota { Id = CharacterId, SpellBookNotLoaded = true };

                BiotaUpdater.UpdateDatabaseBiota(context, biota, databaseBiota);
                context.ChangeTracker.DetectChanges();

                var spells = context.ChangeTracker.Entries<BiotaPropertiesSpellBook>().ToList();

                Assert.AreEqual(2, spells.Count);
                Assert.IsTrue(spells.All(r => r.State == EntityState.Unchanged));
            }
        }

        [TestMethod]
        public void SpellBookLoadedAndEmpty_DeletesTheSpellRows()
        {
            var databaseBiota = CreateDatabaseBiotaWithTwoSpells();

            using (var context = CreateTrackingContext())
            {
                context.Biota.Attach(databaseBiota);

                // A character that has forgotten every spell
                var biota = new ACE.Entity.Models.Biota { Id = CharacterId };

                BiotaUpdater.UpdateDatabaseBiota(context, biota, databaseBiota);
                context.ChangeTracker.DetectChanges();

                var spells = context.ChangeTracker.Entries<BiotaPropertiesSpellBook>().ToList();

                Assert.AreEqual(2, spells.Count);
                Assert.IsTrue(spells.All(r => r.State == EntityState.Deleted));
            }
        }
    }
}
