// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Provides the driver NVIDIA GPU thermal register access implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class DriverNvidiaGpuThermalRegisterAccess : INvidiaGpuThermalRegisterAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverNvidiaGpuThermalRegisterAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverNvidiaGpuThermalRegisterAccess(DriverDevice device)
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
        public NvidiaGpuTemperatureReadResult ReadThermalRegisters(GPUPciAddress pciAddress, out NvidiaGpuThermalRegisterValues values)
        {
            values = default;

            // Thermal-register access is keyed by the complete PCI address. Validate the driver's
            // fixed packet before exposing any decoded temperatures to the sensor reader.
            if (pciAddress == null)
            {
                return NvidiaGpuTemperatureReadResult.Unavailable;
            }

            try
            {
                if (!_device.TryReadNvidiaGpuThermalRegisters(
                        pciAddress.Segment,
                        pciAddress.Bus,
                        pciAddress.Device,
                        pciAddress.Function,
                        out var packet,
                        out var failure))
                {
                    return DriverNvidiaGpuTemperatureFailure.Classify(failure);
                }

                values = new NvidiaGpuThermalRegisterValues(
                    packet.HotSpotRaw0,
                    packet.HotSpotRaw1,
                    packet.HotSpotRaw2,
                    packet.HotSpotRaw3,
                    packet.HotSpotRaw4,
                    packet.HotSpotRaw5);

                return NvidiaGpuTemperatureReadResult.Success;
            }
            catch
            {
                return NvidiaGpuTemperatureReadResult.Unavailable;
            }
        }

        #endregion
    }
}
