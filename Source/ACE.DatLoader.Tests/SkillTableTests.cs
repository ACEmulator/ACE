using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader.Entity;
using ACE.DatLoader.FileTypes;
using ACE.Entity.Enum;

namespace ACE.DatLoader.Tests
{
    [TestClass]
    public class SkillTableTests
    {
        /// <summary>
        /// The dat files of the end of retail have no retired skills. Older and changed ones still do.
        /// </summary>
        [TestMethod]
        public void AddRetiredSkills_KeepsASkillTheDatStillHas()
        {
            var table = new SkillTable();
            var own = new SkillBase();

            table.SkillBaseHash.Add((uint)Skill.Axe, own);

            table.AddRetiredSkills();

            Assert.AreSame(own, table.SkillBaseHash[(uint)Skill.Axe]);
            Assert.AreEqual(10, table.SkillBaseHash.Count);
            Assert.IsNotNull(table.SkillBaseHash[(uint)Skill.UnarmedCombat]);
        }
    }
}
