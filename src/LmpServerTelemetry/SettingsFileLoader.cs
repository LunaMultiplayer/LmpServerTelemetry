namespace LmpServerTelemetry
{
    /// <summary>
    ///     Applies a settings file as defaults for supported environment variables.
    ///     Real environment values win, and unsupported names are ignored, so the file cannot change anything unexpected.
    ///     Exists for hosts that offer file upload but no way to set environment variables.
    /// </summary>
    internal sealed class SettingsFileLoader
    {
        private readonly IEnvironmentVariables _environment;
        private readonly IReadOnlyCollection<string> _supportedNames;

        public SettingsFileLoader(IEnvironmentVariables environment, IReadOnlyCollection<string> supportedNames)
        {
            _environment = environment;
            _supportedNames = supportedNames;
        }

        public SettingsLoadResult Load(string path)
        {
            if (!File.Exists(path))
                return SettingsLoadResult.NotFound(path);

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return SettingsLoadResult.Failed(path, e.Message);
            }

            var parsed = EnvFileParser.Parse(lines);
            var applied = new List<string>();
            var kept = new List<string>();
            var unsupported = new List<string>();
            var empty = new List<string>();

            foreach (var name in parsed.Values.Keys.OrderBy(name => name, StringComparer.Ordinal))
            {
                var value = parsed.Values[name];

                if (!_supportedNames.Contains(name))
                    unsupported.Add(name);
                else if (string.IsNullOrWhiteSpace(value))
                    empty.Add(name);
                else if (!string.IsNullOrWhiteSpace(_environment.Get(name)))
                    kept.Add(name);
                else
                {
                    _environment.Set(name, value);
                    applied.Add(name);
                }
            }

            return new SettingsLoadResult(path, true, null, applied, kept, unsupported, empty, parsed.InvalidLineNumbers);
        }
    }
}
