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
            var key              = Guid.NewGuid().ToString("N");
            int enumerationCount = 0;

            IReadOnlyList<string> Enumerate()
            {
                Interlocked.Increment(ref enumerationCount);
                Thread.Sleep(50);

                return new[] { "Device" };
            }

            var calls = Enumerable.Range(0, 8)
                .Select(_ => Task.Run(() =>
                    HardwareDeviceEnumerationCache.GetOrCreate(key, Enumerate, int.MaxValue)))
                .ToArray();

            // Act
            await Task.WhenAll(calls);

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
