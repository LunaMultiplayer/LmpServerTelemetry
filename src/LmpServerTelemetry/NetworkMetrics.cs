using System.Diagnostics.Metrics;
using Server.Client;
using Server.Context;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Connection quality and traffic, read from the live client list on each export.
    ///     Byte totals add the final counts of disconnected clients, so the counters never decrease.
    /// </summary>
    internal sealed class NetworkMetrics
    {
        private readonly RetiredTraffic _retired = new RetiredTraffic();

        public NetworkMetrics(Meter meter)
        {
            meter.CreateObservableGauge("lmp.client.rtt.average", AverageRoundtripMilliseconds, unit: "ms", description: "Mean round-trip time across connected clients.");
            meter.CreateObservableGauge("lmp.client.rtt.max", MaxRoundtripMilliseconds, unit: "ms", description: "Highest round-trip time among connected clients.");
            meter.CreateObservableGauge("lmp.send_queue.depth", SendQueueDepth, description: "Outbound messages waiting to be sent to clients.");
            meter.CreateObservableGauge("lmp.send_queue.depth.max", MaxSendQueueDepth, description: "Longest outbound queue on any single client.");
            meter.CreateObservableCounter("lmp.network.sent", TotalSentBytes, unit: "By", description: "Bytes sent to clients, including protocol overhead.");
            meter.CreateObservableCounter("lmp.network.received", TotalReceivedBytes, unit: "By", description: "Bytes received from clients, including protocol overhead.");
        }

        public void RetireClient(ClientStructure client)
        {
            var statistics = client.Connection?.Statistics;
            if (statistics == null)
                return;

            _retired.Add(statistics.SentBytes, statistics.ReceivedBytes);
        }

        private static List<double> RoundtripMilliseconds() => ServerContext.Clients.Values
            .Select(client => client.Connection.AverageRoundtripTime * 1000.0)
            .Where(milliseconds => milliseconds > 0)
            .ToList();

        private static double AverageRoundtripMilliseconds()
        {
            var values = RoundtripMilliseconds();
            return values.Count == 0 ? 0 : values.Average();
        }

        private static double MaxRoundtripMilliseconds()
        {
            var values = RoundtripMilliseconds();
            return values.Count == 0 ? 0 : values.Max();
        }

        private static int SendQueueDepth() => ServerContext.Clients.Values.Sum(client => client.SendMessageQueue.Count);

        private static int MaxSendQueueDepth() => ServerContext.Clients.Values.Select(client => client.SendMessageQueue.Count).DefaultIfEmpty(0).Max();

        private long TotalSentBytes() =>
            _retired.SentBytes + ServerContext.Clients.Values.Sum(client => client.Connection.Statistics.SentBytes);

        private long TotalReceivedBytes() =>
            _retired.ReceivedBytes + ServerContext.Clients.Values.Sum(client => client.Connection.Statistics.ReceivedBytes);
    }
}
