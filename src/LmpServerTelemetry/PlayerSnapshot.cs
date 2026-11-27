namespace LmpServerTelemetry
{
    /// <summary>
    ///     The few facts about a connected player that the breakdown metrics group by.
    ///     Decouples grouping from the server's client type, which cannot be built outside a live server.
    /// </summary>
    internal readonly record struct PlayerSnapshot(string? LmpVersion, string? KspVersion, int Subspace);
}
