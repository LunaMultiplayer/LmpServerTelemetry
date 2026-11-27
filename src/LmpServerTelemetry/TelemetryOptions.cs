namespace LmpServerTelemetry
{
    /// <summary>
    ///     Plugin settings read from environment variables when the plugin loads.
    ///     Environment variables keep secrets and per-host choices out of the server's settings files.
    ///     Exporter endpoint and headers are read by the OpenTelemetry SDK itself (OTEL_EXPORTER_OTLP_*).
    /// </summary>
    internal sealed class TelemetryOptions
    {
        public const string OtlpEndpointVariable = "OTEL_EXPORTER_OTLP_ENDPOINT";
        public const string OtlpHeadersVariable = "OTEL_EXPORTER_OTLP_HEADERS";
        public const string OtlpProtocolVariable = "OTEL_EXPORTER_OTLP_PROTOCOL";
        public const string MetricExportIntervalVariable = "OTEL_METRIC_EXPORT_INTERVAL";
        public const string IncludePlayerNamesVariable = "LMP_TELEMETRY_PLAYER_NAMES";

        /// <summary>
        ///     Every variable the plugin or the OpenTelemetry SDK reads for it.
        ///     Only these may be set from the settings file.
        /// </summary>
        public static readonly IReadOnlyCollection<string> SettingNames = new[]
        {
            OtlpEndpointVariable,
            OtlpHeadersVariable,
            OtlpProtocolVariable,
            MetricExportIntervalVariable,
            IncludePlayerNamesVariable
        };


        /// <summary>
        ///     Null when no endpoint is configured, in which case the OTLP exporter uses its localhost default.
        /// </summary>
        public string? OtlpEndpoint { get; }

        /// <summary>
        ///     The endpoint without any embedded credentials, safe to write to logs.
        /// </summary>
        public string? SafeOtlpEndpoint
        {
            get
            {
                if (OtlpEndpoint == null)
                    return null;

                return Uri.TryCreate(OtlpEndpoint, UriKind.Absolute, out var uri)
                    ? uri.GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.Unescaped)
                    : "(unparseable endpoint)";
            }
        }

        /// <summary>
        ///     Off by default because player names are personal data sent to a third-party backend.
        /// </summary>
        public bool IncludePlayerNames { get; }

        public TelemetryOptions(string? otlpEndpoint, bool includePlayerNames)
        {
            OtlpEndpoint = string.IsNullOrWhiteSpace(otlpEndpoint) ? null : otlpEndpoint.Trim();
            IncludePlayerNames = includePlayerNames;
        }

        public static TelemetryOptions FromEnvironment()
        {
            return FromVariables(Environment.GetEnvironmentVariable);
        }

        public static TelemetryOptions FromVariables(Func<string, string?> getVariable)
        {
            return new TelemetryOptions(
                getVariable(OtlpEndpointVariable),
                IsEnabled(getVariable(IncludePlayerNamesVariable)));
        }

        private static bool IsEnabled(string? value)
        {
            return string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase)
                   || value?.Trim() == "1";
        }
    }
}
