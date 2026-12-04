// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads and decodes temperature data from DDR5 SPD hub registers.
    /// </summary>
    internal static class DDR5MemoryThermalReader
    {
        #region Fields

        /// <summary>
        /// Identifies the hub capability register.
        /// </summary>
        private const byte CapabilityRegister = 0x05;

        /// <summary>
        /// Identifies the hub temperature conversion enable register.
        /// </summary>
        private const byte EnableRegister = 0x1A;

        /// <summary>
        /// Identifies the hub high temperature limit register.
        /// </summary>
        private const byte HighLimitRegister = 0x1C;

        /// <summary>
        /// Identifies the hub low temperature limit register.
        /// </summary>
        private const byte LowLimitRegister = 0x1E;

        /// <summary>
        /// Identifies the hub critical high temperature limit register.
        /// </summary>
        private const byte CriticalHighLimitRegister = 0x20;

        /// <summary>
        /// Identifies the hub critical low temperature limit register.
        /// </summary>
        private const byte CriticalLowLimitRegister = 0x22;

        /// <summary>
        /// Identifies the hub temperature sample register.
        /// </summary>
        private const byte TemperatureRegister = 0x31;

        /// <summary>
        /// Identifies the hub thermal alarm status register.
        /// </summary>
        private const byte StatusRegister = 0x33;

        /// <summary>
        /// Defines the sensor resolution in degrees Celsius.
        /// The SPD5118 hub reports fixed 0.25°C resolution in its datasheet.
        /// </summary>
        internal const double TemperatureResolutionCelsius = 0.25;

        #endregion

        #region Internal

        /// <summary>
        /// Reads the hub capability, conversion mode, temperature limits and alarm status.
        /// </summary>
        /// <param name="result">Receives the configuration. Its capability fields supply the defaults if the capability read fails.</param>
        /// <param name="enabledWhenUnreadable">The enable state to use for a present sensor if the mode read fails.</param>
        /// <param name="access">The register access for the selected SPD hub.</param>
        internal static void Probe(
            MemoryVolatileData result,
            bool? enabledWhenUnreadable,
            IDDR5ThermalRegisterAccess access)
        {
            if (!access.TryReadByte(CapabilityRegister, out var capability))
            {
                return;
            }

            // Capability bit one advertises the integrated temperature sensor.
            if ((capability & 0x02) == 0)
            {
                result.HasThermalSensor     = false;
                result.ThermalSensorEnabled = false;
                return;
            }

            result.HasThermalSensor              = true;
            result.TemperatureResolutionCelsius  = TemperatureResolutionCelsius;
            result.ThermalSensorEnabled          = enabledWhenUnreadable;

            // The mode register is active-low. Zero means that conversions are enabled.
            if (access.TryReadByte(EnableRegister, out var enabled))
            {
                result.ThermalSensorEnabled = enabled == 0;
            }

            // Read each limit independently so one failed register does not hide the other limits.
            if (access.TryReadWord(HighLimitRegister, out var highLimit))
            {
                result.ThermalSensorHighLimitCelsius = SPDTemperatureConverter.ConvertTemperature(highLimit);
            }

            if (access.TryReadWord(LowLimitRegister, out var lowLimit))
            {
                result.ThermalSensorLowLimitCelsius = SPDTemperatureConverter.ConvertTemperature(lowLimit);
            }

            if (access.TryReadWord(CriticalHighLimitRegister, out var criticalHighLimit))
            {
                result.ThermalSensorCriticalHighLimitCelsius = SPDTemperatureConverter.ConvertTemperature(criticalHighLimit);
            }

            if (access.TryReadWord(CriticalLowLimitRegister, out var criticalLowLimit))
            {
                result.ThermalSensorCriticalLowLimitCelsius = SPDTemperatureConverter.ConvertTemperature(criticalLowLimit);
            }

            // Latched alarms can be read when active conversions are disabled.
            if (access.TryReadByte(StatusRegister, out var status))
            {
                result.ThermalSensorStatus = DecodeThermalSensorStatus(status).ToString();
            }
        }

        /// <summary>
        /// Reads a live temperature sample from the hub.
        /// </summary>
        /// <param name="result">Receives the raw and converted sample with its timestamp after a successful read.</param>
        /// <param name="access">The register access for the selected SPD hub.</param>
        internal static void ReadTemperature(MemoryVolatileData result, IDDR5ThermalRegisterAccess access)
        {
            if (access.TryReadWord(TemperatureRegister, out var raw))
            {
                result.RawTemperature     = raw;
                result.TemperatureCelsius = SPDTemperatureConverter.ConvertTemperature(raw);
                result.TimestampUtc       = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// Decodes the highest priority thermal alarm.
        /// </summary>
        /// <param name="status">The hub status byte.</param>
        /// <returns>The active thermal alarm, or the normal status.</returns>
        internal static ThermalSensorStatus DecodeThermalSensorStatus(byte status)
        {
            // Critical alarms take precedence when several bits are latched.
            if ((status & 0x04) != 0)
            {
                return ThermalSensorStatus.AboveCriticalHighLimit;
            }

            if ((status & 0x08) != 0)
            {
                return ThermalSensorStatus.BelowCriticalLowLimit;
            }

            if ((status & 0x01) != 0)
            {
                return ThermalSensorStatus.AboveHighLimit;
            }

            if ((status & 0x02) != 0)
            {
                return ThermalSensorStatus.BelowLowLimit;
            }

            return ThermalSensorStatus.Good;
        }

        #endregion
    }
}
