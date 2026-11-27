using System.Text.Json;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class MetricSnapshotJsonTests
    {
        private static readonly IReadOnlyDictionary<string, string> NoTags = new Dictionary<string, string>();

        [TestMethod]
        public void Sum_GaugeAndHistogram_AreWrittenWithTheirFields()
        {
            var snapshot = new MetricSnapshot(
                new DateTimeOffset(2026, 11, 27, 0, 0, 0, TimeSpan.Zero),
                new List<MetricSample>
                {
                    new("lmp.messages.received", MetricKind.Sum, "{message}",
                        new Dictionary<string, string> { ["lmp.message.type"] = "Ping" }, 10, 0, 0, Array.Empty<HistogramBucketSample>()),
                    new("lmp.players.online", MetricKind.Gauge, null, NoTags, 2, 0, 0, Array.Empty<HistogramBucketSample>()),
                    new("lmp.session.duration", MetricKind.Histogram, "s", NoTags, 0, 4.5, 3,
                        new[] { new HistogramBucketSample(1, 2), new HistogramBucketSample(double.PositiveInfinity, 1) })
                });

            using var document = JsonDocument.Parse(MetricSnapshotJson.Serialize(snapshot));
            var metrics = document.RootElement.GetProperty("metrics");

            var sum = metrics[0];
            Assert.AreEqual("sum", sum.GetProperty("kind").GetString());
            Assert.AreEqual("{message}", sum.GetProperty("unit").GetString());
            Assert.AreEqual("Ping", sum.GetProperty("tags").GetProperty("lmp.message.type").GetString());
            Assert.AreEqual(10, sum.GetProperty("value").GetDouble());

            var gauge = metrics[1];
            Assert.AreEqual("gauge", gauge.GetProperty("kind").GetString());
            Assert.IsFalse(gauge.TryGetProperty("unit", out _));

            var histogram = metrics[2];
            Assert.AreEqual("histogram", histogram.GetProperty("kind").GetString());
            Assert.AreEqual(4.5, histogram.GetProperty("sum").GetDouble());
            Assert.AreEqual(3, histogram.GetProperty("count").GetInt64());
            Assert.AreEqual(2, histogram.GetProperty("buckets")[0].GetProperty("count").GetInt64());
        }

        [TestMethod]
        public void InfiniteBound_And_NonFiniteValues_AreWrittenAsNull()
        {
            var snapshot = new MetricSnapshot(
                DateTimeOffset.UtcNow,
                new List<MetricSample>
                {
                    new("test.nan", MetricKind.Gauge, null, NoTags, double.NaN, 0, 0, Array.Empty<HistogramBucketSample>()),
                    new("test.histogram", MetricKind.Histogram, null, NoTags, 0, 0, 1,
                        new[] { new HistogramBucketSample(double.PositiveInfinity, 1) })
                });

            using var document = JsonDocument.Parse(MetricSnapshotJson.Serialize(snapshot));
            var metrics = document.RootElement.GetProperty("metrics");

            Assert.AreEqual(JsonValueKind.Null, metrics[0].GetProperty("value").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, metrics[1].GetProperty("buckets")[0].GetProperty("le").ValueKind);
        }

        [TestMethod]
        public void TagValues_WithQuotesAndNewlines_StayValidJson()
        {
            var snapshot = new MetricSnapshot(
                DateTimeOffset.UtcNow,
                new List<MetricSample>
                {
                    new("lmp.players.by_version", MetricKind.Gauge, null,
                        new Dictionary<string, string> { ["lmp.version"] = "0.\"30\"\n0" }, 1, 0, 0, Array.Empty<HistogramBucketSample>())
                });

            using var document = JsonDocument.Parse(MetricSnapshotJson.Serialize(snapshot));

            Assert.AreEqual("0.\"30\"\n0", document.RootElement.GetProperty("metrics")[0].GetProperty("tags").GetProperty("lmp.version").GetString());
        }

        [TestMethod]
        public void EmptySnapshot_IsValidJsonWithNoMetrics()
        {
            using var document = JsonDocument.Parse(MetricSnapshotJson.Serialize(MetricSnapshot.Empty));

            Assert.AreEqual(0, document.RootElement.GetProperty("metrics").GetArrayLength());
        }
    }
}
