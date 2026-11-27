namespace LmpServerTelemetry.Tests
{
    [TestClass]
    public class PeakTrackerTests
    {
        [TestMethod]
        public void StartsAtZero()
        {
            Assert.AreEqual(0, new PeakTracker().Peak);
        }

        [TestMethod]
        public void HigherValue_RaisesThePeak()
        {
            var tracker = new PeakTracker();

            tracker.Observe(3);
            tracker.Observe(7);

            Assert.AreEqual(7, tracker.Peak);
        }

        [TestMethod]
        public void LowerValue_DoesNotLowerThePeak()
        {
            var tracker = new PeakTracker();

            tracker.Observe(7);
            tracker.Observe(2);

            Assert.AreEqual(7, tracker.Peak);
        }

        [TestMethod]
        public void NegativeValue_IsIgnored()
        {
            var tracker = new PeakTracker();

            tracker.Observe(-5);

            Assert.AreEqual(0, tracker.Peak);
        }

        [TestMethod]
        public void ConcurrentObservations_KeepTheHighestValue()
        {
            var tracker = new PeakTracker();

            Parallel.For(0, 10_000, value => tracker.Observe(value));

            Assert.AreEqual(9_999, tracker.Peak);
        }
    }
}
