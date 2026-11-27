namespace LmpServerTelemetry
{
    /// <summary>
    ///     Running total of bytes from clients that have already disconnected.
    ///     Added to live connection statistics so the exported counters never decrease.
    /// </summary>
    internal sealed class RetiredTraffic
    {
        private long _sentBytes;
        private long _receivedBytes;

        public long SentBytes => Interlocked.Read(ref _sentBytes);

        public long ReceivedBytes => Interlocked.Read(ref _receivedBytes);

        public void Add(long sentBytes, long receivedBytes)
        {
            Interlocked.Add(ref _sentBytes, sentBytes);
            Interlocked.Add(ref _receivedBytes, receivedBytes);
        }
    }
}
