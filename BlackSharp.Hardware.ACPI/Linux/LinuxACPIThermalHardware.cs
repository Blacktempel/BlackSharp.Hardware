// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.ACPI.Sensors;

namespace BlackSharp.Hardware.ACPI.Linux
{
    /// <summary>
    /// Represents one Linux ACPI thermal zone and its current temperature.
    /// </summary>
    internal sealed class LinuxACPIThermalHardware : IHardware, IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a thermal zone from its sysfs directory.
        /// </summary>
        /// <param name="zonePath">The thermal-zone directory.</param>
        public LinuxACPIThermalHardware(string zonePath)
        {
            _zonePath = zonePath ?? throw new ArgumentNullException(nameof(zonePath));

            ID = HardwareIDUtilities.CreatePathID("ACPI", "ThermalZone", zonePath);
            Name = "ACPI " + Path.GetFileName(zonePath.TrimEnd(Path.DirectorySeparatorChar));

            _temperature = new ACPIThermalSensor(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, "Temperature"));

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the sysfs directory used for every temperature refresh.
        /// </summary>
        private readonly string _zonePath;

        /// <summary>
        /// Stores the current temperature sensor.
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
            LastRefreshSucceeded = LinuxACPIThermalReader.TryReadTemperature(_zonePath, out var celsius);

            _temperature.Value = LastRefreshSucceeded ? celsius : (double?)null;
        }

        #endregion
    }
}
