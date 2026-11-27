using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Groups players into the measurements behind the by-version and by-subspace gauges.
    ///     Tags come from bounded sets (versions, subspace ids), never player names, to keep series counts small.
    /// </summary>
    internal static class PlayerBreakdown
    {
        public const string LmpVersionTag = "lmp.version";
        public const string KspVersionTag = "ksp.version";
        public const string SubspaceTag = "lmp.subspace";
        public const string UnknownVersion = "unknown";
        public const int UnassignedSubspace = int.MinValue;

        public static List<Measurement<int>> ByVersion(IEnumerable<PlayerSnapshot> players)
        {
            return players
                .GroupBy(player => (Lmp: player.LmpVersion ?? UnknownVersion, Ksp: player.KspVersion ?? UnknownVersion))
                .Select(group => new Measurement<int>(
                    group.Count(),
                    new TagList { { LmpVersionTag, group.Key.Lmp }, { KspVersionTag, group.Key.Ksp } }))
                .ToList();
        }

        public static List<Measurement<int>> BySubspace(IEnumerable<PlayerSnapshot> players)
        {
            return players
                .Where(player => player.Subspace != UnassignedSubspace)
                .GroupBy(player => player.Subspace)
                .Select(group => new Measurement<int>(
                    group.Count(),
                    new TagList { { SubspaceTag, group.Key.ToString() } }))
                .ToList();
        }
    }
}
