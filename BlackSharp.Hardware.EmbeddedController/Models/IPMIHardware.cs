// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using System.Diagnostics;
using System.Globalization;

namespace BlackSharp.Hardware.EmbeddedController.Models
{
    /// <summary>
    /// Publishes local BMC readings as stable, read-only embedded-controller sensors.
    /// </summary>
    internal sealed class IPMIHardware : IHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes the hardware from a complete BMC identity and SDR inventory.
        /// </summary>
        /// <param name="reader">The initialized inventory and sensor reader.</param>
        /// <param name="mainboard">The mainboard display identity.</param>
        /// <param name="index">The native interface index.</param>
        /// <param name="identity">The standard BMC identity response.</param>
        /// <param name="options">The sensor lifecycle configuration.</param>
        public IPMIHardware(IPMIReader reader, MainboardIdentity mainboard, uint index, byte[] identity, IPMIHardwareProviderOptions options)
        {
            _reader    = reader;
            _mainboard = mainboard;
            _sensors   = new SensorLifecycleCollection(options.SensorLifecycleOptions);

            ID = HardwareIDUtilities.CombineSegments(HardwareIDSegments.EmbeddedController, "ipmi", index.ToString(CultureInfo.InvariantCulture));

            // The firmware minor revision is BCD; the IPMI revision stores the major number in its low nibble.
            _firmwareVersion = (identity[2] & 0x7F).ToString(CultureInfo.InvariantCulture) + "." + identity[3].ToString("X2", CultureInfo.InvariantCulture);
            _ipmiVersion     = (identity[4] & 0x0F).ToString(CultureInfo.InvariantCulture) + "." + (identity[4] >> 4).ToString(CultureInfo.InvariantCulture);
            _deviceID        = identity[0].ToString("X2", CultureInfo.InvariantCulture);

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Serializes inventory and reading changes on this hardware instance.
        /// </summary>
        private readonly object _sync = new();

        /// <summary>
        /// Maximum elapsed time before another BMC sensor request may begin.
        /// </summary>
        private static readonly TimeSpan RefreshBudget = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Stores the BMC protocol reader.
        /// </summary>
        private readonly IPMIReader _reader;

        /// <summary>
        /// Stores the detected mainboard identity.
        /// </summary>
        private readonly MainboardIdentity _mainboard;

        /// <summary>
        /// Maintains stable sensor instances and availability tracking.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores the formatted BMC firmware revision.
        /// </summary>
        private readonly string _firmwareVersion;

        /// <summary>
        /// Stores the formatted IPMI protocol revision.
        /// </summary>
        private readonly string _ipmiVersion;

        /// <summary>
        /// Stores the hexadecimal BMC device identifier.
        /// </summary>
        private readonly string _deviceID;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => string.IsNullOrWhiteSpace(_mainboard.ProductName) ? "IPMI" : _mainboard.ProductName;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.EmbeddedController;

        /// <inheritdoc/>
        public string Manufacturer => _mainboard.Manufacturer;

        /// <inheritdoc/>
        public string Model => "IPMI";

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                var category = HardwareTextTranslation.GetText(HardwareTextKey.General);

                return new IHardwareInformation[]
                {
                    new HardwareInformation(ID + "/firmware", HardwareTextTranslation.GetText(HardwareTextKey.FirmwareVersion),
                        category, HardwareInformationKind.Version, _firmwareVersion),
                    new HardwareInformation(ID + "/ipmi-version", "IPMI", category, HardwareInformationKind.Version, _ipmiVersion),
                    new HardwareInformation(ID + "/device-id", HardwareTextTranslation.GetText(HardwareTextKey.UniqueID),
                        category, HardwareInformationKind.Identifier, _deviceID),
                };
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            lock (_sync)
            {
                _reader.RefreshInventoryIfDue();

                var readings = new List<ISensor>();

                var  timer = Stopwatch.StartNew();
                bool transportAvailable = true;

                // Update every known sensor, retaining missing entries when transport failure or the time budget stops I/O.
                foreach (var descriptor in _reader.Descriptors)
                {
                    byte   raw   = 0;
                    double value = 0;

                    var valid = transportAvailable && timer.Elapsed < RefreshBudget
                             && _reader.TryReadSensor(descriptor, out raw, out value);

                    // One failed transport stops additional requests this pass; BMC completion errors affect only that sensor.
                    transportAvailable &= _reader.LastTransportSucceeded;

                    var localizedName = string.IsNullOrWhiteSpace(descriptor.Name)
                        ? new LocalizedSensorName(SensorNameKey.SensorNumber, descriptor.Number)
                        : LocalizedSensorName.FromDefaultText(descriptor.Name);

                    // Preserve unavailable readings as null for the sensor lifecycle state.
                    readings.Add(new MainboardSensorReading
                    {
                        SensorID      = HardwareIDUtilities.CombineSegments(ID,
                                          descriptor.Lun.ToString(CultureInfo.InvariantCulture),
                                          descriptor.Number.ToString(CultureInfo.InvariantCulture)),
                        LocalizedName = localizedName,
                        SensorType    = descriptor.SensorType,
                        Register      = descriptor.Number,
                        RawValue      = raw,
                        Value         = valid ? value : (double?)null,
                        Unit          = descriptor.Unit,
                    });
                }

                // Match readings by stable sensor ID and let the normal lifecycle policy handle stale or missing values.
                _sensors.Synchronize(readings);
            }
        }

        #endregion
    }
}
