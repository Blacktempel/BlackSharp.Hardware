// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;
using BlackSharp.Hardware.Battery.Utilities;
using System.Globalization;

namespace BlackSharp.Hardware.Battery.Devices.Linux
{
    /// <summary>
    /// Provides the Linux battery device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class LinuxBatteryDevice : IBatteryDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxBatteryDevice"/> class.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="devicePath"/> is invalid.</exception>
        internal LinuxBatteryDevice(string devicePath)
        {
            DevicePath = string.IsNullOrWhiteSpace(devicePath)
                ? throw new ArgumentException("A power-supply sysfs path is required.", nameof(devicePath))
                : devicePath;

            BatteryTag = CreateBatteryTag(DevicePath);

            RefreshMetadata();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public uint BatteryTag { get; }

        /// <inheritdoc/>
        public double? ChargeLevel { get; private set; }

        /// <inheritdoc/>
        public bool IsChargeLevelEstimated => false;

        /// <inheritdoc/>
        public BatteryChemistry Chemistry { get; private set; }

        /// <inheritdoc/>
        public string ChemistryCode { get; private set; }

        /// <inheritdoc/>
        public string DevicePath { get; }

        /// <inheritdoc/>
        public BatteryInformation Information { get; private set; }

        /// <inheritdoc/>
        public bool IsAttached => !_disposed
                               && Directory.Exists(DevicePath)
                               && IsBattery(DevicePath)
                               && ReadInt64("present", 1) != 0;

        /// <inheritdoc/>
        public string Manufacturer { get; private set; }

        /// <inheritdoc/>
        public string Name { get; private set; }

        /// <inheritdoc/>
        public string SerialNumber { get; private set; }

        /// <inheritdoc/>
        public string UniqueID { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _disposed = true;
        }

        /// <inheritdoc/>
        public bool TryReadEstimatedTime(out uint seconds)
        {
            seconds = 0;

            if (!EnsureAttached())
            {
                return false;
            }

            var status = ReadText("status");

            // power_supply exposes different estimates depending on direction. Prefer the current estimate and use
            // the averaged variant only when the driver does not publish it.
            var attributeNames = status.Equals("Charging", StringComparison.OrdinalIgnoreCase)
                ? new[] { "time_to_full_now", "time_to_full_avg" }
                : new[] { "time_to_empty_now", "time_to_empty_avg" };

            foreach (var attributeName in attributeNames)
            {
                if (TryReadUInt32(attributeName, out seconds))
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool TryReadStatus(out BatteryStatus status)
        {
            // Build this snapshot from the sysfs values available in the current poll; missing optional files remain unset.
            status = default(BatteryStatus);

            ChargeLevel = null;

            if (!EnsureAttached())
            {
                return false;
            }

            RefreshMetadata();

            var statusText = ReadText("status");

            var capacity = ReadEnergyMilliwattHours("energy_now", "charge_now");
            var voltage  = TryReadInt64("voltage_now", out var voltageMicrovolts)
                ? ToUInt32(voltageMicrovolts / 1000)
                : BatteryNativeMethods.BatteryUnknownVoltage;
            var rate     = ReadRateMilliwatts(voltageMicrovolts, out var hasRate);

            if (hasRate)
            {
                var absoluteRate = rate == int.MinValue
                    ? int.MaxValue
                    : Math.Abs(rate);

                if (statusText.Equals("Charging", StringComparison.OrdinalIgnoreCase))
                {
                    rate = absoluteRate;
                }
                else if (statusText.Equals("Discharging", StringComparison.OrdinalIgnoreCase))
                {
                    rate = -absoluteRate;
                }
            }

            uint powerState = 0;

            if (statusText.Equals("Charging", StringComparison.OrdinalIgnoreCase))
            {
                powerState |= BatteryNativeMethods.BatteryPowerCharging
                            | BatteryNativeMethods.BatteryPowerOnLine;
            }
            else if (statusText.Equals("Discharging", StringComparison.OrdinalIgnoreCase))
            {
                powerState |= BatteryNativeMethods.BatteryPowerDischarging;
            }
            else if (statusText.Equals("Full", StringComparison.OrdinalIgnoreCase)
                  || statusText.Equals("Not charging", StringComparison.OrdinalIgnoreCase))
            {
                powerState |= BatteryNativeMethods.BatteryPowerOnLine;
            }

            if (TryReadInt64("capacity", out var chargeLevelPercent)
             && chargeLevelPercent >= 0
             && chargeLevelPercent <= 100)
            {
                ChargeLevel = chargeLevelPercent;

                if (chargeLevelPercent <= 5)
                {
                    powerState |= BatteryNativeMethods.BatteryPowerCritical;
                }
            }

            status = new BatteryStatus
            {
                PowerState = powerState,
                Capacity   = capacity,
                Voltage    = voltage,
                Rate       = hasRate ? rate : unchecked((int)BatteryNativeMethods.BatteryUnknownRate),
            };

            return capacity != BatteryNativeMethods.BatteryUnknownCapacity
                || ChargeLevel.HasValue
                || voltage  != BatteryNativeMethods.BatteryUnknownVoltage
                || hasRate
                || !string.IsNullOrWhiteSpace(statusText);
        }

        /// <inheritdoc/>
        public bool TryReadTemperature(out uint tenthsKelvin)
        {
            tenthsKelvin = 0;

            if (!EnsureAttached()
             || !TryReadInt64("temp", out var tenthsCelsius))
            {
                return false;
            }

            var value = tenthsCelsius + 2731.5;

            // Linux reports tenths of Celsius while the cross-platform battery contract follows the Windows API and
            // uses tenths of Kelvin.
            if (value < 0 || value > uint.MaxValue)
            {
                return false;
            }

            tenthsKelvin = checked((uint)Math.Round(value, MidpointRounding.AwayFromZero));

            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Determines whether battery.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsBattery(string path)
        {
            return ReadText(path, "type").Equals("Battery", StringComparison.OrdinalIgnoreCase);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates battery tag.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>A new battery tag instance.</returns>
        private static uint CreateBatteryTag(string path)
        {
            const uint OffsetBasis = 2166136261;
            const uint Prime       = 16777619;

            uint hash = OffsetBasis;

            foreach (var character in path ?? string.Empty)
            {
                hash ^= char.ToUpperInvariant(character);
                hash = unchecked(hash * Prime);
            }

            return hash == 0 ? 1u : hash;
        }

        /// <summary>
        /// Ensures attached.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool EnsureAttached()
        {
            return IsAttached;
        }

        /// <summary>
        /// Retrieves chemistry bytes.
        /// </summary>
        /// <param name="technology">The technology used by the operation.</param>
        /// <returns>The requested chemistry bytes entries.</returns>
        private static byte[] GetChemistryBytes(string technology)
        {
            // Normalize the sysfs chemistry label into the compact byte representation used by the cross-platform battery model.
            string code;

            if (technology.Equals("Li-ion"         , StringComparison.OrdinalIgnoreCase)
             || technology.Equals("Li-poly"        , StringComparison.OrdinalIgnoreCase)
             || technology.Equals("Lithium Ion"    , StringComparison.OrdinalIgnoreCase)
             || technology.Equals("Lithium Polymer", StringComparison.OrdinalIgnoreCase))
            {
                code = "LION";
            }
            else if (technology.Equals("NiMH", StringComparison.OrdinalIgnoreCase))
            {
                code = "NiMH";
            }
            else if (technology.Equals("NiCd", StringComparison.OrdinalIgnoreCase))
            {
                code = "NiCd";
            }
            else if (technology.Equals("LiFe", StringComparison.OrdinalIgnoreCase))
            {
                code = "LiFe";
            }
            else
            {
                code = string.Empty;
            }

            var bytes = new byte[4];

            for (int index = 0; index < code.Length && index < bytes.Length; ++index)
            {
                bytes[index] = (byte)code[index];
            }

            return bytes;
        }

        /// <summary>
        /// Reads energy milliwatt hours from the underlying device or platform.
        /// </summary>
        /// <param name="energyAttribute">The energy attribute used by the operation.</param>
        /// <param name="chargeAttribute">The charge attribute used by the operation.</param>
        /// <returns>The energy milliwatt hours value read from the underlying device or platform.</returns>
        private uint ReadEnergyMilliwattHours(string energyAttribute, string chargeAttribute)
        {
            // Prefer the kernel's energy value and round microwatt-hours to the public milliwatt-hour unit.
            if (TryReadInt64(energyAttribute, out var energyMicrowattHours)
             && energyMicrowattHours >= 0)
            {
                return ToUInt32(
                    energyMicrowattHours > long.MaxValue - 500
                        ? energyMicrowattHours / 1000
                        : (energyMicrowattHours + 500) / 1000);
            }

            // Charge-only drivers require a voltage to convert electrical charge into stored energy.
            if (!TryReadInt64(chargeAttribute, out var chargeMicroampereHours)
             || chargeMicroampereHours < 0)
            {
                return BatteryNativeMethods.BatteryUnknownCapacity;
            }

            if (!TryReadInt64("voltage_min_design", out var voltageMicrovolts)
             && !TryReadInt64("voltage_now", out voltageMicrovolts))
            {
                return BatteryNativeMethods.BatteryUnknownCapacity;
            }

            // Validate the product before applying the scaled and rounded charge-times-voltage conversion.
            if (voltageMicrovolts <= 0
             || chargeMicroampereHours > (long.MaxValue - 500000000) / voltageMicrovolts)
            {
                return BatteryNativeMethods.BatteryUnknownCapacity;
            }

            return ToUInt32((chargeMicroampereHours * voltageMicrovolts + 500000000) / 1000000000);
        }

        /// <summary>
        /// Reads rate milliwatts from the underlying device or platform.
        /// </summary>
        /// <param name="voltageMicrovolts">The voltage microvolts used by the operation.</param>
        /// <param name="succeeded">When this method returns, contains the succeeded result.</param>
        /// <returns>The rate milliwatts value read from the underlying device or platform.</returns>
        private int ReadRateMilliwatts(long voltageMicrovolts, out bool succeeded)
        {
            long rateMilliwatts;

            // Prefer the kernel's already normalized power value. Older drivers only expose current,
            // so derive power from voltage while guarding the multiplication against overflow.
            if (TryReadInt64("power_now", out var powerMicrowatts))
            {
                rateMilliwatts = powerMicrowatts / 1000;
            }
            else if (TryReadInt64("current_now", out var currentMicroamperes)
                  && voltageMicrovolts > 0
                  && currentMicroamperes != long.MinValue
                  && Math.Abs(currentMicroamperes) <= long.MaxValue / voltageMicrovolts)
            {
                rateMilliwatts = currentMicroamperes * voltageMicrovolts / 1000000000;
            }
            else
            {
                succeeded = false;

                return 0;
            }

            succeeded = true;

            // The public snapshot uses Int32 values; saturate unusual firmware readings instead of wrapping them.
            if (rateMilliwatts > int.MaxValue)
            {
                return int.MaxValue;
            }

            if (rateMilliwatts < int.MinValue)
            {
                return int.MinValue;
            }

            return (int)rateMilliwatts;
        }

        /// <summary>
        /// Reads Int64 from the underlying device or platform.
        /// </summary>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <param name="fallback">The fallback used by the operation.</param>
        /// <returns>The Int64 value read from the underlying device or platform.</returns>
        private long ReadInt64(string attributeName, long fallback)
        {
            return TryReadInt64(attributeName, out var value) ? value : fallback;
        }

        /// <summary>
        /// Reads text from the underlying device or platform.
        /// </summary>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <returns>The text value read from the underlying device or platform.</returns>
        private string ReadText(string attributeName)
        {
            return ReadText(DevicePath, attributeName);
        }

        /// <summary>
        /// Reads text from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <returns>The text value read from the underlying device or platform.</returns>
        private static string ReadText(string path, string attributeName)
        {
            try
            {
                var filePath = Path.Combine(path, attributeName);

                return File.Exists(filePath)
                     ? File.ReadAllText(filePath).Trim()
                     : string.Empty;
            }
            catch (IOException)
            {
                // A power_supply directory can disappear between enumeration and read during hot removal.
                return string.Empty;
            }
            catch (UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Refreshes metadata.
        /// </summary>
        private void RefreshMetadata()
        {
            var technology = ReadText("technology");
            var chemistry  = GetChemistryBytes(technology);

            ChemistryCode = BatteryValueDecoder.FormatChemistryCode(chemistry);
            Chemistry     = BatteryValueDecoder.DecodeChemistry(chemistry);
            Manufacturer  = ReadText("manufacturer");
            SerialNumber  = ReadText("serial_number");
            UniqueID      = SerialNumber;
            Name          = ReadText("model_name");

            if (string.IsNullOrWhiteSpace(Name))
            {
                // The sysfs directory name is stable enough to identify firmware that omits model_name.
                Name = Path.GetFileName(DevicePath);
            }

            // Some drivers expose energy directly, while charge-based devices require voltage conversion inside the
            // helper. Keep both alternatives normalized to milliwatt-hours in BatteryInformation.
            var designedCapacity = ReadEnergyMilliwattHours("energy_full_design", "charge_full_design");
            var fullCapacity     = ReadEnergyMilliwattHours("energy_full", "charge_full");
            var cycleCount       = TryReadUInt32("cycle_count", out var cycles) ? cycles : 0;

            Information = new BatteryInformation
            {
                Capabilities        = BatteryNativeMethods.BatterySystemBattery,
                Technology          = 1,
                Chemistry0          = chemistry[0],
                Chemistry1          = chemistry[1],
                Chemistry2          = chemistry[2],
                Chemistry3          = chemistry[3],
                DesignedCapacity    = designedCapacity,
                FullChargedCapacity = fullCapacity,
                CycleCount          = cycleCount,
            };
        }

        /// <summary>
        /// Attempts to read Int64.
        /// </summary>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadInt64(string attributeName, out long value)
        {
            return long.TryParse(ReadText(attributeName), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Attempts to read UInt32.
        /// </summary>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadUInt32(string attributeName, out uint value)
        {
            return uint.TryParse(ReadText(attributeName), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Processes to UInt32 for the Linux battery device component.
        /// </summary>
        /// <param name="value">The value to use for to UInt32.</param>
        /// <returns>The value produced by to UInt32.</returns>
        private static uint ToUInt32(long value)
        {
            if (value <= 0)
            {
                return value == 0 ? 0u : BatteryNativeMethods.BatteryUnknownCapacity;
            }

            return value >= uint.MaxValue
                 ? uint.MaxValue - 1
                 : (uint)value;
        }

        #endregion
    }
}
