namespace LmpServerTelemetry
{
    /// <summary>
    ///     What loading the settings file did, described by setting names only.
    ///     Values are never stored here, so the result is always safe to log.
    /// </summary>
    internal sealed class SettingsLoadResult
    {
        private static readonly IReadOnlyList<string> NoNames = Array.Empty<string>();
        private static readonly IReadOnlyList<int> NoLines = Array.Empty<int>();

        public string Path { get; }

        public bool FileFound { get; }

        public string? Error { get; }

        public IReadOnlyList<string> Applied { get; }

        public IReadOnlyList<string> KeptFromEnvironment { get; }

        public IReadOnlyList<string> Unsupported { get; }

        public IReadOnlyList<string> Empty { get; }

        public IReadOnlyList<int> InvalidLineNumbers { get; }

        public SettingsLoadResult(
            string path,
            bool fileFound,
            string? error,
            IReadOnlyList<string> applied,
            IReadOnlyList<string> keptFromEnvironment,
            IReadOnlyList<string> unsupported,
            IReadOnlyList<string> empty,
            IReadOnlyList<int> invalidLineNumbers)
        {
            Path = path;
            FileFound = fileFound;
            Error = error;
            Applied = applied;
            KeptFromEnvironment = keptFromEnvironment;
            Unsupported = unsupported;
            Empty = empty;
            InvalidLineNumbers = invalidLineNumbers;
        }

        public static SettingsLoadResult NotFound(string path) =>
            new SettingsLoadResult(path, false, null, NoNames, NoNames, NoNames, NoNames, NoLines);

        public static SettingsLoadResult Failed(string path, string error) =>
            new SettingsLoadResult(path, true, error, NoNames, NoNames, NoNames, NoNames, NoLines);
    }
}
