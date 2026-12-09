using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Field làm mẫu số, ngưỡng, chỉ số mảng phải có trong Validate (code-style, L-016); Reset xoá Affinity (D-005).
    public class IconicConfigTests
    {
        private static void ExpectError(string prefix, System.Action<SerializedObject> break_)
        {
            var config = IconicTestData.Config(IconicTestData.Def("a"));
            Assert.IsEmpty(config.Validate(), "baseline is valid");
            TestData.Edit(config, break_);
            Assert.IsTrue(config.Validate().Exists(e => e.StartsWith(prefix)), $"expected an error starting with {prefix}: {string.Join("; ", config.Validate())}");
        }

        [Test]
        public void Defaults_AreValid_AndMatchTheSpecTable()
        {
            var config = IconicTestData.Config(IconicTestData.Def("a"));
            Assert.IsEmpty(config.Validate());
            CollectionAssert.AreEqual(new[] { 0, 30, 80, 160, 280 }, config.AffinityThresholds);
            CollectionAssert.AreEqual(new[] { 1f, 1.2f, 1.5f, 2f, 2.5f }, config.AffinityMultipliers);
            Assert.AreEqual((10, 8), (config.WinPoints, config.LosePoints));
            Assert.AreEqual((0.08f, 300f, 300f), (config.SpawnChance, config.MinSpawnSeconds, config.WaitSeconds));
            Assert.AreEqual(4, config.MaxLevel);
        }

        [Test]
        public void Validate_CatchesBrokenFields()
        {
            ExpectError("AffinityThresholds", so => so.FindProperty("_affinityThresholds").GetArrayElementAtIndex(2).intValue = 20);
            ExpectError("AffinityMultipliers", so => so.FindProperty("_affinityMultipliers").arraySize = 3);
            ExpectError("SpawnChance", so => so.FindProperty("_spawnChance").floatValue = 1.5f);
            ExpectError("SpawnCheckSeconds", so => so.FindProperty("_spawnCheckSeconds").floatValue = 0f);
            ExpectError("WaitSeconds", so => so.FindProperty("_waitSeconds").floatValue = 0f);
            ExpectError("EventMaxSeconds", so => so.FindProperty("_eventMaxSeconds").floatValue = 100f);
            ExpectError("PatienceFactor", so => so.FindProperty("_patienceFactor").floatValue = 1.5f);
            ExpectError("ArrivalFactor", so => so.FindProperty("_arrivalFactor").floatValue = 0.5f);
            ExpectError("MemoryPairs", so => so.FindProperty("_memoryPairs").intValue = 7);
            ExpectError("MemoryTimeSeconds", so => so.FindProperty("_memoryTimeSeconds").floatValue = 0f);
            ExpectError("Events", so => so.FindProperty("_events").arraySize = 0);
        }

        [Test]
        public void Validate_RejectsDuplicateOrEmptyCustomerIds()
        {
            var config = IconicTestData.Config(IconicTestData.Def("a"), IconicTestData.Def("a"));
            Assert.IsTrue(config.Validate().Exists(e => e.StartsWith("Customers[1].Id")));
            config = IconicTestData.Config(IconicTestData.Def(""));
            Assert.IsTrue(config.Validate().Exists(e => e.StartsWith("Customers[0].Id")));
        }

        [Test]
        public void Save_AffinityStartsEmpty()
        {
            Assert.AreEqual(0, new PlayerSave().Affinity.Count);
        }
    }
}
