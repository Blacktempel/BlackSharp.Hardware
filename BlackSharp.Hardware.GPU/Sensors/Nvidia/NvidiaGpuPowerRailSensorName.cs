// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Composes localized display names for NVIDIA power-monitor channels.
    /// </summary>
    internal static class NvidiaGpuPowerRailSensorName
    {
        #region Public

        /// <summary>
        /// Creates a name that identifies the rail, measurement and channel qualifiers.
        /// </summary>
        /// <param name="railID">The native rail ID.</param>
        /// <param name="channelIndex">The zero-based native channel index.</param>
        /// <param name="hasDuplicateRailID">Indicates that multiple channels have this rail ID.</param>
        /// <param name="isSummation">Indicates a summation channel.</param>
        /// <param name="isEstimated">Indicates an estimation channel.</param>
        /// <param name="measurementType">The electrical quantity reported by the sensor.</param>
        /// <returns>The localized rail sensor name.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="measurementType"/> is unsupported.</exception>
        public static LocalizedSensorName GetName(int railID, int channelIndex, bool hasDuplicateRailID, bool isSummation, bool isEstimated, SensorType measurementType)
        {
            var measurementName = measurementType switch
            {
                SensorType.Current => SensorNameKey.Current,
                SensorType.Power   => SensorNameKey.Power,
                SensorType.Voltage => SensorNameKey.Voltage,
                _                  => throw new ArgumentOutOfRangeException(nameof(measurementType)),
            };

            var label = GetRailLabel((NvidiaGpuPowerRail)railID);
            LocalizedSensorName name;

            // Keep native IDs and channel indices visible when there is no known rail label.
            if (label is null)
            {
                string hexadecimalID = "0x" + unchecked((uint)railID).ToString("X2", CultureInfo.InvariantCulture);
                name = new LocalizedSensorName(SensorNameKey.GpuPowerRailUnknown, hexadecimalID, channelIndex, measurementName);
            }
            else
            {
                var direction = railID switch
                {
                    (int)NvidiaGpuPowerRail.Msvdd                   => SensorNameKey.GpuPowerRailQuantity,
                    < (int)NvidiaGpuPowerRail.Connector12VHPWRInput => SensorNameKey.GpuPowerRailOutput,
                    _                                               => SensorNameKey.GpuPowerRailInput,
                };

                name = new LocalizedSensorName(direction, label, measurementName);

                if (hasDuplicateRailID)
                {
                    name = new LocalizedSensorName(SensorNameKey.GpuPowerRailChannel, name, channelIndex);
                }
            }

            if (isSummation)
            {
                name = new LocalizedSensorName(SensorNameKey.GpuPowerRailSum, name);
            }

            if (isEstimated)
            {
                name = new LocalizedSensorName(SensorNameKey.GpuPowerRailEstimated, name);
            }

            return name;
        }

        #endregion

        #region Private

        /// <summary>
        /// Maps known rail IDs to technical labels and localized descriptions.
        /// </summary>
        /// <param name="rail">The native rail ID.</param>
        /// <returns>The rail label, or <see langword="null"/> for an unspecified or unrecognized ID.</returns>
        private static LocalizedSensorName GetRailLabel(NvidiaGpuPowerRail rail)
        {
            return rail switch
            {
                NvidiaGpuPowerRail.CoreOutput or NvidiaGpuPowerRail.CoreInput                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailCore, "NVVDD"),
                NvidiaGpuPowerRail.Core1Input                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailCore, "NVVDD1"),
                NvidiaGpuPowerRail.Core2Input                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailCore, "NVVDD2"),
                NvidiaGpuPowerRail.MemoryOutput or NvidiaGpuPowerRail.MemoryInput                     => new LocalizedSensorName(SensorNameKey.GpuPowerRailMemory, "FBVDD"),
                NvidiaGpuPowerRail.MemoryQOutput or NvidiaGpuPowerRail.MemoryQInput                   => new LocalizedSensorName(SensorNameKey.GpuPowerRailMemory, "FBVDDQ"),
                NvidiaGpuPowerRail.MemoryAlternateQOutput or NvidiaGpuPowerRail.MemoryAlternateQInput => new LocalizedSensorName(SensorNameKey.GpuPowerRailMemory, "FBVDD_Q"),
                NvidiaGpuPowerRail.MemoryQGpuOutput                                                   => "FBVDDQ_GPU",
                NvidiaGpuPowerRail.MemoryQMemOutput                                                   => "FBVDDQ_MEM",
                NvidiaGpuPowerRail.PexVddOutput                                                       => "PEXVDD",
                NvidiaGpuPowerRail.A3V3Output                                                         => "A3V3",
                NvidiaGpuPowerRail.V3V3NvOutput                                                       => "3V3NV",
                NvidiaGpuPowerRail.TotalGpuOutput                                                     => SensorNameKey.GpuPowerRailTotal,
                NvidiaGpuPowerRail.SramOutput or NvidiaGpuPowerRail.SramInput                         => "SRAM",
                NvidiaGpuPowerRail.Msvdd                                                              => "MSVDD",
                NvidiaGpuPowerRail.Connector12VHPWRInput                                              => "12VHPWR",
                NvidiaGpuPowerRail.Pcie12V1Input                                                      => "PEX12V1",
                NvidiaGpuPowerRail.Pcie12VInput                                                       => "PCIe 12 V",
                NvidiaGpuPowerRail.Pcie3V3Input                                                       => "PCIe 3.3 V",
                NvidiaGpuPowerRail.BoardInput                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailBoard, 1),
                NvidiaGpuPowerRail.Board2Input                                                        => new LocalizedSensorName(SensorNameKey.GpuPowerRailBoard, 2),
                NvidiaGpuPowerRail.HighVoltage0Input                                                  => new LocalizedSensorName(SensorNameKey.GpuPowerRailHighVoltage, 0),
                NvidiaGpuPowerRail.HighVoltage1Input                                                  => new LocalizedSensorName(SensorNameKey.GpuPowerRailHighVoltage, 1),
                NvidiaGpuPowerRail.External8Pin0Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 8, 1),
                NvidiaGpuPowerRail.External8Pin1Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 8, 2),
                NvidiaGpuPowerRail.External8Pin2Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 8, 3),
                NvidiaGpuPowerRail.External8Pin3Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 8, 4),
                NvidiaGpuPowerRail.External8Pin4Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 8, 5),
                NvidiaGpuPowerRail.External8Pin5Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 8, 6),
                NvidiaGpuPowerRail.External6Pin0Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 6, 1),
                NvidiaGpuPowerRail.External6Pin1Input                                                 => new LocalizedSensorName(SensorNameKey.GpuPowerRailConnector, 6, 2),
                NvidiaGpuPowerRail.Misc0Input                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailMiscellaneous, 0),
                NvidiaGpuPowerRail.Misc1Input                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailMiscellaneous, 1),
                NvidiaGpuPowerRail.Misc2Input                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailMiscellaneous, 2),
                NvidiaGpuPowerRail.Misc3Input                                                         => new LocalizedSensorName(SensorNameKey.GpuPowerRailMiscellaneous, 3),
                NvidiaGpuPowerRail.UsbC0Input                                                         => "USB-C 1",
                NvidiaGpuPowerRail.UsbC1Input                                                         => "USB-C 2",
                NvidiaGpuPowerRail.Fan0Input                                                          => new LocalizedSensorName(SensorNameKey.FanNumber, 1),
                NvidiaGpuPowerRail.Fan1Input                                                          => new LocalizedSensorName(SensorNameKey.FanNumber, 2),
                NvidiaGpuPowerRail.PPSourceInput                                                      => "PP Source",
                NvidiaGpuPowerRail.PP3V3Input                                                         => "3.3 V PP",
                NvidiaGpuPowerRail.Main3V3Input                                                       => "3.3 V MAIN",
                NvidiaGpuPowerRail.AlwaysOn3V3Input                                                   => "3.3 V AON",
                _                                                                                     => null,
            };
        }

        #endregion
    }
}
