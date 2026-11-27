namespace LmpServerTelemetry
{
    /// <summary>
    ///     Where the plugin reports its own status and failures.
    ///     Abstracted so the plugin does not depend on the server's static logger directly.
    /// </summary>
    internal interface ITelemetryLog
    {
        void Info(string message);

        void Warning(string message);

        void Error(string message);
    }
}
