using System.Globalization;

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
        public const string LocalDashboardPortVariable = "LMP_TELEMETRY_LOCAL_PORT";

        /// <summary>
        ///     Port used when LMP_TELEMETRY_LOCAL_PORT is unset or blank.
        ///     Matches the default data endpoint in lmp-local-dashboard.html.
        /// </summary>
        public const int DefaultLocalDashboardPort = 9464;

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
            IncludePlayerNamesVariable,
            LocalDashboardPortVariable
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

        /// <summary>
        ///     Loopback port for the local dashboard: the default when unset, null when disabled with "0" or "off"
        ///     or when the value is not a usable port. Only 127.0.0.1 is served, so this never listens on the network.
        /// </summary>
        public int? LocalDashboardPort { get; }

        /// <summary>
        ///     True when the port variable is set but is not a number from 1024 to 65535, so the plugin can report it.
        /// </summary>
        public bool LocalDashboardPortInvalid { get; }

        public TelemetryOptions(string? otlpEndpoint, bool includePlayerNames, string? localDashboardPort = null)
        {
            OtlpEndpoint = string.IsNullOrWhiteSpace(otlpEndpoint) ? null : otlpEndpoint.Trim();
            IncludePlayerNames = includePlayerNames;
            LocalDashboardPort = ParsePort(localDashboardPort);
            LocalDashboardPortInvalid = LocalDashboardPort == null && !IsDashboardDisabled(localDashboardPort);
        }

        public static TelemetryOptions FromEnvironment()
        {
            return FromVariables(Environment.GetEnvironmentVariable);
        }

        public static TelemetryOptions FromVariables(Func<string, string?> getVariable)
        {
            return new TelemetryOptions(
                getVariable(OtlpEndpointVariable),
                IsEnabled(getVariable(IncludePlayerNamesVariable)),
                getVariable(LocalDashboardPortVariable));
        }

        private static bool IsEnabled(string? value)
        {
            return string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase)
                   || value?.Trim() == "1";
        }

        private static bool IsDashboardDisabled(string? value)
        {
            var trimmed = value?.Trim();
            return trimmed == "0" || string.Equals(trimmed, "off", StringComparison.OrdinalIgnoreCase);
        }

        private static int? ParsePort(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return DefaultLocalDashboardPort;

            return int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var port)
                   && port >= 1024 && port <= 65535
                ? port
                : null;
        }
    }
}
