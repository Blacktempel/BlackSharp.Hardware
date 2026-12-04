// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Battery.Devices;
using BlackSharp.Hardware.Battery.Devices.Logitech;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;
using BlackSharp.Hardware.Battery.Sensors;
using BlackSharp.Hardware.Battery.Utilities;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Battery.Hardware
{
    /// <summary>
    /// Provides the battery hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class BatteryHardware :
        IHardware,
        IHardwareRefreshStatus,
        IHardwareReportProvider,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BatteryHardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        internal BatteryHardware(IBatteryDevice device)
            : this(device, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BatteryHardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        internal BatteryHardware(IBatteryDevice device, SensorLifecycleOptions sensorLifecycleOptions)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));

            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);
            _ID      = CreateHardwareID(_device);

            _designedCapacity       = CreateSensor(nameof(DesignedCapacity      ), SensorNameKey.DesignedCapacity      , SensorType.Energy     , HardwareUnits.MilliwattHours);
            _fullChargedCapacity    = CreateSensor(nameof(FullChargedCapacity   ), SensorNameKey.FullyChargedCapacity  , SensorType.Energy     , HardwareUnits.MilliwattHours);
            _degradationLevel       = CreateSensor(nameof(DegradationLevel      ), SensorNameKey.DegradationLevel      , SensorType.Level      , HardwareUnits.Percent       );
            _chargeLevel            = CreateSensor(nameof(ChargeLevel           ), SensorNameKey.ChargeLevel           , SensorType.Level      , HardwareUnits.Percent       );
            _voltage                = CreateSensor(nameof(Voltage               ), SensorNameKey.Voltage               , SensorType.Voltage    , HardwareUnits.Volts         );
            _remainingCapacity      = CreateSensor(nameof(RemainingCapacity     ), SensorNameKey.RemainingCapacity     , SensorType.Energy     , HardwareUnits.MilliwattHours);
            _chargeDischargeCurrent = CreateSensor(nameof(ChargeDischargeCurrent), SensorNameKey.ChargeDischargeCurrent, SensorType.Current    , HardwareUnits.Amperes       );
            _chargeDischargeRate    = CreateSensor(nameof(ChargeDischargeRate   ), SensorNameKey.ChargeDischargeRate   , SensorType.Power      , HardwareUnits.Watts         );
            _remainingTime          = CreateSensor(nameof(RemainingTime         ), SensorNameKey.RemainingTimeEstimated, SensorType.Time       , HardwareUnits.Seconds       );
            _temperature            = CreateSensor(nameof(Temperature           ), SensorNameKey.BatteryTemperature    , SensorType.Temperature, HardwareUnits.Celsius       );

            _sensorCandidates =
            [
                _designedCapacity,
                _fullChargedCapacity,
                _degradationLevel,
                _remainingCapacity,
                _chargeLevel,
                _voltage,
                _chargeDischargeCurrent,
                _chargeDischargeRate,
                _remainingTime,
                _temperature,
            ];

            _information            = CreateInformation();
            _informationCultureName = HardwareLocalization.CurrentCulture.Name;

            SynchronizeSensors();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the absolute zero temperature in Celsius (absolute value; non-negative).
        /// </summary>
        private const double AbsoluteZeroCelsius = 273.15;

        /// <summary>
        /// Stores the charge discharge current state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _chargeDischargeCurrent;

        /// <summary>
        /// Stores the charge discharge rate state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _chargeDischargeRate;

        /// <summary>
        /// Stores the charge level state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _chargeLevel;

        /// <summary>
        /// Stores the degradation level state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _degradationLevel;

        /// <summary>
        /// Stores the designed capacity state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _designedCapacity;

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly IBatteryDevice            _device;

        /// <summary>
        /// Stores the full charged capacity state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _fullChargedCapacity;
        private readonly string                    _ID;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                    _informationSyncRoot = new();

        /// <summary>
        /// Stores the remaining capacity state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _remainingCapacity;

        /// <summary>
        /// Stores the remaining time state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _remainingTime;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores the fixed sensor candidate set shared by every refresh.
        /// </summary>
        private readonly ISensor[]                 _sensorCandidates;

        /// <summary>
        /// Stores the temperature state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _temperature;

        /// <summary>
        /// Stores the voltage state associated with this instance.
        /// </summary>
        private readonly BatterySensor             _voltage;

        /// <summary>
        /// Stores the known information entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareInformation> _information;

        /// <summary>
        /// Stores the information culture name state associated with this instance.
        /// </summary>
        private string                              _informationCultureName;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the charge discharge current.
        /// </summary>
        public double? ChargeDischargeCurrent { get; private set; }

        /// <summary>
        /// Gets or sets the charge discharge rate.
        /// </summary>
        public double? ChargeDischargeRate { get; private set; }

        /// <summary>
        /// Gets the charge level.
        /// </summary>
        public double? ChargeLevel => _chargeLevel.Value;

        /// <summary>
        /// Gets whether the current charge level is a voltage-based estimate.
        /// </summary>
        public bool IsChargeLevelEstimated => ChargeLevel.HasValue && _device.IsChargeLevelEstimated;

        /// <summary>
        /// Gets the chemistry.
        /// </summary>
        public BatteryChemistry Chemistry => _device.Chemistry;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <summary>
        /// Gets the degradation level.
        /// </summary>
        public double? DegradationLevel => _degradationLevel.Value;

        /// <summary>
        /// Gets the designed capacity.
        /// </summary>
        public double? DesignedCapacity => _designedCapacity.Value;

        /// <summary>
        /// Gets the full charged capacity.
        /// </summary>
        public double? FullChargedCapacity => _fullChargedCapacity.Value;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Battery;

        /// <inheritdoc/>
        public string ID => _ID;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_informationSyncRoot)
                {
                    var cultureName = HardwareLocalization.CurrentCulture.Name;

                    if (!StringComparer.Ordinal.Equals(_informationCultureName, cultureName))
                    {
                        _information            = CreateInformation();
                        _informationCultureName = cultureName;
                    }

                    return _information;
                }
            }
        }

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last refresh utc.
        /// </summary>
        public DateTime? LastRefreshUtc { get; private set; }

        /// <inheritdoc/>
        public string Manufacturer => _device.Manufacturer;

        /// <inheritdoc/>
        public string Model => Chemistry == BatteryChemistry.Unknown
            ? string.Empty
            : FormatLocalizedChemistry(Chemistry);

        /// <inheritdoc/>
        public string Name => _device.Name;

        /// <summary>
        /// Gets the remaining capacity.
        /// </summary>
        public double? RemainingCapacity => _remainingCapacity.Value;

        /// <summary>
        /// Gets the remaining time.
        /// </summary>
        public double? RemainingTime => _remainingTime.Value;

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public string SerialNumber => _device.SerialNumber;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <summary>
        /// Gets the temperature.
        /// </summary>
        public double? Temperature => _temperature.Value;

        /// <summary>
        /// Gets the voltage.
        /// </summary>
        public double? Voltage => _voltage.Value;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _device.Dispose();
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            var builder = new StringBuilder();

            builder.Append("Name: ").AppendLine(Name);
            builder.Append("Manufacturer: ").AppendLine(Manufacturer);

            if (!string.IsNullOrWhiteSpace(SerialNumber))
            {
                builder.Append("Serial Number: ").AppendLine(SerialNumber);
            }

            builder.Append("Chemistry: ").AppendLine(BatteryValueDecoder.FormatChemistry(Chemistry));

            if (_device is LogitechHidBatteryDevice logitech && !string.IsNullOrEmpty(logitech.BatteryProfileName))
            {
                builder.Append("Battery Calibration: ").AppendLine(logitech.BatteryProfileName);
            }

            var chargeLevel = IsChargeLevelEstimated ? "Charge Level (Estimated)" : "Charge Level";

            // Omit unavailable telemetry instead of rendering native sentinel values as real measurements.
            AppendNullable(builder, "Degradation Level"     , DegradationLevel   , "0.##" , " " + HardwareUnits.Percent       );
            AppendNullable(builder, "Designed Capacity"     , DesignedCapacity   , "0.##" , " " + HardwareUnits.MilliwattHours);
            AppendNullable(builder, "Fully-Charged Capacity", FullChargedCapacity, "0.##" , " " + HardwareUnits.MilliwattHours);
            AppendNullable(builder, "Remaining Capacity"    , RemainingCapacity  , "0.##" , " " + HardwareUnits.MilliwattHours);
            AppendNullable(builder, chargeLevel             , ChargeLevel        , "0.##" , " " + HardwareUnits.Percent       );
            AppendNullable(builder, "Voltage"               , Voltage            , "0.###", " " + HardwareUnits.Volts         );
            AppendNullable(builder, "Temperature"           , Temperature        , "0.##" , " " + HardwareUnits.Celsius       );

            if (RemainingTime.HasValue)
            {
                builder.Append("Remaining Time (Estimated): ").AppendLine(TimeSpan.FromSeconds(RemainingTime.Value).ToString("g", CultureInfo.InvariantCulture));
            }

            var rateLabel = GetChargeDischargeLabel(ChargeDischargeRate, "Charge Rate", "Discharge Rate", "Charge/Discharge Rate");
            var currentLabel = GetChargeDischargeLabel(
                ChargeDischargeRate,
                "Charge Current",
                "Discharge Current",
                "Charge/Discharge Current");

            AppendNullable(builder, rateLabel   , ChargeDischargeRate.HasValue ? Math.Abs(ChargeDischargeRate.Value) : (double? )null      , "0.#"  , " " + HardwareUnits.Watts  );
            AppendNullable(builder, currentLabel, ChargeDischargeCurrent.HasValue ? Math.Abs(ChargeDischargeCurrent.Value) : (double? )null, "0.###", " " + HardwareUnits.Amperes);

            return builder.ToString();
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            // Take one device reading and derive all public battery sensors from it so charge, rate, and lifetime share the same timestamp.
            bool readSucceeded = false;

            if (_device.TryReadStatus(out var status))
            {
                readSucceeded = true;

                UpdateStaticSensors();

                UpdateStatus(status);
            }
            else
            {
                _remainingCapacity.Value = null;
                _chargeLevel.Value       = null;
                _voltage.Value           = null;

                SetChargeDischargeValues(null);
            }

            if (_device.TryReadEstimatedTime(out var estimatedSeconds))
            {
                readSucceeded = true;
                _remainingTime.Value = estimatedSeconds == BatteryNativeMethods.BatteryUnknownTime
                    ? (double?)null
                    : estimatedSeconds;
            }
            else
            {
                _remainingTime.Value = null;
            }

            if (_device.TryReadTemperature(out var tenthsKelvin))
            {
                readSucceeded      = true;
                _temperature.Value = (tenthsKelvin / 10.0) - AbsoluteZeroCelsius;
            }
            else
            {
                _temperature.Value = null;
            }

            LastRefreshSucceeded = readSucceeded;
            LastRefreshUtc       = DateTime.UtcNow;

            SynchronizeSensors();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates hardware ID.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>A new hardware ID instance.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        internal static string CreateHardwareID(IBatteryDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.Battery,
                HardwareIDUtilities.SanitizeSegment(GetStableIDSegment(device)));
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes append nullable for the battery hardware component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to use for append nullable.</param>
        /// <param name="format">The format used by the operation.</param>
        /// <param name="suffix">The suffix used by the operation.</param>
        private static void AppendNullable(StringBuilder builder, string name, double? value, string format, string suffix)
        {
            if (!value.HasValue)
            {
                return;
            }

            builder.Append(name).Append(": ").Append(value.Value.ToString(format, CultureInfo.InvariantCulture)).AppendLine(suffix);
        }

        /// <summary>
        /// Creates information.
        /// </summary>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="value">The value to use for create information.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>A new information instance.</returns>
        private IHardwareInformation CreateInformation(
            HardwareTextKey nameKey,
            HardwareInformationKind kind,
            string value,
            string rawValue = "")
        {
            var invariantName = HardwareTextTranslation.GetInvariantText(nameKey);

            return new HardwareInformation(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Information, HardwareIDUtilities.SanitizeSegment(invariantName)),
                HardwareTextTranslation.GetText(nameKey),
                HardwareTextTranslation.GetText(HardwareTextKey.Battery),
                kind,
                value,
                rawValue);
        }

        /// <summary>
        /// Creates information.
        /// </summary>
        /// <returns>The newly created information entries.</returns>
        private IReadOnlyList<IHardwareInformation> CreateInformation()
        {
            // The tag identifies the battery slot even when no pack is attached. Remaining static
            // information is meaningful only for a currently attached pack.
            var information = new List<IHardwareInformation>
            {
                CreateInformation(
                    HardwareTextKey.BatteryTag,
                    HardwareInformationKind.Handle,
                    _device.BatteryTag.ToString(CultureInfo.InvariantCulture),
                    FormatHex(_device.BatteryTag)),
            };

            if (!_device.IsAttached)
            {
                return information;
            }

            information.Add(CreateInformation(
                HardwareTextKey.Chemistry,
                HardwareInformationKind.Enumeration,
                FormatLocalizedChemistry(_device.Chemistry),
                _device.ChemistryCode));
            information.Add(CreateInformation(
                HardwareTextKey.IsRechargeable,
                HardwareInformationKind.Boolean,
                HardwareTextTranslation.GetBoolean(_device.Information.Technology != 0),
                (_device.Information.Technology != 0).ToString()));
            information.Add(CreateInformation(
                HardwareTextKey.Capabilities,
                HardwareInformationKind.Flags,
                FormatCapabilities(_device.Information.Capabilities),
                FormatHex(_device.Information.Capabilities)));

            if (!string.IsNullOrWhiteSpace(_device.UniqueID))
            {
                information.Add(CreateInformation(HardwareTextKey.UniqueID, HardwareInformationKind.Identifier, _device.UniqueID));
            }

            if (_device.Information.CycleCount != BatteryNativeMethods.BatteryUnknownCapacity
             && _device.Information.CycleCount != 0)
            {
                information.Add(CreateInformation(
                    HardwareTextKey.CycleCount,
                    HardwareInformationKind.Integer,
                    _device.Information.CycleCount.ToString(CultureInfo.InvariantCulture),
                    FormatHex(_device.Information.CycleCount)));
            }

            return information;
        }

        /// <summary>
        /// Creates sensor.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>A new sensor instance.</returns>
        private BatterySensor CreateSensor(string id, SensorNameKey nameKey, SensorType sensorType, string unit)
        {
            return new BatterySensor(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, id),
                new LocalizedSensorName(nameKey),
                sensorType,
                unit);
        }

        /// <summary>
        /// Processes decode capacity for the battery hardware component.
        /// </summary>
        /// <param name="capacity">The capacity used by the operation.</param>
        /// <returns>The value produced by decode capacity.</returns>
        private static double? DecodeCapacity(uint capacity)
        {
            return capacity == BatteryNativeMethods.BatteryUnknownCapacity
                 ? (double?)null
                 : capacity;
        }

        /// <summary>
        /// Formats capabilities.
        /// </summary>
        /// <param name="capabilities">The capabilities used by the operation.</param>
        /// <returns>The formatted capabilities text.</returns>
        private static string FormatCapabilities(uint capabilities)
        {
            var values = new List<string>();

            // Capabilities is a bit field; report each independent property rather than treating combinations as an
            // unnamed enum value.
            if ((capabilities & BatteryNativeMethods.BatterySystemBattery) != 0)
            {
                values.Add(HardwareTextTranslation.GetText(HardwareTextKey.SystemBattery));
            }

            if ((capabilities & BatteryNativeMethods.BatteryCapacityRelative) != 0)
            {
                values.Add(HardwareTextTranslation.GetText(HardwareTextKey.RelativeCapacity));
            }

            if ((capabilities & BatteryNativeMethods.BatteryIsShortTerm) != 0)
            {
                values.Add(HardwareTextTranslation.GetText(HardwareTextKey.ShortTerm));
            }

            return values.Count == 0
                 ? HardwareTextTranslation.GetText(HardwareTextKey.None)
                 : string.Join(", ", values.ToArray());
        }

        /// <summary>
        /// Formats localized chemistry.
        /// </summary>
        /// <param name="chemistry">The chemistry used by the operation.</param>
        /// <returns>The formatted localized chemistry text.</returns>
        private static string FormatLocalizedChemistry(BatteryChemistry chemistry)
        {
            var key = chemistry switch
            {
                BatteryChemistry.LeadAcid           => HardwareTextKey.ChemistryLeadAcid,
                BatteryChemistry.NickelCadmium      => HardwareTextKey.ChemistryNickelCadmium,
                BatteryChemistry.NickelMetalHydride => HardwareTextKey.ChemistryNickelMetalHydride,
                BatteryChemistry.LithiumIon         => HardwareTextKey.ChemistryLithiumIon,
                BatteryChemistry.NickelZinc         => HardwareTextKey.ChemistryNickelZinc,
                BatteryChemistry.AlkalineManganese  => HardwareTextKey.ChemistryAlkalineManganese,
                _                                   => HardwareTextKey.Unknown,
            };

            return HardwareTextTranslation.GetText(key);
        }

        /// <summary>
        /// Formats hex.
        /// </summary>
        /// <param name="value">The value to use for format hex.</param>
        /// <returns>The formatted hex text.</returns>
        private static string FormatHex(uint value)
        {
            return StringUtilities.FormatHex(value);
        }

        /// <summary>
        /// Retrieves charge discharge label.
        /// </summary>
        /// <param name="rate">The rate used by the operation.</param>
        /// <param name="chargeLabel">The charge label used by the operation.</param>
        /// <param name="dischargeLabel">The discharge label used by the operation.</param>
        /// <param name="neutralLabel">The neutral label used by the operation.</param>
        /// <returns>The requested charge discharge label.</returns>
        private static string GetChargeDischargeLabel(double? rate, string chargeLabel, string dischargeLabel, string neutralLabel)
        {
            if (rate > 0)
            {
                return chargeLabel;
            }

            if (rate < 0)
            {
                return dischargeLabel;
            }

            return neutralLabel;
        }

        /// <summary>
        /// Retrieves charge discharge name key.
        /// </summary>
        /// <param name="rate">The rate used by the operation.</param>
        /// <param name="chargeKey">The charge key used by the operation.</param>
        /// <param name="dischargeKey">The discharge key used by the operation.</param>
        /// <param name="neutralKey">The neutral key used by the operation.</param>
        /// <returns>The requested charge discharge name key.</returns>
        private static SensorNameKey GetChargeDischargeNameKey(
            double? rate,
            SensorNameKey chargeKey,
            SensorNameKey dischargeKey,
            SensorNameKey neutralKey)
        {
            if (rate > 0)
            {
                return chargeKey;
            }

            if (rate < 0)
            {
                return dischargeKey;
            }

            return neutralKey;
        }

        /// <summary>
        /// Retrieves stable ID segment.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested stable ID segment.</returns>
        private static string GetStableIDSegment(IBatteryDevice device)
        {
            if (!string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return device.DevicePath;
            }

            if (!string.IsNullOrWhiteSpace(device.UniqueID))
            {
                return device.UniqueID;
            }

            if (!string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                return device.SerialNumber;
            }

            return device.Name;
        }

        /// <summary>
        /// Updates charge discharge values.
        /// </summary>
        /// <param name="rateWatts">The rate watts used by the operation.</param>
        private void SetChargeDischargeValues(double? rateWatts)
        {
            ChargeDischargeRate = rateWatts;

            // Direction is conveyed by the sensor name, while the displayed sensor magnitude remains positive.
            _chargeDischargeRate.Value = rateWatts.HasValue
                ? Math.Abs(rateWatts.Value)
                : (double?)null;

            if (rateWatts.HasValue && Voltage.HasValue && Math.Abs(Voltage.Value) > double.Epsilon)
            {
                // Battery APIs report signed power. Derive signed current through P = U * I and expose its magnitude
                // under the matching charge or discharge label.
                ChargeDischargeCurrent        = rateWatts.Value / Voltage.Value;
                _chargeDischargeCurrent.Value = Math.Abs(ChargeDischargeCurrent.Value);
            }
            else
            {
                ChargeDischargeCurrent        = null;
                _chargeDischargeCurrent.Value = null;
            }

            _chargeDischargeRate.SetName(GetChargeDischargeNameKey(
                rateWatts,
                SensorNameKey.ChargeRate,
                SensorNameKey.DischargeRate,
                SensorNameKey.ChargeDischargeRate));
            _chargeDischargeCurrent.SetName(GetChargeDischargeNameKey(
                rateWatts,
                SensorNameKey.ChargeCurrent,
                SensorNameKey.DischargeCurrent,
                SensorNameKey.ChargeDischargeCurrent));
        }

        /// <summary>
        /// Processes synchronize sensors for the battery hardware component.
        /// </summary>
        private void SynchronizeSensors()
        {
            UpdateStaticSensors();

            _sensors.Synchronize(_sensorCandidates);
        }

        /// <summary>
        /// Updates static sensors.
        /// </summary>
        private void UpdateStaticSensors()
        {
            if (_device.IsAttached)
            {
                _designedCapacity.Value    = DecodeCapacity(_device.Information.DesignedCapacity);
                _fullChargedCapacity.Value = DecodeCapacity(_device.Information.FullChargedCapacity);
                _degradationLevel.Value = BatteryValueDecoder.DecodeDegradationLevel(
                    _device.Information.DesignedCapacity,
                    _device.Information.FullChargedCapacity);
            }
            else
            {
                _designedCapacity.Value    = null;
                _fullChargedCapacity.Value = null;
                _degradationLevel.Value    = null;
            }
        }

        /// <summary>
        /// Updates status.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        private void UpdateStatus(BatteryStatus status)
        {
            // Native unknown sentinels must become null before any percentages or unit conversions are calculated.
            _remainingCapacity.Value = status.Capacity == BatteryNativeMethods.BatteryUnknownCapacity
                ? (double?)null
                : status.Capacity;

            // Peripheral batteries can report a percentage without exposing any physical energy capacity.
            var reportedChargeLevel = _device.ChargeLevel;

            _chargeLevel.SetName(_device.IsChargeLevelEstimated ? SensorNameKey.ChargeLevelEstimated : SensorNameKey.ChargeLevel);

            if (reportedChargeLevel is >= 0 and <= 100)
            {
                _chargeLevel.Value = reportedChargeLevel;
            }
            else
            {
                _chargeLevel.Value = _remainingCapacity.Value.HasValue
                                  && FullChargedCapacity.HasValue
                                  && FullChargedCapacity.Value > 0
                                       ? _remainingCapacity.Value * 100.0 / FullChargedCapacity.Value
                                       : (double?)null;
            }

            _voltage.Value = status.Voltage == BatteryNativeMethods.BatteryUnknownVoltage
                ? (double?)null
                : status.Voltage / 1000.0;

            if (unchecked((uint)status.Rate) == BatteryNativeMethods.BatteryUnknownRate)
            {
                SetChargeDischargeValues(null);
            }
            else
            {
                SetChargeDischargeValues(status.Rate / 1000.0);
            }
        }

        #endregion
    }
}
