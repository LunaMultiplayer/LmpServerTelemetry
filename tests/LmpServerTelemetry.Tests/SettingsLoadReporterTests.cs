namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class SettingsLoadReporterTests
    {
        private const string SecretHeader = "Authorization=Basic c2VjcmV0LWluc3RhbmNlOnNlY3JldC10b2tlbg==";
        private const string PastedToken = "glc_eyJvIjoiMTIzNDU2Nzg5MCIsIm4iOiJleGFtcGxlIn0=";

        [TestMethod]
        public void MissingFile_SaysWhereTheFileShouldGo()
        {
            var log = new FakeTelemetryLog();

            SettingsLoadReporter.Report(SettingsLoadResult.NotFound("/server/Config/LmpServerTelemetry.env"), log);

            Assert.AreEqual(1, log.Messages.Count);
            StringAssert.Contains(log.AllText, "/server/Config/LmpServerTelemetry.env");
            StringAssert.StartsWith(log.Messages[0], "INFO");
        }

        [TestMethod]
        public void ReadError_IsLoggedAsAnError()
        {
            var log = new FakeTelemetryLog();

            SettingsLoadReporter.Report(SettingsLoadResult.Failed("/server/Config/LmpServerTelemetry.env", "Access denied."), log);

            StringAssert.StartsWith(log.Messages.Single(), "ERROR");
            StringAssert.Contains(log.AllText, "Access denied.");
        }

        [TestMethod]
        public void LoadedFile_NamesTheAppliedSettings()
        {
            var log = new FakeTelemetryLog();
            var result = new SettingsLoadResult("p", true, null, new[] { "A", "B" }, new[] { "C" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<int>());

            SettingsLoadReporter.Report(result, log);

            StringAssert.Contains(log.AllText, "Applied: A, B.");
            StringAssert.Contains(log.AllText, "took precedence over the file for: C.");
        }

        [TestMethod]
        public void LoadedFile_WarnsAboutIgnoredEntries()
        {
            var log = new FakeTelemetryLog();
            var result = new SettingsLoadResult("p", true, null, Array.Empty<string>(), Array.Empty<string>(), new[] { "X" }, new[] { "Y" }, new[] { 3, 7 });

            SettingsLoadReporter.Report(result, log);

            StringAssert.Contains(log.AllText, "Applied: none.");
            StringAssert.Contains(log.AllText, "unsupported settings: X.");
            StringAssert.Contains(log.AllText, "empty values: Y.");
            StringAssert.Contains(log.AllText, "line numbers: 3, 7");
        }

        [TestMethod]
        public void RealFileWithSecrets_NeverLeaksValuesIntoTheLog()
        {
            var directory = Path.Combine(Path.GetTempPath(), "LmpServerTelemetry.Tests." + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            try
            {
                var path = Path.Combine(directory, "LmpServerTelemetry.env");
                File.WriteAllLines(path, new[]
                {
                    "OTEL_EXPORTER_OTLP_ENDPOINT=https://user:endpointsecret@otlp.example.com/otlp",
                    "OTEL_EXPORTER_OTLP_HEADERS=" + SecretHeader,
                    PastedToken,
                    "UNKNOWN_SETTING=unknownsecret"
                });
                var log = new FakeTelemetryLog();
                var loader = new SettingsFileLoader(new FakeEnvironmentVariables(), TelemetryOptions.SettingNames);

                SettingsLoadReporter.Report(loader.Load(path), log);

                var text = log.AllText;
                Assert.IsFalse(text.Contains("c2VjcmV0"), "header value leaked");
                Assert.IsFalse(text.Contains("endpointsecret"), "endpoint credentials leaked");
                Assert.IsFalse(text.Contains("unknownsecret"), "unsupported value leaked");
                Assert.IsFalse(text.Contains(PastedToken), "pasted token leaked");
                Assert.IsFalse(text.Contains("glc_"), "token prefix leaked");
                StringAssert.Contains(text, "OTEL_EXPORTER_OTLP_HEADERS");
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
