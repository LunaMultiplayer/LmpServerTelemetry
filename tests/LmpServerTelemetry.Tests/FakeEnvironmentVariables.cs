namespace LmpServerTelemetry.Tests
{
    internal sealed class FakeEnvironmentVariables : IEnvironmentVariables
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        public FakeEnvironmentVariables(params (string Name, string Value)[] initial)
        {
            foreach (var (name, value) in initial)
                _values[name] = value;
        }

        public IReadOnlyDictionary<string, string> Values => _values;

        public string? Get(string name) => _values.TryGetValue(name, out var value) ? value : null;

        public void Set(string name, string value) => _values[name] = value;
    }
}
