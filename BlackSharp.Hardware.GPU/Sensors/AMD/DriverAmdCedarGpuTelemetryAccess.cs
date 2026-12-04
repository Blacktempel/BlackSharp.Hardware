// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.GPU.Models;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Retrieves AMD Cedar GPU telemetry through the native driver.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class DriverAmdCedarGpuTelemetryAccess : IAmdCedarGpuTelemetryAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a Cedar telemetry source with the specified driver device.
        /// </summary>
        /// <param name="device">The driver device used to read telemetry.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="device"/> is <see langword="null"/>.</exception>
        public DriverAmdCedarGpuTelemetryAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Provides read access to the Cedar GPU registers.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void ReadTelemetry(GPUPciAddress pciAddress, GPULiveSensorSnapshot snapshot)
        {
            try
            {
                if (_device.TryReadAmdCedarGpuTelemetry(
                        pciAddress.Segment,
                        pciAddress.Bus,
                        pciAddress.Device,
                        pciAddress.Function,
                        out var packet,
                        out _))
                {
                    snapshot.DispIOTemperature        = packet.DispIOTemperatureCelsius;
                    snapshot.ThermalDiodeTemperature = packet.ThermalDiodeTemperatureCelsius;
                    snapshot.CoreClock               = packet.EngineClockMegahertz;
                    snapshot.MemoryClock             = packet.MemoryClockMegahertz;

                    if (packet.FanPWMPercent is double fanPWM)
                    {
                        snapshot.SetFan(0, null, fanPWM);
                    }
                }
            }
            catch
            {
                // An unavailable driver leaves this telemetry snapshot empty.
            }
        }

        #endregion
    }
}
