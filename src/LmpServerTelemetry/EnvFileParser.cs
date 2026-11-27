using System.Text.RegularExpressions;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Reads NAME=VALUE lines, with # comments, blank lines and optional quotes around values.
    ///     Only upper-case names are accepted, so a stray token pasted on a line is reported by line number and never echoed.
    ///     The value is everything after the first '=', because Base64 header values end in '='.
    /// </summary>
    internal static class EnvFileParser
    {
        private static readonly Regex SettingName = new Regex("^[A-Z][A-Z0-9_]{0,63}$", RegexOptions.Compiled);

        public static EnvFileParseResult Parse(IEnumerable<string> lines)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            var invalidLines = new List<int>();
            var lineNumber = 0;

            foreach (var rawLine in lines)
            {
                lineNumber++;
                var line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;

                var separator = line.IndexOf('=');
                var name = separator > 0 ? line.Substring(0, separator).Trim() : string.Empty;
                if (!SettingName.IsMatch(name))
                {
                    invalidLines.Add(lineNumber);
                    continue;
                }

                values[name] = Unquote(line.Substring(separator + 1).Trim());
            }

            return new EnvFileParseResult(values, invalidLines);
        }

        private static string Unquote(string value)
        {
            if (value.Length < 2)
                return value;

            var first = value[0];
            var last = value[value.Length - 1];
            return (first == '"' && last == '"') || (first == '\'' && last == '\'')
                ? value.Substring(1, value.Length - 2)
                : value;
        }
    }
}
