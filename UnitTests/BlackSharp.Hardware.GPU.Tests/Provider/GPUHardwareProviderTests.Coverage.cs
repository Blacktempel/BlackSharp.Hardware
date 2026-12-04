// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.GPU.Detection;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Provider;
using BlackSharp.Hardware.GPU.Sensors;

namespace BlackSharp.Hardware.GPU.Tests.Provider
{
    /// <summary>
    /// Verifies GPU provider construction and resilient discovery paths.
    /// </summary>
    [DoNotParallelize]
    public sealed partial class GPUHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies public constructor overloads and argument validation.
        /// </summary>
        [TestMethod]
        public void ProviderConstructorsInitializeExpectedDependencies()
        {
            // Arrange
            var enumerator = new ScriptedEnumerator();

            _ = new GPUHardwareProvider();
            _ = new GPUHardwareProvider(new GPUHardwareProviderOptions());
            _ = new GPUHardwareProvider(enumerator);
            _ = new GPUHardwareProvider(enumerator, null);

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new GPUHardwareProvider((IGPUDeviceEnumerator)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new GPUHardwareProvider(enumerator, null, null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new GPUHardwareProvider((DriverDevice)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new GPUHardwareProvider((DriverDevice)null, new GPUHardwareProviderOptions()));
        }

        /// <summary>
        /// Verifies enumeration failures and reader failures do not escape discovery.
        /// </summary>
        [TestMethod]
        public void ProviderContainsEnumerationAndReaderFailures()
        {
            // Arrange
            var throwingEnumerator = new ScriptedEnumerator { Throw = true };
            var provider           = new GPUHardwareProvider(throwingEnumerator, new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(new EmptyReader()));

            // Act and assert
            Assert.IsEmpty(provider.DiscoverHardware());

            var readerFailure = new GPUHardwareProvider(
                new ScriptedEnumerator(CreateIdentity(0, 0x8086, 0x56A0)),
                new GPUHardwareProviderOptions(),
                new TestSensorReaderFactory(null));

            Assert.IsEmpty(readerFailure.DiscoverGPUHardware());
        }

        /// <summary>
        /// Verifies unknown-device filtering, adapter limits, and change events.
        /// </summary>
        [TestMethod]
        public void ProviderAppliesDiscoveryOptionsAndRaisesChanges()
        {
            // Arrange
            var unknownProvider = new GPUHardwareProvider(
                new ScriptedEnumerator(CreateIdentity(0, 0x1234, 0x5678)),
                new GPUHardwareProviderOptions { IncludeUnknownDatabaseDevices = false },
                new TestSensorReaderFactory(new EmptyReader()));

            // Act and assert
            Assert.IsEmpty(unknownProvider.DiscoverGPUHardware());

            var enumerator = new ScriptedEnumerator(
                CreateIdentity(0, 0x8086, 0x56A0),
                CreateIdentity(1, 0x1002, 0x744C));

            var provider = new GPUHardwareProvider(
                enumerator,
                new GPUHardwareProviderOptions { MaximumAdapters = 1 },
                new TestSensorReaderFactory(new EmptyReader()));

            int changeCount = 0;
            provider.HardwareChanged += (_, args) => ++changeCount;

            var hardware = provider.DiscoverGPUHardware();

            Assert.HasCount(1, hardware);
            Assert.HasCount(1, provider.Hardware);

            Assert.AreEqual(0, changeCount);

            enumerator.Identities = Array.Empty<GPUDeviceIdentity>();
            provider.DiscoverGPUHardware();

            Assert.IsEmpty(provider.Hardware);

            Assert.AreEqual(1, changeCount);
        }

        #endregion

        #region Private

        private static GPUDeviceIdentity CreateIdentity(int index, ushort vendorID, ushort deviceID)
        {
            return new GPUDeviceIdentity(
                index,
                vendorID,
                deviceID,
                null,
                null,
                null,
                new GPUPciAddress(0, (byte)(index + 1), 0, 0),
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData());
        }

        #endregion

        #region Nested Types

        sealed class EmptyReader : IGPUSensorReader
        {
            #region Public

            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return new GPULiveSensorSnapshot();
            }

            #endregion
        }

        sealed class ScriptedEnumerator : IGPUDeviceEnumerator
        {
            #region Constructor

            public ScriptedEnumerator(params GPUDeviceIdentity[] identities)
            {
                Identities = identities;
            }

            #endregion

            #region Properties

            public IReadOnlyList<GPUDeviceIdentity> Identities { get; set; }

            public bool Throw { get; set; }

            #endregion

            #region Public

            public IReadOnlyList<GPUDeviceIdentity> GetDisplayAdapters()
            {
                if (Throw)
                {
                    throw new InvalidOperationException();
                }

                return Identities;
            }

            #endregion
        }

        #endregion
    }
}
