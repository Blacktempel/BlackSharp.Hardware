// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.SMBus;

namespace BlackSharp.Hardware.SuperIO.Provider.SMBus
{
    /// <summary>
    /// Provides SMBus super I/O hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class SMBusSuperIOHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public SMBusSuperIOHardwareProvider(DriverDevice device)
            : this(device, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        public SMBusSuperIOHardwareProvider(DriverDevice device, SensorLifecycleOptions sensorLifecycleOptions)
            : this(new DriverSMBusAccess(device), sensorLifecycleOptions)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public SMBusSuperIOHardwareProvider(ISMBusAccess access)
            : this(access, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public SMBusSuperIOHardwareProvider(ISMBusAccess access, SensorLifecycleOptions sensorLifecycleOptions)
        {
            _reader = new NuvotonNct75SMBusSensorReader(access ?? throw new ArgumentNullException(nameof(access)));

            _sensorLifecycleOptions = sensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly NuvotonNct75SMBusSensorReader _reader;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleOptions        _sensorLifecycleOptions;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var result = new List<IHardware>();

            var devices = _reader.DiscoverDevices();

            // Wrap every discovered SMBus Super I/O device in its refreshable hardware model.
            foreach (var device in devices)
            {
                try
                {
                    var hardware = new SMBusSuperIOHardware(device, _reader, _sensorLifecycleOptions);

                    if (hardware.LastRefreshSucceeded)
                    {
                        result.Add(hardware);
                    }
                }
                catch
                {
                    // Skip only the SMBus chip that could not be initialized.
                }
            }

            return result;
        }

        #endregion
    }
}
