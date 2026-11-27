namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class LocalDashboardRequestPolicyTests
    {
        private const int Port = 9464;

        [TestMethod]
        [DataRow("GET", "/api/metrics", "127.0.0.1:9464", null, 200, null)]
        [DataRow("GET", "/api/metrics", "localhost:9464", null, 200, null)]
        [DataRow("GET", "/api/metrics", "LOCALHOST:9464", null, 200, null)]
        [DataRow("GET", "/api/metrics", "127.0.0.1:9464", "null", 200, "null")]
        [DataRow("GET", "/api/metrics", "127.0.0.1:9464", "https://evil.example", 200, null)]
        [DataRow("GET", "/", "127.0.0.1:9464", null, 404, null)]
        [DataRow("GET", "/api/metrics/extra", "127.0.0.1:9464", null, 404, null)]
        [DataRow("POST", "/api/metrics", "127.0.0.1:9464", null, 405, null)]
        [DataRow("GET", "/api/metrics", "evil.example:9464", null, 403, null)]
        [DataRow("GET", "/api/metrics", "127.0.0.1:9999", null, 403, null)]
        [DataRow("GET", "/api/metrics", null, null, 403, null)]
        public void Evaluate_AnswersOnlyLoopbackRequestsAndGrantsCorsToFilePagesOnly(
            string method, string path, string? host, string? origin, int expectedStatus, string? expectedAllowOrigin)
        {
            var decision = LocalDashboardRequestPolicy.Evaluate(method, path, host, origin, Port);

            Assert.AreEqual(expectedStatus, decision.StatusCode);
            Assert.AreEqual(expectedAllowOrigin, decision.AllowOrigin);
        }
    }
}
