namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class RetiredTrafficTests
    {
        [TestMethod]
        public void StartsAtZero()
        {
            var traffic = new RetiredTraffic();

            Assert.AreEqual(0, traffic.SentBytes);
            Assert.AreEqual(0, traffic.ReceivedBytes);
        }

        [TestMethod]
        public void Add_AccumulatesSentAndReceivedSeparately()
        {
            var traffic = new RetiredTraffic();

            traffic.Add(100, 40);
            traffic.Add(50, 10);

            Assert.AreEqual(150, traffic.SentBytes);
            Assert.AreEqual(50, traffic.ReceivedBytes);
        }

        [TestMethod]
        public void Add_HandlesTotalsBeyondInt32()
        {
            var traffic = new RetiredTraffic();

            traffic.Add(3_000_000_000L, 4_000_000_000L);
            traffic.Add(3_000_000_000L, 4_000_000_000L);

            Assert.AreEqual(6_000_000_000L, traffic.SentBytes);
            Assert.AreEqual(8_000_000_000L, traffic.ReceivedBytes);
        }

        [TestMethod]
        public void ConcurrentAdds_AreNotLost()
        {
            var traffic = new RetiredTraffic();

            Parallel.For(0, 10_000, _ => traffic.Add(2, 3));

            Assert.AreEqual(20_000, traffic.SentBytes);
            Assert.AreEqual(30_000, traffic.ReceivedBytes);
        }
    }
}
