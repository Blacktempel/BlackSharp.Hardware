// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.SuperIO.Models;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.SMBus
{
    /// <summary>
    /// Provides the SMBus super I/O hardware implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class SMBusSuperIOHardware :
        IHardware,
        IHardwareReportProvider,
        IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOHardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="reader">The reader used by the operation.</param>
        public SMBusSuperIOHardware(SMBusSuperIOChipDevice device, NuvotonNct75SMBusSensorReader reader)
            : this(device, reader, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOHardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public SMBusSuperIOHardware(
            SMBusSuperIOChipDevice device,
            NuvotonNct75SMBusSensorReader reader,
            SensorLifecycleOptions sensorLifecycleOptions)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));

            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly SMBusSuperIOChipDevice        _device;

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly NuvotonNct75SMBusSensorReader _reader;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection     _sensors;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.SuperIO;

        /// <inheritdoc/>
        public string ID => HardwareIDUtilities.CombineSegments(
            HardwareIDSegments.SuperIO,
            "SMBus",
            _device.ControllerIndex.ToString(CultureInfo.InvariantCulture),
            _device.Address.ToString("X2", CultureInfo.InvariantCulture));

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <inheritdoc/>
        public string Manufacturer => _device.Chip.Identity.VendorName;

        /// <inheritdoc/>
        public string Model => _device.Chip.Identity.ChipName;

        /// <inheritdoc/>
        public string Name => _device.Chip.Identity.ChipName;

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public string GetReport()
        {
            return SMBusSuperIOHardwareReportBuilder.Build(_device, _reader);
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            try
            {
                var readings = _reader.ReadSensors(_device);

                LastRefreshSucceeded = readings.Count > 0;

                SynchronizeSensors(readings);
            }
            catch
            {
                LastRefreshSucceeded = false;

                _sensors.MarkAllMissing();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes synchronize sensors for the SMBus super I/O hardware component.
        /// </summary>
        /// <param name="readings">The readings used by the operation.</param>
        private void SynchronizeSensors(IReadOnlyList<MainboardSensorReading> readings)
        {
            _sensors.Synchronize(readings, GetSensorID);
        }

        /// <summary>
        /// Retrieves sensor ID.
        /// </summary>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <returns>The requested sensor ID.</returns>
        private string GetSensorID(ISensor sensor)
        {
            if (sensor is MainboardSensorReading reading
             && string.IsNullOrWhiteSpace(sensor.ID))
            {
                return HardwareIDUtilities.CombineSegments(
                    ID,
                    sensor.SensorType.ToString(),
                    reading.Register.ToString("X2", CultureInfo.InvariantCulture));
            }

            return sensor.ID;
        }

        #endregion
    }
}
