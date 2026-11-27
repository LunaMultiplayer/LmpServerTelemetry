using System.Text.Json;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Writes a snapshot as the JSON document the local dashboard reads.
    ///     Non-finite numbers become null, because JSON cannot represent NaN or infinity.
    /// </summary>
    internal static class MetricSnapshotJson
    {
        public static byte[] Serialize(MetricSnapshot snapshot)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                writer.WriteString("capturedAt", snapshot.CapturedAt);
                writer.WriteStartArray("metrics");
                foreach (var sample in snapshot.Samples)
                    WriteSample(writer, sample);
                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            return stream.ToArray();
        }

        private static void WriteSample(Utf8JsonWriter writer, MetricSample sample)
        {
            writer.WriteStartObject();
            writer.WriteString("name", sample.Name);
            writer.WriteString("kind", KindName(sample.Kind));
            if (sample.Unit != null)
                writer.WriteString("unit", sample.Unit);

            writer.WriteStartObject("tags");
            foreach (var tag in sample.Tags)
                writer.WriteString(tag.Key, tag.Value);
            writer.WriteEndObject();

            if (sample.Kind == MetricKind.Histogram)
            {
                WriteNumber(writer, "sum", sample.Sum);
                writer.WriteNumber("count", sample.Count);
                writer.WriteStartArray("buckets");
                foreach (var bucket in sample.Buckets)
                {
                    writer.WriteStartObject();
                    WriteNumber(writer, "le", bucket.UpperBound);
                    writer.WriteNumber("count", bucket.Count);
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
            }
            else
            {
                WriteNumber(writer, "value", sample.Value);
            }

            writer.WriteEndObject();
        }

        private static void WriteNumber(Utf8JsonWriter writer, string name, double value)
        {
            if (double.IsFinite(value))
                writer.WriteNumber(name, value);
            else
                writer.WriteNull(name);
        }

        private static string KindName(MetricKind kind) => kind switch
        {
            MetricKind.Sum => "sum",
            MetricKind.Gauge => "gauge",
            _ => "histogram"
        };
    }
}
