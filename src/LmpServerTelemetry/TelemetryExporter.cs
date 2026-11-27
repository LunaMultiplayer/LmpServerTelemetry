using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Connects the server's meter and activity source to OTLP/HTTP exporters.
    ///     Endpoint and headers come from the standard OTEL_EXPORTER_OTLP_* environment variables.
    ///     Disposing flushes pending metrics and spans before the server exits.
    /// </summary>
    internal sealed class TelemetryExporter : IDisposable
    {
        /// <summary>
        ///     How often the local dashboard snapshot is refreshed. Separate from the OTLP interval so the page stays current.
        /// </summary>
        private const int LocalRefreshMilliseconds = 5000;

        private readonly MeterProvider _meterProvider;
        private readonly TracerProvider _tracerProvider;

        public TelemetryExporter(string serverName, LocalSnapshotExporter? localSnapshot = null)
        {
            Action<ResourceBuilder> configureResource = resource => resource
                .AddService(TelemetryNames.ServiceName)
                .AddAttributes(new Dictionary<string, object> { ["lmp.server.name"] = serverName });

            var meterBuilder = Sdk.CreateMeterProviderBuilder()
                .ConfigureResource(configureResource)
                .AddMeter(TelemetryNames.MeterName)
                .AddRuntimeInstrumentation()
                .AddProcessInstrumentation();

            if (localSnapshot != null)
                meterBuilder.AddReader(new PeriodicExportingMetricReader(localSnapshot, LocalRefreshMilliseconds));

            _meterProvider = meterBuilder
                .AddOtlpExporter((exporterOptions, _) => exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf)
                .Build();

            _tracerProvider = Sdk.CreateTracerProviderBuilder()
                .ConfigureResource(configureResource)
                .AddSource(TelemetryNames.ActivitySourceName)
                .AddOtlpExporter(exporterOptions => exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf)
                .Build();
        }

        public void Dispose()
        {
            _tracerProvider.Dispose();
            _meterProvider.Dispose();
        }
    }
}
