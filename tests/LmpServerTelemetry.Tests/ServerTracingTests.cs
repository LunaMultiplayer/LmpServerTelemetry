using System.Diagnostics;
using System.Net;

namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class ServerTracingTests
    {
        private const string PlayerNameTag = "lmp.player.name";

        private static readonly IPEndPoint EndpointA = new IPEndPoint(IPAddress.Loopback, 5001);
        private static readonly IPEndPoint EndpointB = new IPEndPoint(IPAddress.Loopback, 5002);

        private readonly List<Activity> _stopped = new List<Activity>();
        private ActivityListener _listener = null!;

        [TestInitialize]
        public void Setup()
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == TelemetryNames.ActivitySourceName,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = activity =>
                {
                    lock (_stopped)
                        _stopped.Add(activity);
                }
            };
            ActivitySource.AddActivityListener(_listener);
        }

        [TestCleanup]
        public void Cleanup() => _listener.Dispose();

        [TestMethod]
        public void PlayerName_IsOmittedByDefault()
        {
            var tracing = new ServerTracing(includePlayerNames: false);

            tracing.StartClientSession(EndpointA);
            tracing.EndClientSession(EndpointA, "Alice");

            var session = _stopped.Single(activity => activity.OperationName == "lmp.client.session");
            Assert.IsNull(session.GetTagItem(PlayerNameTag));
        }

        [TestMethod]
        public void PlayerName_IsTaggedWhenEnabled()
        {
            var tracing = new ServerTracing(includePlayerNames: true);

            tracing.StartClientSession(EndpointA);
            tracing.EndClientSession(EndpointA, "Alice");

            var session = _stopped.Single(activity => activity.OperationName == "lmp.client.session");
            Assert.AreEqual("Alice", session.GetTagItem(PlayerNameTag));
        }

        [TestMethod]
        public void EndingAnUnknownSession_ExportsNothing()
        {
            var tracing = new ServerTracing(includePlayerNames: true);

            tracing.EndClientSession(EndpointA, "Alice");

            Assert.AreEqual(0, _stopped.Count);
        }

        [TestMethod]
        public void EndingASessionTwice_ExportsItOnce()
        {
            var tracing = new ServerTracing(includePlayerNames: false);

            tracing.StartClientSession(EndpointA);
            tracing.EndClientSession(EndpointA, "Alice");
            tracing.EndClientSession(EndpointA, "Alice");

            Assert.AreEqual(1, _stopped.Count(activity => activity.OperationName == "lmp.client.session"));
        }

        [TestMethod]
        public void EndAllSessions_StopsEveryOpenSession()
        {
            var tracing = new ServerTracing(includePlayerNames: false);
            tracing.StartClientSession(EndpointA);
            tracing.StartClientSession(EndpointB);

            tracing.EndAllSessions();

            Assert.AreEqual(2, _stopped.Count(activity => activity.OperationName == "lmp.client.session"));
        }

        [TestMethod]
        public void EndAllSessions_LeavesNothingToEndLater()
        {
            var tracing = new ServerTracing(includePlayerNames: false);
            tracing.StartClientSession(EndpointA);
            tracing.EndAllSessions();

            tracing.EndClientSession(EndpointA, "Alice");

            Assert.AreEqual(1, _stopped.Count(activity => activity.OperationName == "lmp.client.session"));
        }

        [TestMethod]
        public void ServerStart_RecordsTheServerName()
        {
            var tracing = new ServerTracing(includePlayerNames: false);

            tracing.RecordServerStart("Test Server");

            var span = _stopped.Single(activity => activity.OperationName == "lmp.server.start");
            Assert.AreEqual("Test Server", span.GetTagItem("lmp.server.name"));
        }
    }
}
