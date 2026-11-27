namespace LmpServerTelemetry
{
    /// <summary>
    ///     Every series from one collection, with the time it was taken.
    ///     Instances are immutable, so the HTTP thread can read one while the reader builds the next.
    /// </summary>
    internal sealed record MetricSnapshot(DateTimeOffset CapturedAt, IReadOnlyList<MetricSample> Samples)
    {
        public static MetricSnapshot Empty { get; } = new MetricSnapshot(DateTimeOffset.MinValue, Array.Empty<MetricSample>());
    }
}
