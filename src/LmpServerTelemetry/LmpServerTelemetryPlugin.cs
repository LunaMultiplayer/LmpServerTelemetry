using System.Diagnostics.Metrics;
using LmpCommon.Message.Interface;
using Server.Client;
using Server.Context;
using Server.Plugin;
using Server.Settings.Structures;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     LMP server plugin that exports server metrics and traces over OpenTelemetry (OTLP).
    ///     Telemetry is exported only between server start and stop.
    /// </summary>
    public class LmpServerTelemetryPlugin : LmpPlugin
    {
        private readonly ServerMetrics _metrics;
        private readonly NetworkMetrics _network;
        private readonly PlayerMetrics _players;
        private readonly ServerTracing _tracing;
        private readonly TelemetryOptions _options;
        private readonly ITelemetryLog _log = new ServerTelemetryLog();
        private readonly SettingsLoadResult _settingsLoad;
        private TelemetryExporter? _exporter;
        private LocalSnapshotExporter? _localSnapshot;
        private LocalDashboardServer? _dashboard;

        public LmpServerTelemetryPlugin()
        {
            _settingsLoad = new SettingsFileLoader(new ProcessEnvironmentVariables(), TelemetryOptions.SettingNames)
                .Load(Path.Combine(ServerContext.ConfigDirectory, TelemetryNames.SettingsFileName));
            _options = TelemetryOptions.FromEnvironment();
            _tracing = new ServerTracing(_options.IncludePlayerNames);

            var meter = new Meter(TelemetryNames.MeterName);
            _metrics = new ServerMetrics(meter);
            _network = new NetworkMetrics(meter);
            _players = new PlayerMetrics(meter);
            WorldStateMetrics.Register(meter);
        }

        public override void OnServerStart()
        {
            var serverName = GeneralSettings.SettingsStore.ServerName;
            SettingsLoadReporter.Report(_settingsLoad, _log);

            try
            {
                _localSnapshot = _options.LocalDashboardPort.HasValue ? new LocalSnapshotExporter() : null;
                _exporter = new TelemetryExporter(serverName, _localSnapshot);
            }
            catch (Exception e)
            {
                _log.Error($"Could not start the OpenTelemetry exporter, telemetry is disabled: {e.Message}");
                return;
            }

            LogStartup();
            StartLocalDashboard();
            _tracing.RecordServerStart(serverName);
        }

        private void StartLocalDashboard()
        {
            if (_localSnapshot == null || !_options.LocalDashboardPort.HasValue)
                return;

            var port = _options.LocalDashboardPort.Value;
            try
            {
                _dashboard = new LocalDashboardServer(_localSnapshot, port, _log);
                _dashboard.Start();
                _log.Info($"Local dashboard data at http://127.0.0.1:{port}/api/metrics. Open lmp-local-dashboard.html to view it.");
            }
            catch (Exception e)
            {
                _dashboard?.Dispose();
                _dashboard = null;
                _log.Warning($"Local dashboard is disabled: {e.Message}");
            }
        }

        private void LogStartup()
        {
            if (_options.OtlpEndpoint == null)
                _log.Warning($"{TelemetryOptions.OtlpEndpointVariable} is not set in the environment or in Config/{TelemetryNames.SettingsFileName}, exporting to the OTLP default (http://localhost:4318).");
            else
                _log.Info($"Exporting metrics and traces to {_options.SafeOtlpEndpoint}.");

            if (_options.LocalDashboardPortInvalid)
                _log.Warning($"{TelemetryOptions.LocalDashboardPortVariable} must be a port from 1024 to 65535, or 'off'. The local dashboard is disabled.");

            _log.Info(_options.IncludePlayerNames
                ? "Player names are included in traces."
                : $"Player names are not included in traces (set {TelemetryOptions.IncludePlayerNamesVariable}=true to enable).");
        }

        public override void OnServerStop()
        {
            _tracing.EndAllSessions();
            _dashboard?.Dispose();
            _dashboard = null;
            _exporter?.Dispose();
            _exporter = null;
            _localSnapshot = null;
        }

        public override void OnClientConnect(ClientStructure client)
        {
            _metrics.RecordClientConnect();
            _tracing.StartClientSession(client.Endpoint);
        }

        public override void OnClientAuthenticated(ClientStructure client)
        {
            _metrics.RecordClientAuthenticated();
            _players.RecordPlayerCount();
        }

        public override void OnClientDisconnect(ClientStructure client)
        {
            _metrics.RecordClientDisconnect(DateTime.UtcNow - client.ConnectionTime);
            _network.RetireClient(client);
            _tracing.EndClientSession(client.Endpoint, client.PlayerName);
        }

        public override void OnMessageReceived(ClientStructure client, IClientMessageBase messageData)
        {
            _metrics.RecordMessageReceived(messageData?.MessageType.ToString() ?? "unknown");
        }

        public override void OnMessageSent(ClientStructure client, IServerMessageBase messageData)
        {
            _metrics.RecordMessageSent(messageData?.MessageType.ToString() ?? "unknown");
        }
    }
}
