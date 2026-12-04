// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.ACPI.Sensors;

namespace BlackSharp.Hardware.ACPI.Windows
{
    /// <summary>
    /// Represents one firmware-defined ACPI thermal zone exposed by Windows.
    /// </summary>
    internal sealed class WindowsAcpiThermalHardware : IHardware, IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a thermal zone from its Windows device-interface path.
        /// </summary>
        /// <param name="driver">The driver used for kernel-mode temperature queries.</param>
        /// <param name="devicePath">The path of the ACPI thermal-zone interface.</param>
        public WindowsAcpiThermalHardware(DriverDevice driver, string devicePath)
        {
            _driver     = driver ?? throw new ArgumentNullException(nameof(driver));
            _devicePath = devicePath ?? throw new ArgumentNullException(nameof(devicePath));

            ID   = HardwareIDUtilities.CreatePathID("ACPI", "ThermalZone", devicePath);
            Name = GetZoneName(devicePath);

            _temperature = new ACPIThermalSensor(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, "Temperature"));

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the driver used for kernel-mode temperature queries.
        /// </summary>
        private readonly DriverDevice _driver;

        /// <summary>
        /// Stores the stable interface path used to read this zone.
        /// </summary>
        private readonly string _devicePath;

        /// <summary>
        /// Stores the temperature sensor exposed by this zone.
        /// </summary>
        private readonly ACPIThermalSensor _temperature;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.ACPI;

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <inheritdoc/>
        public string Manufacturer => string.Empty;

        /// <inheritdoc/>
        public string Model => "ACPI";

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => new ISensor[] { _temperature };

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            LastRefreshSucceeded = WindowsAcpiThermalReader.TryReadTemperature(_driver, _devicePath, out var celsius);

            _temperature.Value = LastRefreshSucceeded ? celsius : (double?)null;
        }

        #endregion

        #region Private

        /// <summary>
        /// Extracts the firmwares zone identifier from a Windows interface path.
        /// </summary>
        /// <param name="devicePath">The path to inspect.</param>
        /// <returns>An ACPI-prefixed zone name.</returns>
        private static string GetZoneName(string devicePath)
        {
            var parts = devicePath.Split('#');

            return parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2])
                ? "ACPI " + parts[2].ToUpperInvariant()
                : "ACPI";
        }

        #endregion
    }
}
