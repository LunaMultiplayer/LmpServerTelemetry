using System.Diagnostics.Metrics;
using OpenTelemetry;
using OpenTelemetry.Metrics;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class LocalSnapshotExporterTests
    {
        [TestMethod]
        public void Counter_IsExportedAsSumWithItsTags()
        {
            var meterName = "LocalSnapshot.Counter." + Guid.NewGuid();
            var exporter = new LocalSnapshotExporter();
            using var provider = BuildProvider(meterName, exporter);
            using var meter = new Meter(meterName);
            var counter = meter.CreateCounter<long>("test.connects");

            counter.Add(3, new KeyValuePair<string, object?>("lmp.message.type", "Ping"));
            provider.ForceFlush();

            var sample = Single(exporter, "test.connects");
            Assert.AreEqual(MetricKind.Sum, sample.Kind);
            Assert.AreEqual(3, sample.Value);
            Assert.AreEqual("Ping", sample.Tags["lmp.message.type"]);
        }

        [TestMethod]
        public void ObservableGauge_IsExportedAsGaugeWithItsLatestValue()
        {
            var meterName = "LocalSnapshot.Gauge." + Guid.NewGuid();
            var exporter = new LocalSnapshotExporter();
            using var provider = BuildProvider(meterName, exporter);
            using var meter = new Meter(meterName);
            meter.CreateObservableGauge("test.level", () => 7.5);

            provider.ForceFlush();

            var sample = Single(exporter, "test.level");
            Assert.AreEqual(MetricKind.Gauge, sample.Kind);
            Assert.AreEqual(7.5, sample.Value);
        }

        [TestMethod]
        public void UpDownCounter_IsExportedAsGaugeBecauseItGoesDown()
        {
            var meterName = "LocalSnapshot.UpDown." + Guid.NewGuid();
            var exporter = new LocalSnapshotExporter();
            using var provider = BuildProvider(meterName, exporter);
            using var meter = new Meter(meterName);
            var queue = meter.CreateUpDownCounter<long>("test.queue");

            queue.Add(5);
            queue.Add(-2);
            provider.ForceFlush();

            var sample = Single(exporter, "test.queue");
            Assert.AreEqual(MetricKind.Gauge, sample.Kind);
            Assert.AreEqual(3, sample.Value);
        }

        [TestMethod]
        public void Histogram_CarriesCountSumAndBuckets()
        {
            var meterName = "LocalSnapshot.Histogram." + Guid.NewGuid();
            var exporter = new LocalSnapshotExporter();
            using var provider = BuildProvider(meterName, exporter);
            using var meter = new Meter(meterName);
            var duration = meter.CreateHistogram<double>("test.duration", unit: "s");

            duration.Record(0.5);
            duration.Record(2.0);
            provider.ForceFlush();

            var sample = Single(exporter, "test.duration");
            Assert.AreEqual(MetricKind.Histogram, sample.Kind);
            Assert.AreEqual(2, sample.Count);
            Assert.AreEqual(2.5, sample.Sum, 0.0001);
            Assert.AreEqual(2, sample.Buckets.Sum(bucket => bucket.Count));
            Assert.IsTrue(double.IsPositiveInfinity(sample.Buckets[^1].UpperBound));
        }

        [TestMethod]
        public void Snapshot_IsTimestampedAfterAnExport()
        {
            var meterName = "LocalSnapshot.Time." + Guid.NewGuid();
            var exporter = new LocalSnapshotExporter();
            using var provider = BuildProvider(meterName, exporter);
            using var meter = new Meter(meterName);
            meter.CreateObservableGauge("test.level", () => 1.0);
            var before = DateTimeOffset.UtcNow;

            provider.ForceFlush();

            Assert.IsTrue(exporter.Latest.CapturedAt >= before.AddSeconds(-1));
        }

        [TestMethod]
        public void BeforeAnyExport_SnapshotIsEmpty()
        {
            var exporter = new LocalSnapshotExporter();

            Assert.AreEqual(0, exporter.Latest.Samples.Count);
        }

        private static MeterProvider BuildProvider(string meterName, LocalSnapshotExporter exporter)
        {
            return Sdk.CreateMeterProviderBuilder()
                .AddMeter(meterName)
                .AddReader(new PeriodicExportingMetricReader(exporter, 60000))
                .Build();
        }

        private static MetricSample Single(LocalSnapshotExporter exporter, string name)
        {
            return exporter.Latest.Samples.Single(sample => sample.Name == name);
        }
    }
}
