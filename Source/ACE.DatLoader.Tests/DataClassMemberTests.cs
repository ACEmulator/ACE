using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.DatLoader.Tests
{
    /// <summary>
    /// The data classes are every class that unpacks itself from a dat file.
    /// A consumer that creates or edits content needs each of their values as a public get/set property.
    /// These tests need no dat files.
    /// </summary>
    [TestClass]
    public class DataClassMemberTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // Caches of values that are computed from the data. They are not in the file.
        private static readonly HashSet<string> NotData = new HashSet<string> { "SpellBase.spellWords" };

        private static IEnumerable<Type> DataClasses()
        {
            return typeof(IUnpackable).Assembly.GetTypes().Where(t => t.IsClass && typeof(IUnpackable).IsAssignableFrom(t));
        }

        [TestMethod]
        public void DataClasses_AreFound()
        {
            Assert.IsTrue(DataClasses().Count() > 150, "The data classes were not found.");
        }

        /// <summary>
        /// A consumer that writes a dat file needs every data class to pack itself.
        /// </summary>
        [TestMethod]
        public void DataClasses_ArePackable()
        {
            var found = DataClasses().Where(t => !typeof(IPackable).IsAssignableFrom(t)).Select(t => t.Name).ToList();

            Assert.AreEqual(0, found.Count, "Give these a Pack method (IPackable): " + string.Join(", ", found));
        }

        [TestMethod]
        public void DataClasses_HaveNoFieldsOutsideProperties()
        {
            var found = new List<string>();

            foreach (var type in DataClasses())
            {
                foreach (var field in type.GetFields(Instance))
                {
                    if (field.Name.EndsWith(">k__BackingField") || NotData.Contains(type.Name + "." + field.Name))
                        continue;

                    found.Add(type.Name + "." + field.Name);
                }
            }

            Assert.AreEqual(0, found.Count, "Make these public get/set properties: " + string.Join(", ", found));
        }

        [TestMethod]
        public void DataClasses_StoredPropertiesArePublicGetSet()
        {
            var found = new List<string>();

            foreach (var type in DataClasses())
            {
                foreach (var field in type.GetFields(Instance))
                {
                    if (!field.Name.EndsWith(">k__BackingField"))
                        continue;

                    var name = field.Name.Substring(1, field.Name.IndexOf('>') - 1);
                    var property = type.GetProperty(name, Instance);

                    if (property.GetMethod == null || !property.GetMethod.IsPublic || property.SetMethod == null || !property.SetMethod.IsPublic)
                        found.Add(type.Name + "." + name);
                }
            }

            Assert.AreEqual(0, found.Count, "Give these a public getter and a public setter: " + string.Join(", ", found));
        }
    }
}
