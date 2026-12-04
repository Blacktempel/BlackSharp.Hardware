// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Models;

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Provides the AMD PMT decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class AmdPmtDecoder
    {
        #region Public

        /// <summary>
        /// Retrieves supported layouts.
        /// </summary>
        /// <returns>The requested supported layouts entries.</returns>
        public static IReadOnlyList<AmdPmtLayoutInfo> GetSupportedLayouts()
        {
            return AmdPmtLayoutDatabase.GetLayouts();
        }

        /// <summary>
        /// Attempts to get layout.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="layout">When this method returns, contains the layout result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetLayout(uint version, out AmdPmtLayoutInfo layout)
        {
            return AmdPmtLayoutDatabase.TryGet(version, out layout);
        }

        /// <summary>
        /// Attempts to decode.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="table">The table used by the operation.</param>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryDecode(uint version, byte[] table, out AmdPmtSnapshot snapshot)
        {
            snapshot = null;

            // Layout selection is versioned because offsets and array lengths change between PMT
            // firmware generations; reject short tables before any indexed reads.
            if (table == null
             || !AmdPmtLayoutDatabase.TryGet(version, out var layout)
             || table.Length < layout.TableLength)
            {
                return false;
            }

            if (!TryReadValues(
                    table,
                    layout.SocTemperatureOffset,
                    layout.SocTemperatureCount,
                    true,
                    out var socTemperatures)
             || !TryReadValues(
                    table,
                    layout.CcdTemperatureOffset,
                    layout.CcdTemperatureCount,
                    true,
                    out var ccdTemperatures)
             || !TryReadValues(table, layout.L3PowerOffset        , layout.L3Count  , false, out var l3Powers        )
             || !TryReadValues(table, layout.L3TemperatureOffset  , layout.L3Count  , true , out var l3Temperatures  )
             || !TryReadValues(table, layout.L3ClockOffset        , layout.L3Count  , false, out var l3Clocks        )
             || !TryReadValues(table, layout.CorePowerOffset      , layout.CoreCount, false, out var corePowers      )
             || !TryReadValues(table, layout.CoreTemperatureOffset, layout.CoreCount, true , out var coreTemperatures)
             || !TryReadValues(table, layout.CoreClockOffset      , layout.CoreCount, false, out var coreClocks      )
             || !TryReadValues(table, layout.CoreVoltageOffset    , layout.CoreCount, false, out var coreVoltages    )
             || !TryReadScalarValues(table, AmdPmtScalarSensorDatabase.GetSensors(version), out var scalarValues)
               )
            {
                return false;
            }

            snapshot = new AmdPmtSnapshot(
                layout,
                socTemperatures,
                ccdTemperatures,
                l3Powers,
                l3Temperatures,
                l3Clocks,
                corePowers,
                coreTemperatures,
                coreClocks,
                coreVoltages,
                scalarValues);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read values.
        /// </summary>
        /// <param name="table">The table used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="values">When this method returns, contains the values result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadValues(byte[] table, int offset, int count, bool temperature, out IReadOnlyList<double?> values)
        {
            // Reject empty descriptors and ranges that would run beyond the PMT table before decoding packed samples.
            if (offset == 0 || count == 0)
            {
                values = Array.Empty<double?>();

                return true;
            }

            if (offset < 0 || count < 0 || offset > table.Length || count > (table.Length - offset) / sizeof(float))
            {
                values = Array.Empty<double?>();

                return false;
            }

            var result = new double?[count];

            // Decode each PMT float while rejecting non-finite and implausible sensor values.
            for (int index = 0; index < count; ++index)
            {
                var value = table.ToSingleLittleEndian(offset + index * sizeof(float));

                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    continue;
                }

                if (temperature)
                {
                    if (value <= -273.2f || value >= 273.2f || Math.Abs(value) < 0.1f)
                    {
                        continue;
                    }
                }
                else if (value <= 0)
                {
                    continue;
                }

                result[index] = value;
            }

            values = result;

            return true;
        }

        /// <summary>
        /// Reads the individually mapped scalar fields from a versioned AMD PM table.
        /// </summary>
        /// <param name="table">The PM table bytes.</param>
        /// <param name="sensors">The scalar descriptors for the table version.</param>
        /// <param name="values">Receives the decoded values in descriptor order.</param>
        /// <returns><see langword="true"/> when every descriptor lies within the table.</returns>
        private static bool TryReadScalarValues(byte[] table, IReadOnlyList<AmdPmtScalarSensorInfo> sensors, out IReadOnlyList<double?> values)
        {
            var result = new double?[sensors.Count];

            for (int index = 0; index < sensors.Count; ++index)
            {
                var sensor = sensors[index];

                if (sensor.TableIndex < 0 || sensor.TableIndex >= table.Length / sizeof(float))
                {
                    values = Array.Empty<double?>();

                    return false;
                }

                var value = table.ToSingleLittleEndian(sensor.TableIndex * sizeof(float));

                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    continue;
                }

                if (sensor.SensorType == SensorType.Temperature)
                {
                    if (value <= -273.2f || value >= 273.2f || Math.Abs(value) < 0.1f)
                    {
                        continue;
                    }
                }
                else if (value <= 0)
                {
                    continue;
                }

                result[index] = value;
            }

            values = result;

            return true;
        }

        #endregion
    }
}
