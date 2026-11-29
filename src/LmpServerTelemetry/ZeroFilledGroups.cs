using System.Diagnostics.Metrics;

namespace LmpServerTelemetry
{
    /// <summary>
    ///     Keeps reporting 0 for every group seen earlier that has no members now.
    ///     Without it the SDK keeps exporting a vanished group's last value, so "Players by version" never drops to 0.
    ///     Remembers at most <c>maxGroups</c> groups so a long-running server cannot grow the series count forever.
    /// </summary>
    internal sealed class ZeroFilledGroups
    {
        public const int DefaultMaxGroups = 200;

        private readonly object _gate = new object();
        private readonly int _maxGroups;
        private readonly Dictionary<string, KeyValuePair<string, object?>[]> _seen = new Dictionary<string, KeyValuePair<string, object?>[]>();
        private readonly Queue<string> _order = new Queue<string>();

        public ZeroFilledGroups(int maxGroups = DefaultMaxGroups)
        {
            if (maxGroups < 1) throw new ArgumentOutOfRangeException(nameof(maxGroups));
            _maxGroups = maxGroups;
        }

        public List<Measurement<int>> Apply(List<Measurement<int>> current)
        {
            lock (_gate)
            {
                var present = new HashSet<string>();
                foreach (var measurement in current)
                {
                    var tags = measurement.Tags.ToArray();
                    var key = KeyOf(tags);
                    present.Add(key);
                    Remember(key, tags);
                }

                var result = new List<Measurement<int>>(current);
                foreach (var group in _seen)
                {
                    if (!present.Contains(group.Key)) result.Add(new Measurement<int>(0, group.Value));
                }

                return result;
            }
        }

        private void Remember(string key, KeyValuePair<string, object?>[] tags)
        {
            if (_seen.ContainsKey(key)) return;

            _seen[key] = tags;
            _order.Enqueue(key);
            while (_seen.Count > _maxGroups) _seen.Remove(_order.Dequeue());
        }

        private static string KeyOf(KeyValuePair<string, object?>[] tags)
        {
            return string.Join("|", tags.Select(tag => tag.Key + "=" + tag.Value));
        }
    }
}
