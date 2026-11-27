namespace LmpServerTelemetry
{
    /// <summary>
    ///     Environment variables of the running server process.
    ///     Values set here are visible to the OpenTelemetry SDK, which reads its OTEL_* settings when the exporter is built.
    /// </summary>
    internal sealed class ProcessEnvironmentVariables : IEnvironmentVariables
    {
        public string? Get(string name) => Environment.GetEnvironmentVariable(name);

        public void Set(string name, string value) => Environment.SetEnvironmentVariable(name, value);
    }
}
