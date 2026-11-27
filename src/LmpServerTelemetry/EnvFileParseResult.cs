namespace LmpServerTelemetry
{
    /// <summary>
    ///     Settings read from a file plus the numbers of lines that could not be read.
    ///     Invalid lines are kept as numbers only, because their text may be a pasted secret.
    /// </summary>
    internal sealed record EnvFileParseResult(IReadOnlyDictionary<string, string> Values, IReadOnlyList<int> InvalidLineNumbers);
}
