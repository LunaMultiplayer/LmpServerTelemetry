using System.Diagnostics.Metrics;
using Server.Context;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Who is connected: handshake funnel, peak players, and breakdowns by version and subspace.
    ///     Breakdown tags are bounded sets, never player names, to keep series counts small.
    /// </summary>
    internal sealed class PlayerMetrics
    {
        private readonly PeakTracker _peakPlayers = new PeakTracker();
        private readonly ZeroFilledGroups _versions = new ZeroFilledGroups();
        private readonly ZeroFilledGroups _subspaces = new ZeroFilledGroups();

        public PlayerMetrics(Meter meter)
        {
            meter.CreateObservableGauge("lmp.clients.connected", () => ServerContext.Clients.Count, description: "Open connections, including clients still in the handshake.");
            meter.CreateObservableGauge("lmp.players.peak", () => _peakPlayers.Peak, description: "Most players connected at once since the server started.");
            meter.CreateObservableGauge<int>("lmp.players.by_version", () => _versions.Apply(PlayerBreakdown.ByVersion(AuthenticatedPlayers())), description: "Players grouped by LMP and KSP version.");
            meter.CreateObservableGauge<int>("lmp.players.by_subspace", () => _subspaces.Apply(PlayerBreakdown.BySubspace(AuthenticatedPlayers())), description: "Players grouped by warp subspace.");
        }

        public void RecordPlayerCount()
        {
            _peakPlayers.Observe(ServerContext.PlayerCount);
        }

        private static IEnumerable<PlayerSnapshot> AuthenticatedPlayers() => ServerContext.Clients.Values
            .Where(client => client.Authenticated)
            .Select(client => new PlayerSnapshot(client.LmpVersion, client.KspVersion, client.Subspace))
            .ToList();
    }
}
