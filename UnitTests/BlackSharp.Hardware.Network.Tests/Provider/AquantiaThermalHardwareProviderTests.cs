// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Network.Provider;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Tests.Provider
{
    /// <summary>
    /// Verifies Atlantic-2 thermal discovery.
    /// </summary>
    [TestClass]
    public sealed class AquantiaThermalHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies independent discovery, refresh and PCI identity protection.
        /// </summary>
        [TestMethod]
        public void DiscoversAndRefreshesSinglePhysicalTemperature()
        {
            // Arrange
            using var backend = new ThermalBackend();
            using var device  = new DriverDevice(backend);

            var provider = new AquantiaThermalHardwareProvider(device);

            // Act
            var discovered = provider.DiscoverHardware();

            // Assert
            Assert.HasCount(1, discovered);

            var hardware = discovered[0];

            Assert.AreEqual(HardwareType.Network, hardware.HardwareType);
            Assert.AreEqual("Marvell", hardware.Manufacturer);
            Assert.AreEqual("AQC113C", hardware.Model);

            Assert.HasCount(1, hardware.Sensors);

            Assert.AreEqual(48D, hardware.Sensors[0].Value);

            // Act
            backend.Temperature = 53;

            hardware.Refresh();

            // Assert
            Assert.AreEqual(53D, hardware.Sensors[0].Value);

            Assert.IsTrue(((IHardwareRefreshStatus)hardware).LastRefreshSucceeded);

            Assert.AreEqual(AquantiaThermalPacket.PciAddressLookupIndex, backend.LastIndex);
            Assert.AreEqual(0x00000600U, backend.LastRequestedPciAddress);

            // Act
            backend.PciAddress = 0x00000700;

            hardware.Refresh();

            // Assert
            Assert.IsNull(hardware.Sensors[0].Value);

            Assert.IsFalse(((IHardwareRefreshStatus)hardware).LastRefreshSucceeded);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Returns one simulated supported adapter and no further indexes.
        /// </summary>
        private sealed class ThermalBackend : NativeHardwareBackend
        {
            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <summary>
            /// Gets or sets the simulated PCI bus/device/function address.
            /// </summary>
            public uint PciAddress { get; set; } = 0x00000600;

            /// <summary>
            /// Gets or sets the simulated Celsius value.
            /// </summary>
            public int Temperature { get; set; } = 48;

            /// <summary>
            /// Gets the last requested adapter selector.
            /// </summary>
            public uint LastIndex { get; private set; }

            /// <summary>
            /// Gets the last PCI address supplied to the native driver.
            /// </summary>
            public uint LastRequestedPciAddress { get; private set; }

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

                var packet = Marshal.PtrToStructure<AquantiaThermalPacket>(inputBuffer);

                LastIndex               = packet.Index;
                LastRequestedPciAddress = packet.PciAddress;

                if (packet.Index != 0 && packet.Index != AquantiaThermalPacket.PciAddressLookupIndex)
                {
                    return false;
                }

                packet.PciAddress         = PciAddress;
                packet.DeviceID           = 0x14C0;
                packet.TemperatureCelsius = Temperature;

                Marshal.StructureToPtr(packet, outputBuffer, false);

                bytesReturned = (uint)Marshal.SizeOf<AquantiaThermalPacket>();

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
