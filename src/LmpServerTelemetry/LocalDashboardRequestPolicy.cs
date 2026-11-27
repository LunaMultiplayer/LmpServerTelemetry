namespace LmpServerTelemetry
{
    /// <summary>
    ///     Decides how the local dashboard endpoint answers a request.
    ///     Only loopback Host headers are accepted, which blocks DNS rebinding from web pages.
    ///     Only a file page (Origin: null) may read the response; other origins get no CORS header.
    /// </summary>
    internal static class LocalDashboardRequestPolicy
    {
        public const string ApiPath = "/api/metrics";
        private const string FileOrigin = "null";

        public static LocalDashboardDecision Evaluate(string method, string path, string? host, string? origin, int port)
        {
            if (!string.Equals(path, ApiPath, StringComparison.Ordinal))
                return new LocalDashboardDecision(404, null);

            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                return new LocalDashboardDecision(405, null);

            if (!IsLoopbackHost(host, port))
                return new LocalDashboardDecision(403, null);

            return string.Equals(origin, FileOrigin, StringComparison.Ordinal)
                ? new LocalDashboardDecision(200, FileOrigin)
                : new LocalDashboardDecision(200, null);
        }

        private static bool IsLoopbackHost(string? host, int port)
        {
            return string.Equals(host, $"127.0.0.1:{port}", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(host, $"localhost:{port}", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    ///     HTTP status and the Access-Control-Allow-Origin value to send, or null to send no CORS header.
    /// </summary>
    internal sealed record LocalDashboardDecision(int StatusCode, string? AllowOrigin);
}
