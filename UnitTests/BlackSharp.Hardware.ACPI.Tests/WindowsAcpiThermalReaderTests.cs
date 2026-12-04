// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.ACPI.Provider;
using BlackSharp.Hardware.ACPI.Sensors;
using BlackSharp.Hardware.ACPI.Windows;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.ACPI.Tests.Windows
{
    /// <summary>
    /// Verifies parsing and presentation of Windows ACPI thermal-zone readings.
    /// </summary>
    [TestClass]
    public sealed class WindowsAcpiThermalReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that Windows discovery does not report readable zones when no driver was supplied.
        /// </summary>
        [TestMethod]
        public void DefaultWindowsProviderDoesNotReportZonesWithoutADriver()
        {
            // Arrange
            if (!PlatformOperatingSystem.IsWindows())
            {
                Assert.Inconclusive("This test verifies the Windows provider routing.");
                return;
            }

            var provider = new ACPIHardwareProvider();

            // Act
            var hardware = provider.DiscoverHardware();

            // Assert
            Assert.IsEmpty(hardware);
        }

        /// <summary>
        /// Verifies that the driver-provided decikelvin value is converted to Celsius.
        /// </summary>
        [TestMethod]
        public void ConvertsDriverTemperatureToCelsius()
        {
            // Arrange
            const uint decikelvin = 3156;

            // Act
            var succeeded = WindowsAcpiThermalReader.TryConvertTemperature(decikelvin, out var celsius);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(42.45D, celsius, 0.000001D);
        }

        /// <summary>
        /// Verifies that absent, sentinel and implausible temperatures are rejected.
        /// </summary>
        [TestMethod]
        public void RejectsInvalidDriverTemperatures()
        {
            // Arrange
            const uint absent = 0;
            const uint sentinel = uint.MaxValue;

            // Act and assert
            Assert.IsFalse(WindowsAcpiThermalReader.TryConvertTemperature(absent, out _));
            Assert.IsFalse(WindowsAcpiThermalReader.TryConvertTemperature(sentinel, out _));
            Assert.IsFalse(WindowsAcpiThermalReader.TryConvertTemperature(1730, out _));
            Assert.IsFalse(WindowsAcpiThermalReader.TryConvertTemperature(4732, out _));
        }

        /// <summary>
        /// Verifies that a zone sensor uses the localized temperature name and Celsius unit.
        /// </summary>
        [TestMethod]
        public void ThermalZoneSensorUsesStandardTemperatureMetadata()
        {
            // Arrange
            var sensor = new ACPIThermalSensor("ACPI/ThermalZone/1/Sensor/Temperature");

            // Act
            sensor.Value = 42D;

            // Assert
            Assert.AreEqual(SensorType.Temperature, sensor.SensorType);
            Assert.AreEqual(HardwareUnits.Celsius, sensor.Unit);
            Assert.AreEqual(42D, sensor.Value);

            Assert.IsFalse(string.IsNullOrWhiteSpace(sensor.Name));
        }

        /// <summary>
        /// Verifies that an unreadable zone is skipped and a published zone clears a failed reading.
        /// </summary>
        [TestMethod]
        public void DiscoverySkipsUnreadableZonesAndRefreshClearsStaleTemperature()
        {
            // Arrange
            const string readable   = @"\\?\ACPI#ThermalZone#TZ00#{4afa3d51-74a7-11d0-be5e-00a0c9062857}";
            const string unreadable = @"\\?\ACPI#ThermalZone#TZ01#{4afa3d51-74a7-11d0-be5e-00a0c9062857}";

            using var backend = new ThermalZoneBackend(readable);
            using var driver  = new DriverDevice(backend);
            var provider      = new WindowsAcpiThermalHardwareProvider(driver);

            // Act
            var discovered = provider.DiscoverHardware(new[] { null, unreadable, readable });
            var zone       = (WindowsAcpiThermalHardware)discovered.Single();
            var initial    = zone.Sensors.Single().Value;

            backend.ReadingUnavailable = true;
            zone.Refresh();

            // Assert
            Assert.AreEqual("ACPI TZ00", zone.Name);
            Assert.AreEqual(HardwareType.ACPI, zone.HardwareType);
            Assert.AreEqual(42.45D, initial.GetValueOrDefault(), 0.000001D);

            Assert.IsFalse(zone.LastRefreshSucceeded);
            Assert.IsNull(zone.Sensors.Single().Value);
        }

        /// <summary>
        /// Verifies that a readable firmware zone produces a temperature-only device.
        /// </summary>
        [TestMethod]
        public void DiscoveryExposesSensorWithoutInventingDeviceIdentityOrControls()
        {
            // Arrange
            const string path = @"\\?\ACPI#ThermalZone#TZ00#{4afa3d51-74a7-11d0-be5e-00a0c9062857}";

            using var backend = new ThermalZoneBackend(path);
            using var driver  = new DriverDevice(backend);
            var provider      = new WindowsAcpiThermalHardwareProvider(driver);

            // Act
            var hardware = provider.DiscoverHardware(new[] { path }).Single();
            var sensor   = hardware.Sensors.Single();

            // Assert
            Assert.AreEqual("ACPI TZ00", hardware.Name);
            Assert.AreEqual("ACPI", hardware.Model);
            Assert.AreEqual(HardwareUnits.Celsius, sensor.Unit);

            Assert.IsEmpty(hardware.Information);
            Assert.IsEmpty(hardware.Controls);
            Assert.IsEmpty(hardware.SubHardware);

            Assert.AreEqual(string.Empty, hardware.Manufacturer);
            Assert.AreEqual(string.Empty, hardware.SerialNumber);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies a temperature for one synthetic ACPI zone.
        /// </summary>
        private sealed class ThermalZoneBackend : NativeHardwareBackend
        {
            #region Constructor

            /// <summary>
            /// Initializes the backend with the only readable device path.
            /// </summary>
            /// <param name="readablePath">The synthetic zone path that has a reading.</param>
            public ThermalZoneBackend(string readablePath)
            {
                _readablePath = readablePath;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Identifies the single readable zone.
            /// </summary>
            private readonly string _readablePath;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <summary>
            /// Gets or sets whether the backend should stop returning readings.
            /// </summary>
            public bool ReadingUnavailable { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                bytesReturned = 0;
                errorCode     = 0;

                if (ReadingUnavailable
                 || outputBufferSize < sizeof(uint)
                 || !string.Equals(Marshal.PtrToStringUni(inputBuffer), _readablePath, StringComparison.Ordinal))
                {
                    return false;
                }

                Marshal.WriteInt32(outputBuffer, 3156);
                bytesReturned = sizeof(uint);

                return true;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
