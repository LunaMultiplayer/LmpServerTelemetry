using System.Diagnostics.Metrics;

namespace LmpServerTelemetry.Tests
{
    internal sealed record RecordedMeasurement(string Instrument, double Value, IReadOnlyDictionary<string, object?> Tags);

    /// <summary>
    ///     Captures instruments and measurements published by one meter, using the same listener API the SDK uses.
    ///     Create it before the code under test so instruments created in constructors are seen.
    /// </summary>
    internal sealed class MeasurementCollector : IDisposable
    {
        private readonly object _gate = new object();
        private readonly MeterListener _listener = new MeterListener();
        private readonly List<Instrument> _instruments = new List<Instrument>();
        private readonly List<RecordedMeasurement> _measurements = new List<RecordedMeasurement>();

        public MeasurementCollector(Meter meter)
        {
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (!ReferenceEquals(instrument.Meter, meter))
                    return;

                lock (_gate)
                    _instruments.Add(instrument);

                listener.EnableMeasurementEvents(instrument);
            };

            _listener.SetMeasurementEventCallback<long>(OnLong);
            _listener.SetMeasurementEventCallback<int>(OnInt);
            _listener.SetMeasurementEventCallback<double>(OnDouble);
            _listener.Start();
        }

        public IReadOnlyList<Instrument> Instruments
        {
            get
            {
                lock (_gate)
                    return _instruments.ToList();
            }
        }

        public IReadOnlyList<RecordedMeasurement> Measurements
        {
            get
            {
                lock (_gate)
                    return _measurements.ToList();
            }
        }

        public IReadOnlyList<RecordedMeasurement> For(string instrumentName) =>
            Measurements.Where(measurement => measurement.Instrument == instrumentName).ToList();

        public void Dispose() => _listener.Dispose();

        private void OnLong(Instrument instrument, long value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state) =>
            Record(instrument, value, tags);

        private void OnInt(Instrument instrument, int value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state) =>
            Record(instrument, value, tags);

        private void OnDouble(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state) =>
            Record(instrument, value, tags);

        private void Record(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            var tagMap = new Dictionary<string, object?>();
            foreach (var tag in tags)
                tagMap[tag.Key] = tag.Value;

            lock (_gate)
                _measurements.Add(new RecordedMeasurement(instrument.Name, value, tagMap));
        }
    }
}
