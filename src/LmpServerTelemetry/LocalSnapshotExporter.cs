using System.Globalization;
using OpenTelemetry;
using OpenTelemetry.Metrics;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Keeps the most recent collection in memory for the local dashboard.
    ///     It is attached to the same meter provider as the OTLP exporter, so both see identical values.
    ///     Reads never block exports: the snapshot is swapped atomically.
    /// </summary>
    internal sealed class LocalSnapshotExporter : BaseExporter<Metric>
    {
        private MetricSnapshot _latest = MetricSnapshot.Empty;

        public MetricSnapshot Latest => Volatile.Read(ref _latest);

        public override ExportResult Export(in Batch<Metric> batch)
        {
            var samples = new List<MetricSample>();
            foreach (var metric in batch)
                AddSamples(metric, samples);

            Volatile.Write(ref _latest, new MetricSnapshot(DateTimeOffset.UtcNow, samples));
            return ExportResult.Success;
        }

        private static void AddSamples(Metric metric, List<MetricSample> samples)
        {
            foreach (var point in metric.GetMetricPoints())
            {
                var tags = ToTags(point.Tags);
                switch (metric.MetricType)
                {
                    case MetricType.LongSum:
                        samples.Add(Scalar(metric, MetricKind.Sum, tags, point.GetSumLong()));
                        break;
                    case MetricType.DoubleSum:
                        samples.Add(Scalar(metric, MetricKind.Sum, tags, point.GetSumDouble()));
                        break;
                    case MetricType.LongGauge:
                        samples.Add(Scalar(metric, MetricKind.Gauge, tags, point.GetGaugeLastValueLong()));
                        break;
                    case MetricType.DoubleGauge:
                        samples.Add(Scalar(metric, MetricKind.Gauge, tags, point.GetGaugeLastValueDouble()));
                        break;
                    case MetricType.LongSumNonMonotonic:
                        samples.Add(Scalar(metric, MetricKind.Gauge, tags, point.GetSumLong()));
                        break;
                    case MetricType.DoubleSumNonMonotonic:
                        samples.Add(Scalar(metric, MetricKind.Gauge, tags, point.GetSumDouble()));
                        break;
                    case MetricType.Histogram:
                        samples.Add(Histogram(metric, tags, point));
                        break;
                }
            }
        }

        private static MetricSample Scalar(Metric metric, MetricKind kind, IReadOnlyDictionary<string, string> tags, double value) =>
            new(metric.Name, kind, metric.Unit, tags, value, 0, 0, Array.Empty<HistogramBucketSample>());

        private static MetricSample Histogram(Metric metric, IReadOnlyDictionary<string, string> tags, MetricPoint point)
        {
            var buckets = new List<HistogramBucketSample>();
            foreach (var bucket in point.GetHistogramBuckets())
                buckets.Add(new HistogramBucketSample(bucket.ExplicitBound, bucket.BucketCount));

            return new MetricSample(metric.Name, MetricKind.Histogram, metric.Unit, tags, 0, point.GetHistogramSum(), point.GetHistogramCount(), buckets);
        }

        private static IReadOnlyDictionary<string, string> ToTags(ReadOnlyTagCollection tags)
        {
            var result = new Dictionary<string, string>();
            foreach (var tag in tags)
                result[tag.Key] = Convert.ToString(tag.Value, CultureInfo.InvariantCulture) ?? string.Empty;
            return result;
        }
    }
}
