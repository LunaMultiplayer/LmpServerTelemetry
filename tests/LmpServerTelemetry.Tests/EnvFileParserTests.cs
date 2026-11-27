namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class EnvFileParserTests
    {
        [TestMethod]
        public void ReadsNameValuePairs()
        {
            var result = EnvFileParser.Parse(new[] { "A=1", "B=two" });

            Assert.AreEqual("1", result.Values["A"]);
            Assert.AreEqual("two", result.Values["B"]);
            Assert.AreEqual(0, result.InvalidLineNumbers.Count);
        }

        [TestMethod]
        public void IgnoresBlankLinesAndComments()
        {
            var result = EnvFileParser.Parse(new[] { "", "   ", "# a comment", "  # indented comment", "A=1" });

            Assert.AreEqual(1, result.Values.Count);
            Assert.AreEqual(0, result.InvalidLineNumbers.Count);
        }

        [TestMethod]
        public void TrimsWhitespaceAroundNameAndValue()
        {
            var result = EnvFileParser.Parse(new[] { "  A  =  spaced value  " });

            Assert.AreEqual("spaced value", result.Values["A"]);
        }

        [TestMethod]
        public void KeepsEverythingAfterTheFirstEqualsSign()
        {
            var result = EnvFileParser.Parse(new[] { "OTEL_EXPORTER_OTLP_HEADERS=Authorization=Basic abc123==" });

            Assert.AreEqual("Authorization=Basic abc123==", result.Values["OTEL_EXPORTER_OTLP_HEADERS"]);
        }

        [TestMethod]
        [DataRow("A=\"quoted value\"", "quoted value")]
        [DataRow("A='single quoted'", "single quoted")]
        [DataRow("A=\"unbalanced", "\"unbalanced")]
        [DataRow("A=\"", "\"")]
        public void RemovesMatchingQuotesOnly(string line, string expected)
        {
            var result = EnvFileParser.Parse(new[] { line });

            Assert.AreEqual(expected, result.Values["A"]);
        }

        [TestMethod]
        public void EmptyValueIsKeptAsEmpty()
        {
            var result = EnvFileParser.Parse(new[] { "A=" });

            Assert.AreEqual(string.Empty, result.Values["A"]);
        }

        [TestMethod]
        public void LastDuplicateWins()
        {
            var result = EnvFileParser.Parse(new[] { "A=1", "A=2" });

            Assert.AreEqual("2", result.Values["A"]);
        }

        [TestMethod]
        [DataRow("no equals sign")]
        [DataRow("=value without a name")]
        [DataRow("lower_case=value")]
        [DataRow("HAS SPACE=value")]
        [DataRow("1STARTS_WITH_DIGIT=value")]
        public void ReportsMalformedLinesByNumber(string line)
        {
            var result = EnvFileParser.Parse(new[] { "A=1", line });

            Assert.AreEqual(1, result.Values.Count);
            CollectionAssert.AreEqual(new[] { 2 }, result.InvalidLineNumbers.ToArray());
        }

        [TestMethod]
        public void PastedRawTokenIsRejectedAsInvalid()
        {
            var result = EnvFileParser.Parse(new[] { "glc_eyJvIjoiMTIzNDU2Nzg5MCIsIm4iOiJleGFtcGxlIn0=" });

            Assert.AreEqual(0, result.Values.Count);
            CollectionAssert.AreEqual(new[] { 1 }, result.InvalidLineNumbers.ToArray());
        }
    }
}
