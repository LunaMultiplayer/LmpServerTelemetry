using System.Diagnostics.Metrics;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Event counters and distributions for client activity, recorded from plugin hooks.
    ///     Message counters are tagged by message type, which is a small fixed set.
    /// </summary>
    internal sealed class ServerMetrics
    {
        private const string MessageTypeTag = "lmp.message.type";

        private static readonly double[] SessionDurationBucketsSeconds = { 30, 60, 300, 600, 1800, 3600, 7200, 14400, 28800 };

        private readonly Counter<long> _connects;
        private readonly Counter<long> _authentications;
        private readonly Counter<long> _disconnects;
        private readonly Counter<long> _messagesReceived;
        private readonly Counter<long> _messagesSent;
        private readonly Histogram<double> _sessionDuration;

        public ServerMetrics(Meter meter)
        {
            _connects = meter.CreateCounter<long>("lmp.client.connects", description: "Clients whose connection was accepted.");
            _authentications = meter.CreateCounter<long>("lmp.client.authentications", description: "Clients that completed the handshake.");
            _disconnects = meter.CreateCounter<long>("lmp.client.disconnects", description: "Clients that disconnected.");
            _messagesReceived = meter.CreateCounter<long>("lmp.messages.received", description: "Messages received from clients, by type.");
            _messagesSent = meter.CreateCounter<long>("lmp.messages.sent", description: "Messages sent to clients, by type.");
            _sessionDuration = meter.CreateHistogram(
                "lmp.session.duration",
                unit: "s",
                description: "How long clients stayed connected.",
                advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = SessionDurationBucketsSeconds });
        }

        public void RecordClientConnect() => _connects.Add(1);

        public void RecordClientAuthenticated() => _authentications.Add(1);

        public void RecordClientDisconnect(TimeSpan sessionDuration)
        {
            _disconnects.Add(1);
            _sessionDuration.Record(sessionDuration.TotalSeconds);
        }

        public void RecordMessageReceived(string messageType) => _messagesReceived.Add(1, new KeyValuePair<string, object?>(MessageTypeTag, messageType));

        public void RecordMessageSent(string messageType) => _messagesSent.Add(1, new KeyValuePair<string, object?>(MessageTypeTag, messageType));
    }
}
