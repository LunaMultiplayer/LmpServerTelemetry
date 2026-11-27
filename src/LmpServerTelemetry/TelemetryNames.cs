namespace LmpServerTelemetry
{
    /// <summary>
    ///     Names shared by the exporter and the components that emit telemetry.
    ///     The meter and activity source names must match what the exporter subscribes to.
    /// </summary>
    internal static class TelemetryNames
    {
        public const string ServiceName = "LunaMultiplayer.Server";
        public const string MeterName = "LunaMultiplayer.Server";
        public const string ActivitySourceName = "LunaMultiplayer.Server";
        public const string SettingsFileName = "LmpServerTelemetry.env";
    }
}
