// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.GPU.Models;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Provides the driver NVIDIA GPU I2C access implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class DriverNvidiaGpuI2CAccess :
        INvidiaGpuI2CAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverNvidiaGpuI2CAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverNvidiaGpuI2CAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryReadByte(
            GPUPciAddress pciAddress,
            byte route,
            byte deviceAddress,
            byte registerAddress,
            out byte value)
        {
            value = 0;

            if (pciAddress == null)
            {
                return false;
            }

            try
            {
                // Route the request by the full PCI address so multi-GPU systems reach the intended adapter.
                if (!_device.TryReadNvidiaGpuI2CByte(
                        pciAddress.Segment,
                        pciAddress.Bus,
                        pciAddress.Device,
                        pciAddress.Function,
                        route,
                        deviceAddress,
                        registerAddress,
                        out var packet,
                        out _))
                {
                    return false;
                }

                value = packet.Value;

                return true;
            }
            catch
            {
                // Driver availability can change during GPU reset or removal; surface that as a failed probe.
                return false;
            }
        }

        #endregion
    }
}
