namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class TelemetryOptionsTests
    {
        private static TelemetryOptions FromVariables(params (string Name, string Value)[] variables)
        {
            var lookup = variables.ToDictionary(variable => variable.Name, variable => variable.Value);
            return TelemetryOptions.FromVariables(name => lookup.TryGetValue(name, out var value) ? value : null);
        }

        [TestMethod]
        public void NoVariables_UsesDefaults()
        {
            var options = FromVariables();

            Assert.IsNull(options.OtlpEndpoint);
            Assert.IsNull(options.SafeOtlpEndpoint);
            Assert.IsFalse(options.IncludePlayerNames);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        public void BlankEndpoint_IsTreatedAsNotSet(string endpoint)
        {
            var options = FromVariables((TelemetryOptions.OtlpEndpointVariable, endpoint));

            Assert.IsNull(options.OtlpEndpoint);
        }

        [TestMethod]
        public void Endpoint_IsReadFromTheStandardVariableAndTrimmed()
        {
            var options = FromVariables((TelemetryOptions.OtlpEndpointVariable, "  https://otlp.example.com/otlp  "));

            Assert.AreEqual("https://otlp.example.com/otlp", options.OtlpEndpoint);
        }

        [TestMethod]
        [DataRow("true")]
        [DataRow("TRUE")]
        [DataRow("True")]
        [DataRow("1")]
        [DataRow(" true ")]
        public void PlayerNames_AreEnabledByTrueOrOne(string value)
        {
            var options = FromVariables((TelemetryOptions.IncludePlayerNamesVariable, value));

            Assert.IsTrue(options.IncludePlayerNames);
        }

        [TestMethod]
        [DataRow("false")]
        [DataRow("0")]
        [DataRow("yes")]
        [DataRow("")]
        [DataRow("enabled")]
        public void PlayerNames_StayDisabledForAnythingElse(string value)
        {
            var options = FromVariables((TelemetryOptions.IncludePlayerNamesVariable, value));

            Assert.IsFalse(options.IncludePlayerNames);
        }

        [TestMethod]
        public void SafeEndpoint_RemovesEmbeddedCredentials()
        {
            var options = FromVariables((TelemetryOptions.OtlpEndpointVariable, "https://user:secret@otlp.example.com:4318/otlp"));

            Assert.AreEqual("https://otlp.example.com:4318/otlp", options.SafeOtlpEndpoint);
        }

        [TestMethod]
        public void SafeEndpoint_KeepsSchemeHostAndPath()
        {
            var options = FromVariables((TelemetryOptions.OtlpEndpointVariable, "https://otlp-gateway-prod-us-east-2.grafana.net/otlp"));

            Assert.AreEqual("https://otlp-gateway-prod-us-east-2.grafana.net/otlp", options.SafeOtlpEndpoint);
        }

        [TestMethod]
        public void SafeEndpoint_NeverEchoesAnUnparseableValue()
        {
            var options = FromVariables((TelemetryOptions.OtlpEndpointVariable, "not a url with a-secret-token"));

            Assert.IsFalse(options.SafeOtlpEndpoint!.Contains("a-secret-token"));
        }

        [TestMethod]
        public void LocalDashboard_UsesTheDefaultPortWhenThePortIsNotSet()
        {
            var options = FromVariables();

            Assert.AreEqual(TelemetryOptions.DefaultLocalDashboardPort, options.LocalDashboardPort);
            Assert.AreEqual(9464, options.LocalDashboardPort);
            Assert.IsFalse(options.LocalDashboardPortInvalid);
        }

        [TestMethod]
        [DataRow("0")]
        [DataRow("off")]
        [DataRow(" OFF ")]
        public void LocalDashboard_CanBeTurnedOffWithoutAWarning(string value)
        {
            var options = FromVariables((TelemetryOptions.LocalDashboardPortVariable, value));

            Assert.IsNull(options.LocalDashboardPort);
            Assert.IsFalse(options.LocalDashboardPortInvalid);
        }

        [TestMethod]
        [DataRow("9464", 9464)]
        [DataRow(" 9464 ", 9464)]
        [DataRow("1024", 1024)]
        [DataRow("65535", 65535)]
        public void LocalDashboard_UsesAPortFromTheValidRange(string value, int expected)
        {
            var options = FromVariables((TelemetryOptions.LocalDashboardPortVariable, value));

            Assert.AreEqual(expected, options.LocalDashboardPort);
            Assert.IsFalse(options.LocalDashboardPortInvalid);
        }

        [TestMethod]
        [DataRow("80")]
        [DataRow("1023")]
        [DataRow("65536")]
        [DataRow("-1")]
        [DataRow("9464abc")]
        [DataRow("nine")]
        public void LocalDashboard_IsDisabledAndReportedForAnUnusablePort(string value)
        {
            var options = FromVariables((TelemetryOptions.LocalDashboardPortVariable, value));

            Assert.IsNull(options.LocalDashboardPort);
            Assert.IsTrue(options.LocalDashboardPortInvalid);
        }

        [TestMethod]
        public void LocalDashboard_BlankValueIsTreatedAsNotSet()
        {
            var options = FromVariables((TelemetryOptions.LocalDashboardPortVariable, "   "));

            Assert.AreEqual(TelemetryOptions.DefaultLocalDashboardPort, options.LocalDashboardPort);
            Assert.IsFalse(options.LocalDashboardPortInvalid);
        }

        [TestMethod]
        public void LocalDashboardPort_IsAllowedInTheSettingsFile()
        {
            Assert.IsTrue(TelemetryOptions.SettingNames.Contains(TelemetryOptions.LocalDashboardPortVariable));
        }
    }
}
