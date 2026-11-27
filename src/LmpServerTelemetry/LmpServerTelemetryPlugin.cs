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
                _exporter = new TelemetryExporter(serverName);
            }
            catch (Exception e)
            {
                _log.Error($"Could not start the OpenTelemetry exporter, telemetry is disabled: {e.Message}");
                return;
            }

            LogStartup();
            _tracing.RecordServerStart(serverName);
        }

        private void LogStartup()
        {
            if (_options.OtlpEndpoint == null)
                _log.Warning($"{TelemetryOptions.OtlpEndpointVariable} is not set in the environment or in Config/{TelemetryNames.SettingsFileName}, exporting to the OTLP default (http://localhost:4318).");
            else
                _log.Info($"Exporting metrics and traces to {_options.SafeOtlpEndpoint}.");

            _log.Info(_options.IncludePlayerNames
                ? "Player names are included in traces."
                : $"Player names are not included in traces (set {TelemetryOptions.IncludePlayerNamesVariable}=true to enable).");
        }

        public override void OnServerStop()
        {
            _tracing.EndAllSessions();
            _exporter?.Dispose();
            _exporter = null;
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
