// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Nvidia
{
    /// <summary>
    /// Verifies NVIDIA connector monitoring through the raw I2C fallback.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class NvidiaGpuPowerConnectorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies endpoint discovery and per-pin electrical measurements.
        /// </summary>
        [TestMethod]
        public void ReaderPublishesConnectorPinMeasurements()
        {
            // Arrange
            var access   = new ScriptedI2CAccess();
            var reader   = new NvidiaGpuPowerConnectorReader(default, CreateIdentity(), access);
            var snapshot = new GPULiveSensorSnapshot();

            // Act and assert
            reader.Read(snapshot);

            Assert.HasCount(6, snapshot.PowerConnectorPinVoltages);
            Assert.HasCount(6, snapshot.PowerConnectorPinCurrents);
            Assert.HasCount(6, snapshot.PowerConnectorPinPowers);

            Assert.AreEqual(12.0 , snapshot.PowerConnectorPinVoltages[0]);
            Assert.AreEqual(2.0  , snapshot.PowerConnectorPinCurrents[0]);
            Assert.AreEqual(24.0 , snapshot.PowerConnectorPinPowers[0]  );
            Assert.AreEqual(144.0, snapshot.PowerConnectorTotalPower    );

            var readsAfterDiscovery = access.ReadCount;
            reader.Read(new GPULiveSensorSnapshot());

            Assert.IsTrue(access.ReadCount > readsAfterDiscovery);
        }

        /// <summary>
        /// Verifies failed endpoint discovery, invalidation backoff, and argument validation.
        /// </summary>
        [TestMethod]
        public void ReaderHandlesMissingAndInvalidatedEndpoints()
        {
            // Arrange
            var missing         = new ScriptedI2CAccess { SignatureAvailable = false };
            var missingReader   = new NvidiaGpuPowerConnectorReader(default, CreateIdentity(), missing);
            var missingSnapshot = new GPULiveSensorSnapshot();

            // Act and assert
            missingReader.Read(missingSnapshot);
            int readsAfterScan = missing.ReadCount;
            missingReader.Read(missingSnapshot);

            Assert.IsFalse(missingSnapshot.HasAnyValue);

            Assert.AreEqual(readsAfterScan, missing.ReadCount);

            var failing         = new ScriptedI2CAccess { FailMeasurements = true };
            var failingReader   = new NvidiaGpuPowerConnectorReader(default, CreateIdentity(), failing);
            var failingSnapshot = new GPULiveSensorSnapshot();

            failingReader.Read(failingSnapshot);
            readsAfterScan = failing.ReadCount;
            failingReader.Read(failingSnapshot);

            Assert.IsFalse(failingSnapshot.HasAnyValue);

            Assert.AreEqual(readsAfterScan, failing.ReadCount);

            Assert.ThrowsExactly<ArgumentNullException>(() => failingReader.Read(null));
        }

        #endregion

        #region Private

        private static GPUDeviceIdentity CreateIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x10DE,
                0x2684,
                null,
                null,
                null,
                new GPUPciAddress(0, 1, 0, 0),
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

        sealed class ScriptedI2CAccess : INvidiaGpuI2CAccess
        {
            #region Fields

            static readonly byte[] s_registerBases = { 0x94, 0x90, 0x8C, 0x88, 0x84, 0x80 };

            #endregion

            #region Properties

            public bool FailMeasurements { get; set; }

            public int ReadCount { get; private set; }

            public bool SignatureAvailable { get; set; } = true;

            #endregion

            #region Public

            public bool TryReadByte(GPUPciAddress pciAddress, byte route, byte deviceAddress, byte registerAddress, out byte value)
            {
                ++ReadCount;
                value = 0;

                if (!SignatureAvailable || route != 0 || deviceAddress != 0x29)
                {
                    return false;
                }

                if (registerAddress == 0x20)
                {
                    value = 0x15;

                    return true;
                }

                if (registerAddress == 0x21)
                {
                    value = 0x89;

                    return true;
                }

                if (FailMeasurements)
                {
                    return false;
                }

                foreach (byte registerBase in s_registerBases)
                {
                    if (registerAddress == registerBase)
                    {
                        value = 0x2E;

                        return true;
                    }

                    if (registerAddress == registerBase + 1)
                    {
                        value = 0xE0;

                        return true;
                    }

                    if (registerAddress == registerBase + 2)
                    {
                        value = 0x07;

                        return true;
                    }

                    if (registerAddress == registerBase + 3)
                    {
                        value = 0xD0;

                        return true;
                    }
                }

                return false;
            }

            #endregion
        }

        #endregion
    }
}
