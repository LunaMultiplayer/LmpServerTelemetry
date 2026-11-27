namespace LmpServerTelemetry
{
    /// <summary>
    ///     Summarises subspace time offsets in seconds.
    ///     Kept separate from the warp context so the arithmetic can be tested without a running server.
    /// </summary>
    internal static class SubspaceStatistics
    {
        public static double FurthestAhead(IEnumerable<double> offsetsSeconds)
        {
            return offsetsSeconds.DefaultIfEmpty(0).Max();
        }

        public static double Spread(IEnumerable<double> offsetsSeconds)
        {
            var offsets = offsetsSeconds.ToList();
            return offsets.Count == 0 ? 0 : offsets.Max() - offsets.Min();
        }
    }
}
