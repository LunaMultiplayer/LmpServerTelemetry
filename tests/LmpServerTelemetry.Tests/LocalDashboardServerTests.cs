using System.Net;
using System.Net.Sockets;
using OpenTelemetry;
using OpenTelemetry.Metrics;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class LocalDashboardServerTests
    {
        private static readonly HttpClient Http = new HttpClient();

        private LocalSnapshotExporter _exporter = null!;
        private FakeTelemetryLog _log = null!;
        private LocalDashboardServer _server = null!;
        private int _port;

        [TestInitialize]
        public void StartServer()
        {
            _port = FreePort();
            _exporter = new LocalSnapshotExporter();
            _log = new FakeTelemetryLog();
            _server = new LocalDashboardServer(_exporter, _port, _log);
            _server.Start();
        }

        [TestCleanup]
        public void StopServer()
        {
            _server.Dispose();
        }

        [TestMethod]
        public async Task Get_ReturnsTheLatestSnapshotAsJsonWithoutCorsForDirectRequests()
        {
            using var response = await Http.GetAsync(Url());

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("application/json", response.Content.Headers.ContentType!.MediaType);
            Assert.AreEqual("no-store", response.Headers.CacheControl!.ToString());
            Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
            StringAssert.Contains(await response.Content.ReadAsStringAsync(), "\"metrics\"");
        }

        [TestMethod]
        public async Task Get_FromAFilePage_IsAllowedToReadTheResponse()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Url());
            request.Headers.TryAddWithoutValidation("Origin", "null");

            using var response = await Http.SendAsync(request);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("null", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        }

        [TestMethod]
        public async Task Get_FromAnotherWebsite_GetsNoCorsHeader()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Url());
            request.Headers.TryAddWithoutValidation("Origin", "https://evil.example");

            using var response = await Http.SendAsync(request);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Origin"));
        }

        [TestMethod]
        public async Task Get_WithAForeignHostHeader_IsRefused()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Url());
            request.Headers.Host = $"evil.example:{_port}";

            using var response = await Http.SendAsync(request);

            // Windows reaches the plugin's own check (403); Linux rejects the unknown host first (404).
            CollectionAssert.Contains(new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound }, response.StatusCode);
            StringAssert.DoesNotMatch(await response.Content.ReadAsStringAsync(), new System.Text.RegularExpressions.Regex("capturedAt"));
        }

        [TestMethod]
        public async Task Post_IsRefused()
        {
            using var response = await Http.PostAsync(Url(), new StringContent(string.Empty));

            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        }

        [TestMethod]
        public async Task UnknownPath_IsNotFound()
        {
            using var response = await Http.GetAsync($"http://127.0.0.1:{_port}/");

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        }

        [TestMethod]
        public async Task Get_ReturnsMetricsFromTheExporter()
        {
            var meterName = "LocalDashboardServer." + Guid.NewGuid();
            using var provider = Sdk.CreateMeterProviderBuilder()
                .AddMeter(meterName)
                .AddReader(new PeriodicExportingMetricReader(_exporter, 60000))
                .Build();
            using var meter = new System.Diagnostics.Metrics.Meter(meterName);
            meter.CreateObservableGauge("test.level", () => 42.0);
            provider.ForceFlush();

            using var response = await Http.GetAsync(Url());

            StringAssert.Contains(await response.Content.ReadAsStringAsync(), "\"name\":\"test.level\"");
        }

        private string Url() => $"http://127.0.0.1:{_port}/api/metrics";

        private static int FreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}
