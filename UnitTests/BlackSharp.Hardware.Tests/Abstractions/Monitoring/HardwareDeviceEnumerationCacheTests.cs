// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Monitoring;

namespace BlackSharp.Hardware.Tests.Abstractions.Monitoring
{
    /// <summary>
    /// Verifies the behavior of hardware device enumeration cache.
    /// </summary>
    [TestClass]
    public sealed class HardwareDeviceEnumerationCacheTests
    {
        #region Public

        /// <summary>
        /// Verifies that concurrent callers share enumeration and invalidation refreshes it.
        /// </summary>
        /// <returns>A task that completes when the test finishes.</returns>
        [TestMethod]
        public async Task ConcurrentCallersShareEnumerationAndInvalidationRefreshesIt()
        {
            // Arrange
            const int CallerCount = 8;

            var key     = Guid.NewGuid().ToString("N");
            var timeout = TimeSpan.FromSeconds(15);

            using var callersStarted     = new CountdownEvent(CallerCount);
            using var factoryEntered     = new ManualResetEventSlim();
            using var allowFactoryReturn = new ManualResetEventSlim();

            int enumerationCount = 0;

            IReadOnlyList<string> Enumerate()
            {
                if (Interlocked.Increment(ref enumerationCount) == 1)
                {
                    factoryEntered.Set();
                    allowFactoryReturn.Wait();
                }

                return new[] { "Device" };
            }

            // Act
            var calls = Enumerable.Range(0, CallerCount)
                .Select(_ => Task.Factory.StartNew(
                    () =>
                    {
                        callersStarted.Signal();

                        return HardwareDeviceEnumerationCache.GetOrCreate(key, Enumerate, int.MaxValue);
                    },
                    CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();

            try
            {
                Assert.IsTrue(callersStarted.Wait(timeout));
                Assert.IsTrue(factoryEntered.Wait(timeout));
            }
            finally
            {
                allowFactoryReturn.Set();
                await Task.WhenAll(calls);
            }

            // Assert
            Assert.AreEqual(1, enumerationCount);

            Assert.IsTrue(calls.All(call => call.Result.Single() == "Device"));

            HardwareDeviceEnumerationCache.Invalidate(key);
            HardwareDeviceEnumerationCache.GetOrCreate(key, Enumerate, int.MaxValue);

            Assert.AreEqual(2, enumerationCount);
        }

        #endregion
    }
}
