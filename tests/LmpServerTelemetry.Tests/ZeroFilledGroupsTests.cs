using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class ZeroFilledGroupsTests
    {
        private static Measurement<int> Group(string name, int value) =>
            new Measurement<int>(value, new TagList { { "group", name } });

        private static string Name(Measurement<int> measurement) =>
            (string)measurement.Tags.ToArray().Single().Value!;

        [TestMethod]
        public void Apply_WithNoHistory_ReturnsTheCurrentGroupsUnchanged()
        {
            var result = new ZeroFilledGroups().Apply(new List<Measurement<int>> { Group("a", 2) });

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(2, result[0].Value);
        }

        [TestMethod]
        public void Apply_AfterAGroupEmptiesOut_ReportsItAsZero()
        {
            var groups = new ZeroFilledGroups();
            groups.Apply(new List<Measurement<int>> { Group("a", 1), Group("b", 3) });

            var result = groups.Apply(new List<Measurement<int>> { Group("b", 2) });

            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(2, result.Single(m => Name(m) == "b").Value);
            Assert.AreEqual(0, result.Single(m => Name(m) == "a").Value);
        }

        [TestMethod]
        public void Apply_WithNoPlayersAtAll_ReportsEveryRememberedGroupAsZero()
        {
            var groups = new ZeroFilledGroups();
            groups.Apply(new List<Measurement<int>> { Group("a", 1), Group("b", 1) });

            var result = groups.Apply(new List<Measurement<int>>());

            Assert.AreEqual(2, result.Count);
            Assert.IsTrue(result.All(m => m.Value == 0));
        }

        [TestMethod]
        public void Apply_WhenAGroupReturns_ReportsItsRealValueOnce()
        {
            var groups = new ZeroFilledGroups();
            groups.Apply(new List<Measurement<int>> { Group("a", 1) });
            groups.Apply(new List<Measurement<int>>());

            var result = groups.Apply(new List<Measurement<int>> { Group("a", 4) });

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(4, result[0].Value);
        }

        [TestMethod]
        public void Apply_RemembersOnlyTheNewestGroupsUpToTheLimit()
        {
            var groups = new ZeroFilledGroups(2);
            groups.Apply(new List<Measurement<int>> { Group("a", 1) });
            groups.Apply(new List<Measurement<int>> { Group("b", 1) });
            groups.Apply(new List<Measurement<int>> { Group("c", 1) });

            var result = groups.Apply(new List<Measurement<int>>());

            CollectionAssert.AreEquivalent(new[] { "b", "c" }, result.Select(Name).ToArray());
        }

        [TestMethod]
        public void Constructor_WithANonPositiveLimit_Throws()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ZeroFilledGroups(0));
        }
    }
}
