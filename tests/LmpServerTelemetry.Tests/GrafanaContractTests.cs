using System.Diagnostics.Metrics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LmpServerTelemetry.Tests
{
    /// <summary>
    ///     Guards the link between the plugin's instruments and the exported Grafana dashboard and alert rules.
    ///     A renamed or removed metric would otherwise leave panels and alerts silently empty.
    /// </summary>
    [TestClass]
    public class GrafanaContractTests
    {
        private static readonly Regex LabelClause = new Regex(@"\b(by|without)\s*\([^)]*\)", RegexOptions.Compiled);
        private static readonly Regex LmpSeries = new Regex(@"\blmp_[a-z0-9_]+", RegexOptions.Compiled);
        private static readonly Regex LabelList = new Regex(@"by:\s*\[[^\]]*\]", RegexOptions.Compiled);
        private static readonly Regex LocalMetricName = new Regex("\"(lmp\\.[a-z0-9_.]+)\"", RegexOptions.Compiled);

        private Meter _meter = null!;
        private MeasurementCollector _collector = null!;

        [TestInitialize]
        public void Setup()
        {
            _meter = new Meter("LmpServerTelemetry.Tests." + Guid.NewGuid());
            _collector = new MeasurementCollector(_meter);

            _ = new ServerMetrics(_meter);
            _ = new NetworkMetrics(_meter);
            _ = new PlayerMetrics(_meter);
            WorldStateMetrics.Register(_meter);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _collector.Dispose();
            _meter.Dispose();
        }

        [TestMethod]
        public void EveryPanelMetric_IsProducedByThePlugin()
        {
            AssertAllSeriesExist("lmp-server-dashboard.json");
        }

        [TestMethod]
        public void EveryAlertRuleMetric_IsProducedByThePlugin()
        {
            AssertAllSeriesExist("lmp-alert-rules.json");
        }

        [TestMethod]
        public void EveryLocalDashboardMetric_IsProducedByThePlugin()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "local-dashboard", "lmp-local-dashboard.html");
            var html = LabelList.Replace(File.ReadAllText(path), string.Empty);
            var used = LocalMetricName.Matches(html).Select(match => match.Groups[1].Value).ToHashSet();
            var available = _collector.Instruments.Select(instrument => instrument.Name).ToHashSet();

            Assert.IsTrue(used.Count > 0, "The local dashboard references no lmp. metrics, so the check proves nothing.");

            var missing = used.Where(name => !available.Contains(name)).OrderBy(name => name).ToList();
            Assert.AreEqual(0, missing.Count, $"The local dashboard uses metrics the plugin does not produce: {string.Join(", ", missing)}");
        }

        [TestMethod]
        public void InstrumentNames_AreUnique()
        {
            var names = _collector.Instruments.Select(instrument => instrument.Name).ToList();

            CollectionAssert.AreEquivalent(names.Distinct().ToList(), names);
        }

        private void AssertAllSeriesExist(string fileName)
        {
            var available = _collector.Instruments.SelectMany(PrometheusSeriesNames).ToHashSet();
            var used = ExtractLmpSeries(fileName);

            Assert.IsTrue(used.Count > 0, $"{fileName} references no lmp_ metrics, so the check proves nothing.");

            var missing = used.Where(series => !available.Contains(series)).OrderBy(series => series).ToList();
            Assert.AreEqual(0, missing.Count, $"{fileName} uses metrics the plugin does not produce: {string.Join(", ", missing)}");
        }

        private static HashSet<string> ExtractLmpSeries(string fileName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "grafana", fileName);
            using var document = JsonDocument.Parse(File.ReadAllText(path));

            var series = new HashSet<string>();
            foreach (var expression in Expressions(document.RootElement))
            {
                var withoutLabelClauses = LabelClause.Replace(expression, string.Empty);
                foreach (Match match in LmpSeries.Matches(withoutLabelClauses))
                    series.Add(match.Value);
            }

            return series;
        }

        private static IEnumerable<string> Expressions(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        if (property.Name == "expr" && property.Value.ValueKind == JsonValueKind.String)
                            yield return property.Value.GetString()!;
                        else
                            foreach (var nested in Expressions(property.Value))
                                yield return nested;
                    }
                    break;

                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                        foreach (var nested in Expressions(item))
                            yield return nested;
                    break;
            }
        }

        private static IEnumerable<string> PrometheusSeriesNames(Instrument instrument)
        {
            var name = instrument.Name.Replace('.', '_') + UnitSuffix(instrument.Unit);

            if (instrument is Histogram<double>)
            {
                yield return name + "_bucket";
                yield return name + "_sum";
                yield return name + "_count";
            }
            else if (instrument is Counter<long> || instrument is ObservableCounter<long>)
            {
                yield return name + "_total";
            }
            else
            {
                yield return name;
            }
        }

        private static string UnitSuffix(string? unit) => unit switch
        {
            "s" => "_seconds",
            "ms" => "_milliseconds",
            "By" => "_bytes",
            _ => string.Empty
        };
    }
}
