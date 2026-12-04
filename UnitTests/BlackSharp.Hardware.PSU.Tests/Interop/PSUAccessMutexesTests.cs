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
        /// Verifies that a competing thread fails to acquire an owned mutex.
        /// </summary>
        [TestMethod]
        [Timeout(10000)]
        public void ContendedCorsairMutexDoesNotReturnAnUnacquiredGuard()
        {
            // Arrange
            var mutexName = "BlackSharp.PSU.Tests." + Guid.NewGuid().ToString("N");

            using var owner     = new WorldMutex(mutexName);
            using var contender = new WorldMutex(mutexName);

            using (var ownerGuard = new WorldMutexGuard(owner))
            {
                Assert.IsTrue(ownerGuard.IsLockAcquired, "The test could not acquire the owner mutex.");

                // Run the competing attempt on a separate thread. The owner can reacquire its own mutex.
                var attempt = Task.Factory.StartNew(() =>
                {
                    // Act
                    var succeeded = PSUAccessMutexes.TryAcquireCorsairLinkAccess(contender, out var guard);

                    using (guard)
                    {
                        // Assert
                        Assert.IsFalse(succeeded);
                        Assert.IsNull(guard);
                    }
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

                attempt.GetAwaiter().GetResult();
            }

            // Act
            var acquiredAfterRelease = PSUAccessMutexes.TryAcquireCorsairLinkAccess(contender, out var releasedGuard);

            using (releasedGuard)
            {
                // Assert
                Assert.IsTrue(acquiredAfterRelease);
                Assert.IsNotNull(releasedGuard);
            }
        }

        #endregion
    }
}
