namespace LmpServerTelemetry.Tests
{
    internal sealed class FakeTelemetryLog : ITelemetryLog
    {
        public List<string> Messages { get; } = new List<string>();

        public string AllText => string.Join("\n", Messages);

        public void Info(string message) => Messages.Add("INFO " + message);

        public void Warning(string message) => Messages.Add("WARN " + message);

        public void Error(string message) => Messages.Add("ERROR " + message);
    }
}
