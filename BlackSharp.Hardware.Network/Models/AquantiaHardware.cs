// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Models;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using System.Globalization;

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Represents one Marvell/Aquantia Atlantic-2 network adapter with firmware telemetry.
    /// </summary>
    internal sealed class AquantiaHardware : IHardware, IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Creates hardware from its first successful driver reading.
        /// </summary>
        /// <param name="driver">The open hardware driver.</param>
        /// <param name="reading">The initial PCI identity and temperature.</param>
        public AquantiaHardware(DriverDevice driver, AquantiaThermalReading reading)
        {
            _driver     = driver ?? throw new ArgumentNullException(nameof(driver));
            _pciAddress = reading.PciAddress;

            Model = GetModelName(reading.DeviceID);
            Name = "Marvell AQtion " + Model;

            ID = HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.Network,
                "Aquantia",
                reading.PciAddress.ToString("X8", CultureInfo.InvariantCulture));

            _temperature = new AquantiaThermalSensor(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, "Temperature"))
            {
                Value = reading.TemperatureCelsius,
            };

            _sensors = new ISensor[] { _temperature };

            LastRefreshSucceeded = true;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Provides subsequent firmware temperature reads.
        /// </summary>
        private readonly DriverDevice _driver;

        /// <summary>
        /// Rejects a different device taking over the same enumeration index.
        /// </summary>
        private readonly uint _pciAddress;

        /// <summary>
        /// Contains the sensor exposed to consumers.
        /// </summary>
        private readonly IReadOnlyList<ISensor> _sensors;

        /// <summary>
        /// Stores the current temperature sensor.
        /// </summary>
        private readonly AquantiaThermalSensor _temperature;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Network;

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <inheritdoc/>
        public string Manufacturer => "Marvell";

        /// <inheritdoc/>
        public string Model { get; }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors;

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            LastRefreshSucceeded = _driver.TryReadAquantiaTemperatureByPciAddress(_pciAddress, out var reading, out _)
                                && reading.PciAddress == _pciAddress;

            _temperature.Value = LastRefreshSucceeded
                               ? reading.TemperatureCelsius
                               : (double?)null;
        }

        #endregion

        #region Private

        /// <summary>
        /// Maps a supported PCI device ID to its product identifier.
        /// </summary>
        /// <param name="deviceID">The PCI device identifier.</param>
        /// <returns>The model identifier reported in hardware metadata.</returns>
        private static string GetModelName(ushort deviceID)
        {
            return deviceID switch
            {
                0x00C0 => "AQC113",
                0x04C0 => "AQC113",
                0x11C0 => "AQC116C",
                0x12C0 => "AQC115C",
                0x14C0 => "AQC113C",
                0x34C0 => "AQC113CA",
                0x93C0 => "AQC114CS",
                0x94C0 => "AQC113CS",
                _      => "Atlantic-2",
            };
        }

        #endregion
    }
}
