namespace LmpServerTelemetry
{
    /// <summary>
    ///     Remembers the highest value observed, safely from any thread.
    ///     A compare-and-swap loop keeps concurrent connects from losing a higher peak.
    /// </summary>
    internal sealed class PeakTracker
    {
        private int _peak;

        public int Peak => Volatile.Read(ref _peak);

        public void Observe(int value)
        {
            int peak;
            while (value > (peak = Volatile.Read(ref _peak)))
            {
                if (Interlocked.CompareExchange(ref _peak, value, peak) == peak)
                    return;
            }
        }
    }
}
