using System.Diagnostics.Metrics;
using Server.Context;
using Server.System;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Gauges that read the server's live state each time metrics are exported.
    ///     They need no plugin hooks, so they cost nothing between exports.
    /// </summary>
    internal static class WorldStateMetrics
    {
        public static void Register(Meter meter)
        {
            meter.CreateObservableGauge("lmp.players.online", () => ServerContext.PlayerCount, description: "Players currently connected.");
            meter.CreateObservableGauge("lmp.vessels", () => VesselStoreSystem.CurrentVessels.Count, description: "Vessels stored on the server.");
            meter.CreateObservableGauge("lmp.vessels.pending_removal", () => VesselContext.RemovedVessels.Count, description: "Vessels marked as removed.");
            meter.CreateObservableGauge("lmp.warp.subspaces", () => WarpContext.Subspaces.Count, description: "Active warp subspaces.");
            meter.CreateObservableGauge("lmp.warp.furthest_ahead", () => SubspaceStatistics.FurthestAhead(SubspaceOffsetsSeconds()), unit: "s", description: "How far the furthest-ahead subspace is ahead of server time.");
            meter.CreateObservableGauge("lmp.warp.subspace_spread", () => SubspaceStatistics.Spread(SubspaceOffsetsSeconds()), unit: "s", description: "Gap between the most and least advanced subspaces.");
            meter.CreateObservableGauge("lmp.locks", () => LockSystem.LockQuery.GetAllLocks().Count(), description: "Active vessel, kerbal and control locks.");
            meter.CreateObservableGauge("lmp.groups", () => GroupSystem.Groups.Count, description: "Player groups.");
            meter.CreateObservableGauge("lmp.scenarios", () => ScenarioStoreSystem.CurrentScenarios.Count, description: "Stored scenarios.");
            meter.CreateObservableGauge("lmp.server.uptime", () => ServerContext.ServerClock.Elapsed.TotalSeconds, unit: "s", description: "Time since the server started.");
        }

        private static IEnumerable<double> SubspaceOffsetsSeconds() => WarpContext.Subspaces.Values.Select(subspace => subspace.Time);
    }
}
