using System.Diagnostics.Metrics;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class PlayerBreakdownTests
    {
        private static string Tag(Measurement<int> measurement, string key) =>
            (string)measurement.Tags.ToArray().Single(tag => tag.Key == key).Value!;

        [TestMethod]
        public void ByVersion_WithNoPlayers_IsEmpty()
        {
            Assert.AreEqual(0, PlayerBreakdown.ByVersion(Array.Empty<PlayerSnapshot>()).Count);
        }

        [TestMethod]
        public void ByVersion_CountsPlayersOnTheSameVersionTogether()
        {
            var players = new[]
            {
                new PlayerSnapshot("0.30.0", "1.12.5", 0),
                new PlayerSnapshot("0.30.0", "1.12.5", 0),
            };

            var result = PlayerBreakdown.ByVersion(players);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(2, result[0].Value);
            Assert.AreEqual("0.30.0", Tag(result[0], PlayerBreakdown.LmpVersionTag));
            Assert.AreEqual("1.12.5", Tag(result[0], PlayerBreakdown.KspVersionTag));
        }

        [TestMethod]
        public void ByVersion_SeparatesDifferentLmpOrKspVersions()
        {
            var players = new[]
            {
                new PlayerSnapshot("0.30.0", "1.12.5", 0),
                new PlayerSnapshot("0.29.0", "1.12.5", 0),
                new PlayerSnapshot("0.30.0", "1.11.2", 0),
            };

            var result = PlayerBreakdown.ByVersion(players);

            Assert.AreEqual(3, result.Count);
            Assert.IsTrue(result.All(measurement => measurement.Value == 1));
        }

        [TestMethod]
        public void ByVersion_ReportsMissingVersionsAsUnknown()
        {
            var result = PlayerBreakdown.ByVersion(new[] { new PlayerSnapshot(null, null, 0) });

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(PlayerBreakdown.UnknownVersion, Tag(result[0], PlayerBreakdown.LmpVersionTag));
            Assert.AreEqual(PlayerBreakdown.UnknownVersion, Tag(result[0], PlayerBreakdown.KspVersionTag));
        }

        [TestMethod]
        public void BySubspace_CountsPlayersPerSubspace()
        {
            var players = new[]
            {
                new PlayerSnapshot("0.30.0", "1.12.5", 0),
                new PlayerSnapshot("0.30.0", "1.12.5", 0),
                new PlayerSnapshot("0.30.0", "1.12.5", 3),
            };

            var result = PlayerBreakdown.BySubspace(players).OrderBy(measurement => Tag(measurement, PlayerBreakdown.SubspaceTag)).ToList();

            Assert.AreEqual(2, result.Count);
            Assert.AreEqual("0", Tag(result[0], PlayerBreakdown.SubspaceTag));
            Assert.AreEqual(2, result[0].Value);
            Assert.AreEqual("3", Tag(result[1], PlayerBreakdown.SubspaceTag));
            Assert.AreEqual(1, result[1].Value);
        }

        [TestMethod]
        public void BySubspace_SkipsPlayersWithoutASubspace()
        {
            var players = new[]
            {
                new PlayerSnapshot("0.30.0", "1.12.5", PlayerBreakdown.UnassignedSubspace),
                new PlayerSnapshot("0.30.0", "1.12.5", 1),
            };

            var result = PlayerBreakdown.BySubspace(players);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("1", Tag(result[0], PlayerBreakdown.SubspaceTag));
        }
    }
}
