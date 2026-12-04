// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Monitoring;

namespace BlackSharp.Hardware.Display.Tests.Monitoring
{
    /// <summary>
    /// Verifies that VCP reads are reused between ordinary display refreshes.
    /// </summary>
    [TestClass]
    public sealed class DisplayVCPQueryCacheTests
    {
        #region Public

        /// <summary>
        /// Reuses a cached query and invalidates it when the display disconnects.
        /// </summary>
        [TestMethod]
        public void StoredValuesAreReusedUntilDisplayIsRemoved()
        {
            // Arrange
            var cache = new DisplayVCPQueryCache();

            var original = new DisplayDeviceInfo
            {
                ID                   = "display-1",
                VCPBrightness        = 42,
                VCPBrightnessMaximum = 100,
                VCPPowerMode         = 1,
            };

            var refresh = new DisplayDeviceInfo { ID = original.ID };

            // Act and assert
            Assert.IsFalse(cache.TryApply(refresh));

            cache.Store(original);

            Assert.IsTrue(cache.TryApply(refresh));

            Assert.AreEqual(42u, refresh.VCPBrightness);
            Assert.AreEqual(100u, refresh.VCPBrightnessMaximum);
            Assert.AreEqual(1u, refresh.VCPPowerMode);

            cache.Remove(original.ID);
            Assert.IsFalse(cache.TryApply(refresh));
        }

        /// <summary>
        /// Does not reuse values when another physical monitor takes the same connector.
        /// </summary>
        [TestMethod]
        public void ChangedMonitorIdentityRequiresAnotherQuery()
        {
            // Arrange
            var cache = new DisplayVCPQueryCache();

            cache.Store(new DisplayDeviceInfo
            {
                ID             = "connector-1",
                ManufacturerID = "ABC",
                ProductCode    = 1,
                SerialNumber   = "old",
                VCPBrightness  = 42,
            });

            var replacement = new DisplayDeviceInfo
            {
                ID             = "connector-1",
                ManufacturerID = "ABC",
                ProductCode    = 2,
                SerialNumber   = "new",
            };

            // Act and assert
            Assert.IsFalse(cache.TryApply(replacement));

            Assert.IsNull(replacement.VCPBrightness);
        }

        #endregion
    }
}
