namespace LmpServerTelemetry
{
    /// <summary>
    ///     One series of a metric as it was at the last collection.
    ///     Sums and gauges use Value. Histograms use Sum, Count and Buckets, and Value is unused.
    /// </summary>
    internal sealed record MetricSample(
        string Name,
        MetricKind Kind,
        string? Unit,
        IReadOnlyDictionary<string, string> Tags,
        double Value,
        double Sum,
        long Count,
        IReadOnlyList<HistogramBucketSample> Buckets);

    /// <summary>
    ///     Count of measurements in one histogram bucket, not cumulative.
    ///     The last bucket has an infinite upper bound.
    /// </summary>
    internal sealed record HistogramBucketSample(double UpperBound, long Count);

    /// <summary>
    ///     Sum is a monotonic total that the reader turns into rates.
    ///     Gauge is an instantaneous value. Histogram is bucketed measurements.
    /// </summary>
    internal enum MetricKind
    {
        Sum,
        Gauge,
        Histogram
    }
}
