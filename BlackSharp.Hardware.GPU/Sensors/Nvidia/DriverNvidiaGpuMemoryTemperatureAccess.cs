// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Provides the driver NVIDIA GPU memory temperature access implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class DriverNvidiaGpuMemoryTemperatureAccess :
        INvidiaGpuMemoryTemperatureAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverNvidiaGpuMemoryTemperatureAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverNvidiaGpuMemoryTemperatureAccess(DriverDevice device)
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
        public NvidiaGpuTemperatureReadResult ReadMemoryTemperatures(GPUPciAddress pciAddress, out NvidiaGpuMemoryTemperatureValues values)
        {
            values = null;

            // Address the GPU by segment, bus, device and function, then check the returned
            // sensor count against the packet capacity before creating the value container.
            if (pciAddress == null)
            {
                return NvidiaGpuTemperatureReadResult.Unavailable;
            }

            try
            {
                if (!_device.TryReadNvidiaGpuMemoryTemperatures(
                        pciAddress.Segment,
                        pciAddress.Bus,
                        pciAddress.Device,
                        pciAddress.Function,
                        out NvidiaGpuMemoryTemperaturePacket packet,
                        out var failure))
                {
                    return DriverNvidiaGpuTemperatureFailure.Classify(failure);
                }

                if (packet.Temperatures == null
                 || packet.SensorCount > NvidiaGpuMemoryTemperaturePacket.TemperatureCount)
                {
                    return NvidiaGpuTemperatureReadResult.Unavailable;
                }

                values = new NvidiaGpuMemoryTemperatureValues(packet.Topology, (int)packet.SensorCount, packet.Temperatures);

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
