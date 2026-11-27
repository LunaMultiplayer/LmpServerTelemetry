namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class SubspaceStatisticsTests
    {
        [TestMethod]
        public void NoSubspaces_ReportZero()
        {
            Assert.AreEqual(0, SubspaceStatistics.FurthestAhead(Array.Empty<double>()));
            Assert.AreEqual(0, SubspaceStatistics.Spread(Array.Empty<double>()));
        }

        [TestMethod]
        public void SingleSubspace_HasNoSpread()
        {
            var offsets = new[] { 131.5 };

            Assert.AreEqual(131.5, SubspaceStatistics.FurthestAhead(offsets));
            Assert.AreEqual(0, SubspaceStatistics.Spread(offsets));
        }

        [TestMethod]
        public void FurthestAhead_IsTheLargestOffset()
        {
            Assert.AreEqual(900, SubspaceStatistics.FurthestAhead(new[] { 0.0, 900.0, 120.0 }));
        }

        [TestMethod]
        public void Spread_IsTheGapBetweenLargestAndSmallestOffset()
        {
            Assert.AreEqual(780, SubspaceStatistics.Spread(new[] { 120.0, 900.0, 300.0 }));
        }
    }
}
