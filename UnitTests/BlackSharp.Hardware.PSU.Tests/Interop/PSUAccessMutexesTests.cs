// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Mutexes;
using BlackSharp.Hardware.PSU.Interop;

namespace BlackSharp.Hardware.PSU.Tests.Interop
{
    /// <summary>
    /// Verifies the Corsair Link access guard when another thread owns the named mutex.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class PSUAccessMutexesTests
    {
        #region Public

        /// <summary>
        /// Checks that a failed mutex acquisition returns false with a null guard.
        /// </summary>
        /// <returns>A task that completes after contention times out and the owner has released its mutex.</returns>
        [TestMethod]
        [Timeout(10000)]
        public async Task ContendedCorsairMutexDoesNotReturnAnUnacquiredGuard()
        {
            // Arrange
            var mutexName = "BlackSharp.PSU.Tests." + Guid.NewGuid().ToString("N");

            using var contender = new WorldMutex(mutexName);
            using var acquired  = new ManualResetEventSlim();
            using var release   = new ManualResetEventSlim();

            // Hold the named mutex on another thread until the test releases it.
            var owner = Task.Run(() =>
            {
                using var mutex = new WorldMutex(mutexName);
                using var guard = new WorldMutexGuard(mutex);

                Assert.IsTrue(guard.IsLockAcquired);

                acquired.Set();

                Assert.IsTrue(release.Wait(8000));
            });

            try
            {
                Assert.IsTrue(acquired.Wait(3000));

                // Act and assert
                Assert.IsFalse(PSUAccessMutexes.TryAcquireCorsairLinkAccess(contender, out var guard));

                Assert.IsNull(guard);
            }
            finally
            {
                release.Set();

                await owner;
            }
        }

        #endregion
    }
}
