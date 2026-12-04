// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of network model.
    /// </summary>
    [TestClass]
    public sealed class NetworkModelTests
    {
        #region Public

        /// <summary>
        /// Verifies that snapshot clone is independent and normalizes lists.
        /// </summary>
        [TestMethod]
        public void SnapshotCloneIsIndependentAndNormalizesLists()
        {
            // Arrange
            var snapshot = NetworkTestData.CreateSnapshot();

            snapshot.IsHiddenOrFilterInterface = true;
            snapshot.MACAddresses = new[]
            {
                " 00-11-22-33-44-55 ",
                "00-11-22-33-44-55",
                string.Empty,
            };

            // Act
            var clone = snapshot.Clone();

            snapshot.IPAddresses[0].Address = "changed";

            // Assert
            Assert.AreEqual(1                  , clone.MACAddresses.Count    );
            Assert.AreEqual("00-11-22-33-44-55", clone.MACAddresses[0]       );
            Assert.AreEqual("192.0.2.10"       , clone.IPAddresses[0].Address);

            Assert.AreNotSame(snapshot.IPAddresses[0], clone.IPAddresses[0]);

            Assert.IsTrue(clone.IsHiddenOrFilterInterface);
        }

        /// <summary>
        /// Verifies that provider options clone is independent.
        /// </summary>
        [TestMethod]
        public void ProviderOptionsCloneIsIndependent()
        {
            // Arrange
            var options = NetworkTestData.CreateOptions();

            options.IncludeLoopbackInterfaces          = true;
            options.IncludeTunnelInterfaces            = true;
            options.IncludeVirtualInterfaces           = false;
            options.IncludeInactiveInterfaces          = false;
            options.IncludeHiddenOrFilterInterfaces    = true;
            options.EnableHardwareChangeMonitoring     = true;
            options.HardwareChangeDebounceMilliseconds = 123;
            options.MaximumInterfaces                  = 4;

            // Act
            var clone = options.Clone();

            options.SensorLifecycleOptions.MissingValueRemovalThreshold = 99;

            // Assert
            Assert.IsTrue(clone.IncludeLoopbackInterfaces);
            Assert.IsTrue(clone.IncludeTunnelInterfaces);

            Assert.IsFalse(clone.IncludeVirtualInterfaces);
            Assert.IsFalse(clone.IncludeInactiveInterfaces);
            Assert.IsTrue(clone.IncludeHiddenOrFilterInterfaces);

            Assert.IsTrue(clone.EnableHardwareChangeMonitoring);

            Assert.AreEqual(123, clone.HardwareChangeDebounceMilliseconds                 );
            Assert.AreEqual(4  , clone.MaximumInterfaces                                  );
            Assert.AreEqual(0  , clone.SensorLifecycleOptions.MissingValueRemovalThreshold);

            Assert.AreNotSame(options.SensorLifecycleOptions, clone.SensorLifecycleOptions);
        }

        #endregion
    }
}
