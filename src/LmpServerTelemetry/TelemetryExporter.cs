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
        private readonly MeterProvider _meterProvider;
        private readonly TracerProvider _tracerProvider;

        public TelemetryExporter(string serverName)
        {
            Action<ResourceBuilder> configureResource = resource => resource
                .AddService(TelemetryNames.ServiceName)
                .AddAttributes(new Dictionary<string, object> { ["lmp.server.name"] = serverName });

            _meterProvider = Sdk.CreateMeterProviderBuilder()
                .ConfigureResource(configureResource)
                .AddMeter(TelemetryNames.MeterName)
                .AddRuntimeInstrumentation()
                .AddProcessInstrumentation()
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
