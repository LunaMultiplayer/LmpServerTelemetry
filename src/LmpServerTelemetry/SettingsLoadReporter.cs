namespace LmpServerTelemetry
{
    /// <summary>
    ///     Turns a settings load result into log lines for the server operator.
    ///     Lines name settings and line numbers only, never values or line contents, because those may be secrets.
    /// </summary>
    internal static class SettingsLoadReporter
    {
        public static void Report(SettingsLoadResult result, ITelemetryLog log)
        {
            if (result.Error != null)
            {
                log.Error($"Could not read settings file '{result.Path}': {result.Error} Using environment variables only.");
                return;
            }

            if (!result.FileFound)
            {
                log.Info($"No settings file at '{result.Path}'. Using environment variables only.");
                return;
            }

            log.Info($"Loaded settings file '{result.Path}'. Applied: {Describe(result.Applied)}.");

            if (result.KeptFromEnvironment.Count > 0)
                log.Info($"Environment variables took precedence over the file for: {Describe(result.KeptFromEnvironment)}.");

            if (result.Empty.Count > 0)
                log.Warning($"Ignored settings with empty values: {Describe(result.Empty)}.");

            if (result.Unsupported.Count > 0)
                log.Warning($"Ignored unsupported settings: {Describe(result.Unsupported)}.");

            if (result.InvalidLineNumbers.Count > 0)
                log.Warning($"Skipped lines that are not NAME=VALUE (line numbers: {string.Join(", ", result.InvalidLineNumbers)}). Line contents are not logged because they may contain secrets.");
        }

        private static string Describe(IReadOnlyList<string> names) => names.Count == 0 ? "none" : string.Join(", ", names);
    }
}
