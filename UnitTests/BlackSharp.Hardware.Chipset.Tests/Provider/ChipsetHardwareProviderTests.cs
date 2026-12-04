// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Chipset.Hardware;
using BlackSharp.Hardware.Chipset.Provider;
using BlackSharp.Hardware.Chipset.Sensors;
using BlackSharp.Hardware.Localization;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Chipset.Tests.Provider
{
    /// <summary>
    /// Verifies PCH register decoding and Linux PCI-device selection.
    /// </summary>
    [TestClass]
    public sealed class ChipsetHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies both Intel PCH register layouts and rejection of an invalid modern sample.
        /// </summary>
        [TestMethod]
        public void PCHTemperatureLayoutsDecodeCorrectly()
        {
            // Arrange
            var legacy   = new CPUIntelPchTemperaturePacket { Route = 1, Raw = 170 };
            var modern   = new CPUIntelPchTemperaturePacket { Route = 2, Raw = 0x200u | 65u };
            var negative = new CPUIntelPchTemperaturePacket { Route = 2, Raw = 0x200u | 0x1D8u };
            var invalid  = new CPUIntelPchTemperaturePacket { Route = 2, Raw = 65 };

            // Act and assert
            Assert.AreEqual( 35D, ChipsetHardwareProvider.DecodeTemperature(legacy));
            Assert.AreEqual( 65D, ChipsetHardwareProvider.DecodeTemperature(modern));
            Assert.AreEqual(-40D, ChipsetHardwareProvider.DecodeTemperature(negative));

            Assert.IsNull(ChipsetHardwareProvider.DecodeTemperature(invalid));
        }

        /// <summary>
        /// Verifies that Windows discovery preserves the PCH identity until the driver stops reporting the device.
        /// </summary>
        [TestMethod]
        public void WindowsRediscoveryKeepsReadablePCHAndDropsUnavailablePCH()
        {
            // Arrange
            if (!PlatformOperatingSystem.IsWindows())
            {
                Assert.Inconclusive("This test exercises the Windows PCH packet path.");
            }

            var backend = new PchTemperatureBackend { Raw = 0x200u | 65u };

            using var driver = new DriverDevice(backend);

            var provider = new ChipsetHardwareProvider(driver);

            // Act
            var first = (IntelPchHardware)provider.DiscoverHardware().Single();
            var initialTemperature = first.Sensors.Single().Value;

            backend.Raw = 0x200u | 72u;
            var rediscovered = provider.RediscoverHardware().Single();

            first.Refresh();
            var updatedTemperature = first.Sensors.Single().Value;

            backend.Raw = null;
            first.Refresh();

            backend.Raw = 65U;
            var remaining = provider.RediscoverHardware();

            // Assert
            Assert.AreEqual("8086:7A04", first.Model);

            Assert.AreSame(first, rediscovered);

            Assert.AreEqual(65D, initialTemperature);
            Assert.AreEqual(72D, updatedTemperature);

            Assert.IsFalse(first.LastRefreshSucceeded);
            Assert.IsNull(first.Sensors.Single().Value);
            Assert.IsEmpty(remaining);
        }

        /// <summary>
        /// Verifies that the Linux temperature reader requests the proper register and handles an unavailable sample.
        /// </summary>
        [TestMethod]
        public void LinuxPWRMReaderRequestsOnlyTheTemperatureRegister()
        {
            // Arrange
            var backend = new PchTemperatureBackend { Raw = 0x200U | 68U };

            using var driver = new DriverDevice(backend);

            var provider = new ChipsetHardwareProvider(driver);

            // Act
            var temperature = provider.ReadLinuxTemperature();
            var request     = backend.PhysicalMemoryRequest;

            backend.Raw = null;
            var unavailable = provider.ReadLinuxTemperature();

            // Assert
            Assert.IsNotNull(request);

            Assert.AreEqual(DriverHardwareAccessSpace.PhysicalMemory, request.Value.Space);
            Assert.AreEqual(DriverHardwareAccessOperation.Read, request.Value.Operation);
            Assert.AreEqual(0xFE001560UL, request.Value.Address);
            Assert.AreEqual(0U, request.Value.Offset);
            Assert.AreEqual((byte)sizeof(uint), request.Value.Length);
            Assert.AreEqual(68D, temperature);

            Assert.IsNull(unavailable);
        }

        /// <summary>
        /// Verifies supported PCI-device selection with PCH sensor identity and temperature.
        /// </summary>
        [TestMethod]
        public void LinuxPCHDiscoveryFiltersUnsupportedPciDevices()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "blacksharp-pch-test-" + Guid.NewGuid().ToString("N"));

            var pch       = Path.Combine(root, "pch-device"  );
            var unrelated = Path.Combine(root, "other-device");

            Directory.CreateDirectory(pch);
            Directory.CreateDirectory(unrelated);

            try
            {
                File.WriteAllText(Path.Combine(pch, "vendor"), "0x8086\n");
                File.WriteAllText(Path.Combine(pch, "device"), "0x7a04\n");
                File.WriteAllText(Path.Combine(unrelated, "vendor"), "0x8086\n");
                File.WriteAllText(Path.Combine(unrelated, "device"), "0xffff\n");

                var source   = new FixedPchTemperatureSource { Temperature = 65D };
                var existing = new Dictionary<string, IntelPchHardware>(StringComparer.Ordinal);

                // Act
                var hardware = ChipsetHardwareProvider.DiscoverLinuxHardware(root, source, existing).Single();

                existing.Add(hardware.ID, hardware);
                source.Temperature = null;

                var rediscovered = ChipsetHardwareProvider.DiscoverLinuxHardware(root, source, existing).Single();
                var unreadable   = ChipsetHardwareProvider.DiscoverLinuxHardware(
                    root, source, new Dictionary<string, IntelPchHardware>(StringComparer.Ordinal));

                // Assert
                Assert.AreEqual("8086:7A04", hardware.Model);
                Assert.AreEqual(HardwareType.Chipset, hardware.HardwareType);
                Assert.AreEqual(65D, hardware.Sensors.Single().Value);
                Assert.AreSame(hardware, rediscovered);

                Assert.IsEmpty(unreadable);

                Assert.AreEqual(
                    HardwareIDUtilities.CombineSegments(hardware.ID, HardwareIDSegments.Sensor, HardwareSensorID.Temperature(nameof(SensorNameKey.Pch))),
                    hardware.Sensors.Single().ID);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies synthetic fixed-PWRM packets.
        /// </summary>
        private sealed class PchTemperatureBackend : NativeHardwareBackend
        {
            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <summary>
            /// Gets or sets the raw register value, or no value when the request should fail.
            /// </summary>
            public uint? Raw { get; set; }

            /// <summary>
            /// Gets the most recent synthetic physical-memory request.
            /// </summary>
            public DriverHardwareAccessPacket? PhysicalMemoryRequest { get; private set; }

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
                var packet = CPUIntelPchTemperaturePacket.Create();

                bytesReturned = 0;
                errorCode     = 0;

                if (inputBufferSize == Marshal.SizeOf<DriverHardwareAccessPacket>()
                 && outputBufferSize == inputBufferSize)
                {
                    var request = Marshal.PtrToStructure<DriverHardwareAccessPacket>(inputBuffer);

                    PhysicalMemoryRequest = request;

                    if (!Raw.HasValue)
                    {
                        errorCode = 31;

                        return false;
                    }

                    request.Value = Raw.Value;

                    Marshal.StructureToPtr(request, outputBuffer, false);
                    bytesReturned = outputBufferSize;

                    return true;
                }

                if (!Raw.HasValue || inputBufferSize != packet.Size || outputBufferSize != packet.Size)
                {
                    errorCode = 31;

                    return false;
                }

                packet.Raw      = Raw.Value;
                packet.Route    = 2;
                packet.DeviceID = 0x7A04;

                Marshal.StructureToPtr(packet, outputBuffer, false);
                bytesReturned = packet.Size;

                return true;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion
        }

        /// <summary>
        /// Supplies a fixed PCH temperature reading.
        /// </summary>
        private sealed class FixedPchTemperatureSource : IIntelPchTemperatureSource
        {
            #region Properties

            /// <summary>
            /// Gets the sample returned by the source.
            /// </summary>
            internal double? Temperature { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public double? ReadTemperature() => Temperature;

            #endregion
        }

        #endregion
    }
}
