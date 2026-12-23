// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Tests.Reading
{
    /// <summary>
    /// Verifies DDR5 telemetry decoding, cache reuse, and refresh across selectors.
    /// </summary>
    [TestClass]
    public sealed class DDR5TelemetryCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies all thermal alarm priorities and PMIC voltage selector mappings.
        /// </summary>
        [TestMethod]
        public void TelemetryDecoders_AllDefinedSelectorsAndStatuses_AreHandled()
        {
            // Act and assert
            foreach (var status in new byte[] { 0, 1, 2, 4, 8, 15 })
            {
                Assert.IsTrue(Enum.IsDefined(typeof(ThermalSensorStatus), DDR5MemoryModuleReader.DecodeThermalSensorStatus(status)));
            }

            var PMICLocation = new MemoryPMICLocation(1, 0x48, "PMIC")
                .WithValidatedProbeData(DDR5PMICType.PMIC5100, 0x12, 0x8A, 0x8C);

            foreach (var selector in new byte[] { 0, 2, 3, 5, 8, 9 })
            {
                Assert.IsTrue(DDR5MemoryModuleReader.TryCreatePMICVoltageTelemetry(
                    PMICLocation,
                    selector,
                    10,
                    out var telemetry));

                Assert.IsInstanceOfType<MemoryPMICTelemetryData>(telemetry);
            }

            Assert.IsFalse(DDR5MemoryModuleReader.TryCreatePMICVoltageTelemetry(PMICLocation, 7, 10, out var invalidTelemetry));
            Assert.IsNull(invalidTelemetry);

            Assert.AreEqual((byte)0x80, DDR5MemoryModuleReader.CreatePMICADCConfiguration(0));
            Assert.AreEqual((byte)0xC8, DDR5MemoryModuleReader.CreatePMICADCConfiguration(9));

            Assert.IsNotNull(DDR5MemoryModuleReader.CreatePMICTotalPowerTelemetry(PMICLocation, 8));

            var name = DDR5MemoryModuleReader.CreatePMICVoltageName("VDD");

            Assert.AreSame(name, DDR5MemoryModuleReader.CreatePMICTelemetryName(new MemoryPMICLocation(0, 0x48, "PMIC"), name));

            Assert.IsNotNull(DDR5MemoryModuleReader.CreatePMICTelemetryName(PMICLocation, name));

            StringAssert.Contains(DDR5MemoryModuleReader.CreatePMICSource(PMICLocation, "source"), "PMIC1");
        }

        /// <summary>
        /// Verifies all-channel and round-robin selector modes plus cache invalidation.
        /// </summary>
        [TestMethod]
        public void TelemetryCache_SelectionAppendingAndInvalidation_AreStable()
        {
            // Arrange
            var access       = new EmptyAccess();
            var allReader    = new DDR5MemoryModuleReader(access, new MemoryReaderOptions { PMICVoltageRefreshMode = MemoryPMICVoltageRefreshMode.AllChannels });
            var cyclicReader = new DDR5MemoryModuleReader(access, new MemoryReaderOptions { PMICVoltageRefreshMode = MemoryPMICVoltageRefreshMode.RoundRobin });
            var cache        = new PMICTelemetryCache();
            var PMICLocation = new MemoryPMICLocation(1, 0x48, "PMIC")
                .WithValidatedProbeData(DDR5PMICType.PMIC5100, 0x12, 0x8A, 0x8C);

            // Act and assert
            var allSelectors = allReader.GetVoltageSelectorsForCurrentCycle(cache, DDR5PMICType.PMIC5100);

            CollectionAssert.AreEqual(new byte[] { 0, 2, 3, 5, 8, 9 }, allSelectors);

            cache.NextVoltageSelectorIndex = -1;

            for (int index = 0; index < 7; ++index)
            {
                Assert.AreEqual(1, cyclicReader.GetVoltageSelectorsForCurrentCycle(cache, DDR5PMICType.PMIC5100).Length);
            }

            cache.NextVoltageSelectorIndex = 100;

            Assert.AreEqual((byte)0, cyclicReader.GetVoltageSelectorsForCurrentCycle(cache, DDR5PMICType.PMIC5100)[0]);

            foreach (var selector in new byte[] { 0, 2, 3, 5, 8, 9 })
            {
                cyclicReader.UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, selector, 10);
            }

            cyclicReader.UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, 7, 10);

            var values = new List<MemoryPMICTelemetryData>();
            cyclicReader.AppendCachedPMICVoltageTelemetry(cache, DDR5PMICType.PMIC5100, values);

            Assert.AreEqual(6, values.Count);

            cyclicReader.UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, 0, 0);
            cyclicReader.UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, 2, byte.MaxValue);

            cyclicReader.UpdateCachedPMICTotalPowerTelemetry(PMICLocation, cache, 8);
            cyclicReader.AppendCachedPMICTotalPowerTelemetry(cache, values);

            Assert.AreEqual(7, values.Count);

            cyclicReader.UpdateCachedPMICTotalPowerTelemetry(PMICLocation, cache, 0);
            cyclicReader.AppendCachedPMICTotalPowerTelemetry(cache, values);

            Assert.AreEqual(7, values.Count);

            var location = new MemoryModuleLocation(3, 4, 0x50, 0x18, 0x50);
            var key      = DDR5MemoryModuleReader.CreatePMICTelemetryCacheKey(location, PMICLocation);

            StringAssert.Contains(key, "3");

            var firstCache  = cyclicReader.GetPMICTelemetryCache(location, PMICLocation);
            var secondCache = cyclicReader.GetPMICTelemetryCache(location, PMICLocation);

            Assert.AreSame(firstCache, secondCache);
        }

        #endregion

        #region Private

        private sealed class EmptyAccess : IMemorySMBusAccess
        {
            #region Public

            public MemoryType GetSystemMemoryType()
            {
                return MemoryType.DDR5;
            }

            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure     = null;
                controllers = Array.Empty<MemorySMBusController>();

                return true;
            }

            public bool TryReadSMBus(
                uint controllerIndex,
                ushort address,
                ushort command,
                ushort length,
                MemorySMBusAccessKind accessKind,
                MemorySMBusTransferFlags flags,
                out byte[] data,
                out MemoryAccessError error)
            {
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
