namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class SettingsFileLoaderTests
    {
        private static readonly string[] Supported = { "OTEL_EXPORTER_OTLP_ENDPOINT", "OTEL_EXPORTER_OTLP_HEADERS" };

        private string _directory = null!;

        [TestInitialize]
        public void Setup()
        {
            _directory = Path.Combine(Path.GetTempPath(), "LmpServerTelemetry.Tests." + Guid.NewGuid());
            Directory.CreateDirectory(_directory);
        }

        [TestCleanup]
        public void Cleanup() => Directory.Delete(_directory, recursive: true);

        private string WriteFile(params string[] lines)
        {
            var path = Path.Combine(_directory, "LmpServerTelemetry.env");
            File.WriteAllLines(path, lines);
            return path;
        }

        private static SettingsFileLoader LoaderFor(FakeEnvironmentVariables environment) =>
            new SettingsFileLoader(environment, Supported);

        [TestMethod]
        public void MissingFile_ChangesNothing()
        {
            var environment = new FakeEnvironmentVariables();

            var result = LoaderFor(environment).Load(Path.Combine(_directory, "absent.env"));

            Assert.IsFalse(result.FileFound);
            Assert.IsNull(result.Error);
            Assert.AreEqual(0, environment.Values.Count);
        }

        [TestMethod]
        public void SupportedSettings_AreAppliedToTheEnvironment()
        {
            var environment = new FakeEnvironmentVariables();
            var path = WriteFile("OTEL_EXPORTER_OTLP_ENDPOINT=https://otlp.example.com/otlp", "OTEL_EXPORTER_OTLP_HEADERS=Authorization=Basic abc==");

            var result = LoaderFor(environment).Load(path);

            Assert.IsTrue(result.FileFound);
            Assert.AreEqual("https://otlp.example.com/otlp", environment.Get("OTEL_EXPORTER_OTLP_ENDPOINT"));
            Assert.AreEqual("Authorization=Basic abc==", environment.Get("OTEL_EXPORTER_OTLP_HEADERS"));
            CollectionAssert.AreEqual(new[] { "OTEL_EXPORTER_OTLP_ENDPOINT", "OTEL_EXPORTER_OTLP_HEADERS" }, result.Applied.ToArray());
        }

        [TestMethod]
        public void ExistingEnvironmentValue_TakesPrecedenceOverTheFile()
        {
            var environment = new FakeEnvironmentVariables(("OTEL_EXPORTER_OTLP_ENDPOINT", "https://from-environment.example.com"));
            var path = WriteFile("OTEL_EXPORTER_OTLP_ENDPOINT=https://from-file.example.com");

            var result = LoaderFor(environment).Load(path);

            Assert.AreEqual("https://from-environment.example.com", environment.Get("OTEL_EXPORTER_OTLP_ENDPOINT"));
            CollectionAssert.AreEqual(new[] { "OTEL_EXPORTER_OTLP_ENDPOINT" }, result.KeptFromEnvironment.ToArray());
            Assert.AreEqual(0, result.Applied.Count);
        }

        [TestMethod]
        public void BlankEnvironmentValue_IsTreatedAsUnset()
        {
            var environment = new FakeEnvironmentVariables(("OTEL_EXPORTER_OTLP_ENDPOINT", "  "));
            var path = WriteFile("OTEL_EXPORTER_OTLP_ENDPOINT=https://from-file.example.com");

            LoaderFor(environment).Load(path);

            Assert.AreEqual("https://from-file.example.com", environment.Get("OTEL_EXPORTER_OTLP_ENDPOINT"));
        }

        [TestMethod]
        public void UnsupportedNames_AreIgnoredAndReported()
        {
            var environment = new FakeEnvironmentVariables();
            var path = WriteFile("DOTNET_STARTUP_HOOKS=evil.dll", "PATH=C:\\elsewhere");

            var result = LoaderFor(environment).Load(path);

            Assert.AreEqual(0, environment.Values.Count);
            CollectionAssert.AreEqual(new[] { "DOTNET_STARTUP_HOOKS", "PATH" }, result.Unsupported.ToArray());
        }

        [TestMethod]
        public void EmptyValues_AreIgnoredAndReported()
        {
            var environment = new FakeEnvironmentVariables();
            var path = WriteFile("OTEL_EXPORTER_OTLP_ENDPOINT=");

            var result = LoaderFor(environment).Load(path);

            Assert.AreEqual(0, environment.Values.Count);
            CollectionAssert.AreEqual(new[] { "OTEL_EXPORTER_OTLP_ENDPOINT" }, result.Empty.ToArray());
        }

        [TestMethod]
        public void MalformedLines_AreReportedByNumber()
        {
            var environment = new FakeEnvironmentVariables();
            var path = WriteFile("OTEL_EXPORTER_OTLP_ENDPOINT=https://otlp.example.com", "not a setting");

            var result = LoaderFor(environment).Load(path);

            CollectionAssert.AreEqual(new[] { 2 }, result.InvalidLineNumbers.ToArray());
            Assert.AreEqual("https://otlp.example.com", environment.Get("OTEL_EXPORTER_OTLP_ENDPOINT"));
        }

        [TestMethod]
        public void FileWithByteOrderMark_IsReadCorrectly()
        {
            var environment = new FakeEnvironmentVariables();
            var path = Path.Combine(_directory, "bom.env");
            File.WriteAllText(path, "OTEL_EXPORTER_OTLP_ENDPOINT=https://otlp.example.com\r\n", new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            LoaderFor(environment).Load(path);

            Assert.AreEqual("https://otlp.example.com", environment.Get("OTEL_EXPORTER_OTLP_ENDPOINT"));
        }

        [TestMethod]
        public void UnreadableFile_ReportsAnErrorInsteadOfThrowing()
        {
            var environment = new FakeEnvironmentVariables();
            var path = WriteFile("OTEL_EXPORTER_OTLP_ENDPOINT=https://otlp.example.com");

            using var exclusive = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            var result = LoaderFor(environment).Load(path);

            Assert.IsNotNull(result.Error);
            Assert.AreEqual(0, environment.Values.Count);
        }
    }
}
