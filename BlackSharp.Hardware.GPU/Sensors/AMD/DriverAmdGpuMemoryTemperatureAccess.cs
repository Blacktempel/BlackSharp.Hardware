// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.GPU.Models;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Provides the driver AMD GPU memory temperature access implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class DriverAmdGpuMemoryTemperatureAccess :
        IAmdGpuMemoryTemperatureAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverAmdGpuMemoryTemperatureAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverAmdGpuMemoryTemperatureAccess(DriverDevice device)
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
        public bool TryReadMemoryTemperatures(GPUPciAddress pciAddress, out AmdGpuMemoryTemperatureValues values)
        {
            values = null;

            // Address the GPU by segment, bus, device and function, then check the returned
            // sensor count against the packet capacity before creating the value container.
            if (pciAddress == null)
            {
                return false;
            }

            try
            {
                if (!_device.TryReadAmdGpuMemoryTemperatures(
                        pciAddress.Segment,
                        pciAddress.Bus,
                        pciAddress.Device,
                        pciAddress.Function,
                        out AmdGpuMemoryTemperaturePacket packet,
                        out _)
                 || packet.TemperatureRawValues == null
                 || packet.SensorCount > AmdGpuMemoryTemperaturePacket.TemperatureCount)
                {
                    return false;
                }

                values = new AmdGpuMemoryTemperatureValues(
                    packet.TableVersion,
                    packet.Family,
                    (int)packet.SensorCount,
                    packet.TemperatureRawValues);

                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }
}
