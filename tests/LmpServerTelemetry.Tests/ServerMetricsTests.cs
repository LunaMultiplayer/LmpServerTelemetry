using System.Diagnostics.Metrics;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class ServerMetricsTests
    {
        private Meter _meter = null!;
        private MeasurementCollector _collector = null!;
        private ServerMetrics _metrics = null!;

        [TestInitialize]
        public void Setup()
        {
            _meter = new Meter("LmpServerTelemetry.Tests." + Guid.NewGuid());
            _collector = new MeasurementCollector(_meter);
            _metrics = new ServerMetrics(_meter);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _collector.Dispose();
            _meter.Dispose();
        }

        [TestMethod]
        public void Connect_CountsOneConnection()
        {
            _metrics.RecordClientConnect();

            var measurements = _collector.For("lmp.client.connects");
            Assert.AreEqual(1, measurements.Count);
            Assert.AreEqual(1, measurements[0].Value);
        }

        [TestMethod]
        public void Authenticated_CountsOneAuthentication()
        {
            _metrics.RecordClientAuthenticated();

            Assert.AreEqual(1, _collector.For("lmp.client.authentications").Count);
        }

        [TestMethod]
        public void Disconnect_CountsOneDisconnectAndRecordsSessionLengthInSeconds()
        {
            _metrics.RecordClientDisconnect(TimeSpan.FromMinutes(90));

            Assert.AreEqual(1, _collector.For("lmp.client.disconnects").Count);

            var durations = _collector.For("lmp.session.duration");
            Assert.AreEqual(1, durations.Count);
            Assert.AreEqual(5400, durations[0].Value);
        }

        [TestMethod]
        public void SessionDuration_IsPublishedInSeconds()
        {
            var histogram = _collector.Instruments.Single(instrument => instrument.Name == "lmp.session.duration");

            Assert.AreEqual("s", histogram.Unit);
        }

        [TestMethod]
        public void ReceivedMessages_AreTaggedWithTheirType()
        {
            _metrics.RecordMessageReceived("VesselProto");
            _metrics.RecordMessageReceived("ChatMsg");

            var measurements = _collector.For("lmp.messages.received");
            Assert.AreEqual(2, measurements.Count);
            CollectionAssert.AreEquivalent(
                new[] { "VesselProto", "ChatMsg" },
                measurements.Select(measurement => (string)measurement.Tags["lmp.message.type"]!).ToArray());
        }

        [TestMethod]
        public void SentMessages_AreTaggedWithTheirType()
        {
            _metrics.RecordMessageSent("WarpSubspace");

            var measurements = _collector.For("lmp.messages.sent");
            Assert.AreEqual(1, measurements.Count);
            Assert.AreEqual("WarpSubspace", measurements[0].Tags["lmp.message.type"]);
        }

        [TestMethod]
        public void ReceivedAndSentMessages_AreCountedSeparately()
        {
            _metrics.RecordMessageReceived("VesselProto");

            Assert.AreEqual(1, _collector.For("lmp.messages.received").Count);
            Assert.AreEqual(0, _collector.For("lmp.messages.sent").Count);
        }
    }
}
