using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Emits a startup span and one span per client session.
    ///     Sessions are keyed by endpoint and must be ended on disconnect or server stop, or they are never exported.
    ///     Player names are tagged only when explicitly enabled, because they are personal data.
    /// </summary>
    internal sealed class ServerTracing
    {
        private readonly ActivitySource _source = new ActivitySource(TelemetryNames.ActivitySourceName);
        private readonly ConcurrentDictionary<IPEndPoint, Activity> _sessions = new ConcurrentDictionary<IPEndPoint, Activity>();
        private readonly bool _includePlayerNames;

        public ServerTracing(bool includePlayerNames)
        {
            _includePlayerNames = includePlayerNames;
        }

        public void RecordServerStart(string serverName)
        {
            using var activity = _source.StartActivity("lmp.server.start");
            activity?.SetTag("lmp.server.name", serverName);
        }

        public void StartClientSession(IPEndPoint endpoint)
        {
            var activity = _source.StartActivity("lmp.client.session", ActivityKind.Server);
            if (activity != null)
                _sessions[endpoint] = activity;
        }

        public void EndClientSession(IPEndPoint endpoint, string? playerName)
        {
            if (!_sessions.TryRemove(endpoint, out var activity))
                return;

            if (_includePlayerNames)
                activity.SetTag("lmp.player.name", playerName);

            activity.Stop();
        }

        public void EndAllSessions()
        {
            foreach (var endpoint in _sessions.Keys.ToArray())
            {
                if (_sessions.TryRemove(endpoint, out var activity))
                    activity.Stop();
            }
        }
    }
}
