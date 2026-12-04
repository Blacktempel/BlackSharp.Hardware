// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.API;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Synchronization;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Reads ChromeOS EC sensor data through the platform backend while sharing the process-wide EC mutex.
    /// </summary>
    internal sealed class DriverChromeOsEcAccess : IChromeOsEcAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes Linux access through the operating system's ChromeOS EC device.
        /// </summary>
        public DriverChromeOsEcAccess()
        {
        }

        /// <summary>
        /// Initializes access through an open hardware device.
        /// </summary>
        /// <param name="device">The open hardware device.</param>
        public DriverChromeOsEcAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the optional hardware device used by the Windows backend.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryReadSensorMemoryMap(out byte[] data)
        {
            data = Array.Empty<byte>();

            if (!DriverHardwareAccessMutexes.TryAcquireEmbeddedControllerAccess(out var guard))
            {
                return false;
            }

            using (guard)
            {
                return _device == null
                     ? DriverAPI.TryReadChromeOsEcSensorMemoryMap(out data, out _)
                     : _device  .TryReadChromeOsEcSensorMemoryMap(out data, out _);
            }
        }

        /// <inheritdoc/>
        public bool TryReadTemperatureSensorName(uint index, out string name)
        {
            name = string.Empty;

            if (!DriverHardwareAccessMutexes.TryAcquireEmbeddedControllerAccess(out var guard))
            {
                return false;
            }

            using (guard)
            {
                return _device == null
                    ? DriverAPI.TryReadChromeOsEcTemperatureSensorName(index, out name, out _)
                    : _device  .TryReadChromeOsEcTemperatureSensorName(index, out name, out _);
            }
        }

        #endregion
    }
}
