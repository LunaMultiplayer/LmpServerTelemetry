using Server.Log;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Writes plugin messages through the LMP server logger.
    ///     Lines reach both the console and the server log file, prefixed so they are easy to find.
    /// </summary>
    internal sealed class ServerTelemetryLog : ITelemetryLog
    {
        private const string Prefix = "[LmpServerTelemetry] ";

        public void Info(string message) => LunaLog.Normal(Prefix + message);

        public void Warning(string message) => LunaLog.Warning(Prefix + message);

        public void Error(string message) => LunaLog.Error(Prefix + message);
    }
}
