using System.Net;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Serves the latest metric snapshot as JSON on 127.0.0.1 only, for the local dashboard page.
    ///     Request rules live in LocalDashboardRequestPolicy. Nothing listens on the network interfaces.
    /// </summary>
    internal sealed class LocalDashboardServer : IDisposable
    {
        private readonly LocalSnapshotExporter _exporter;
        private readonly int _port;
        private readonly ITelemetryLog _log;
        private readonly HttpListener _listener = new HttpListener();
        private readonly CancellationTokenSource _stopping = new CancellationTokenSource();
        private Task? _acceptLoop;

        public LocalDashboardServer(LocalSnapshotExporter exporter, int port, ITelemetryLog log)
        {
            _exporter = exporter;
            _port = port;
            _log = log;
            _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        }

        public void Start()
        {
            _listener.Start();
            _acceptLoop = Task.Run(AcceptRequestsAsync);
        }

        public void Dispose()
        {
            _stopping.Cancel();
            _listener.Close();
            _stopping.Dispose();
        }

        private async Task AcceptRequestsAsync()
        {
            while (!_stopping.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception e) when (!_stopping.IsCancellationRequested)
                {
                    _log.Warning($"Local dashboard stopped accepting requests: {e.Message}");
                    return;
                }
                catch (Exception)
                {
                    return;
                }

                await HandleAsync(context).ConfigureAwait(false);
            }
        }

        private async Task HandleAsync(HttpListenerContext context)
        {
            try
            {
                var request = context.Request;
                var decision = LocalDashboardRequestPolicy.Evaluate(
                    request.HttpMethod,
                    request.Url?.AbsolutePath ?? string.Empty,
                    request.Headers["Host"],
                    request.Headers["Origin"],
                    _port);

                var response = context.Response;
                response.StatusCode = decision.StatusCode;
                response.Headers["Cache-Control"] = "no-store";
                if (decision.AllowOrigin != null)
                    response.Headers["Access-Control-Allow-Origin"] = decision.AllowOrigin;

                if (decision.StatusCode == 200)
                {
                    var body = MetricSnapshotJson.Serialize(_exporter.Latest);
                    response.ContentType = "application/json";
                    response.ContentLength64 = body.Length;
                    await response.OutputStream.WriteAsync(body).ConfigureAwait(false);
                }

                response.Close();
            }
            catch (Exception e)
            {
                _log.Warning($"Local dashboard request failed: {e.Message}");
                context.Response.Abort();
            }
        }
    }
}
