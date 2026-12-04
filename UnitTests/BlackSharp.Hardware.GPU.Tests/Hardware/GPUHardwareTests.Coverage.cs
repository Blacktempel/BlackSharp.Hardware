// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.GPU.Detection;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Hardware;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;

namespace BlackSharp.Hardware.GPU.Tests.Hardware
{
    /// <summary>
    /// Verifies less common GPU hardware construction, reporting, and control paths.
    /// </summary>
    public sealed partial class GPUHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies report provider-family names with a simulated telemetry reader.
        /// </summary>
        [TestMethod]
        public void HardwareReportsCoverProviderFamilies()
        {
            // Arrange
            var identity = CreateCoverageIdentity();

            // Check the provider-family report for each simulated database match.
            foreach (uint family in new uint[] { 12, 13, 37, 49, 61, 68, 69, 99 })
            {
                var entry = new GPUDeviceDatabaseEntry(0x8086, 0x56A0, 1, 2, 3, 4, family);
                var match = new GPUDeviceDatabaseMatch(entry, GPUDeviceDatabaseMatchKind.ExactDevice);

                using var hardware = new GPUHardware(identity, match, new EmptyReader());

                // Act
                var report = hardware.GetReport();

                // Assert
                StringAssert.Contains(report, "Provider Family:");
            }
        }

        /// <summary>
        /// Verifies successful fan-control refresh and mode/write delegation.
        /// </summary>
        [TestMethod]
        public void HardwareRefreshesAndDelegatesFanControls()
        {
            // Arrange
            var reader = new FanControlReader();

            using var hardware = new GPUHardware(CreateCoverageIdentity(), null, reader, true);

            hardware.RefreshFanControls();

            var control    = (IFanControl)hardware.Controls.Single();
            var controller = (IFanControlController)hardware;

            // Act and assert
            Assert.IsTrue(controller.TrySetAutomaticFanControl(control));
            Assert.IsTrue(controller.TrySetManualFanDutyPercent(control, 150));
            Assert.IsTrue(controller.TrySetFanControlMode(control, FanControlMode.Automatic));
            Assert.IsTrue(controller.TrySetFanControlMode(control, FanControlMode.ManualDuty));

            Assert.IsFalse(controller.TrySetFanControlMode(control, FanControlMode.Curve));
            Assert.IsFalse(controller.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(controller.TrySetAutomaticFanControl(null));

            Assert.AreEqual(42, reader.LastDuty);

            reader.ThrowOnControls = true;
            hardware.RefreshFanControls();
        }

        /// <summary>
        /// Verifies control cleanup for readers that provide sensor telemetry only.
        /// </summary>
        [TestMethod]
        public void HardwareClearsControlsWhenReaderHasNoFanControlSource()
        {
            // Arrange
            using var hardware = new GPUHardware(CreateCoverageIdentity(), null, new EmptyReader());

            // Act
            hardware.RefreshFanControls();

            // Assert
            Assert.IsEmpty(hardware.Controls);
        }

        #endregion

        #region Private

        private static GPUDeviceIdentity CreateCoverageIdentity()
        {
            return new GPUDeviceIdentity(
                0,
                0x8086,
                0x56A0,
                null,
                null,
                null,
                new GPUPciAddress(0, 3, 0, 0),
                "PCI\\VEN_8086&DEV_56A0",
                "Intel Arc",
                string.Empty,
                "Intel",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData { MemorySizeBytes = 8UL * 1024 * 1024 * 1024 });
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

        sealed class FanControlReader : IGPUSensorReader, IGPUFanControlSource
        {
            #region Fields

            readonly GPUFanControlChannel _control = new(
                "test",
                0,
                0,
                "gpu/control/fan/0",
                "Fan",
                "gpu/sensor/fan/0",
                true,
                true,
                false,
                "Experimental fan control")
            {
                CurrentDutyPercent = 42,
                CurrentMode        = FanControlMode.ManualDuty,
            };

            #endregion

            #region Properties

            public int LastDuty { get; private set; }

            public bool ThrowOnControls { get; set; }

            #endregion

            #region Public

            public IReadOnlyList<GPUFanControlChannel> GetFanControls(string hardwareID, Func<int, string> getFanSensorID, bool enableWrites)
            {
                if (ThrowOnControls)
                {
                    throw new InvalidOperationException();
                }

                return new[] { _control };
            }

            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return new GPULiveSensorSnapshot { CoreTemperature = 50 };
            }

            public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
            {
                return true;
            }

            public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
            {
                LastDuty = dutyPercent;

                return true;
            }

            #endregion
        }

        #endregion
    }
}
