// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Reporting;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.SuperIO.SMBus
{
    /// <summary>
    /// Provides the SMBus super I/O hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SMBusSuperIOHardwareReportBuilder
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of register count.
        /// </summary>
        private const int RegisterCount    = 256;

        /// <summary>
        /// Defines the fixed register row width value used by this component.
        /// </summary>
        private const int RegisterRowWidth = 16;

        #endregion

        #region Public

        /// <summary>
        /// Processes build for the SMBus super I/O hardware report builder component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public static string Build(SMBusSuperIOChipDevice device, NuvotonNct75SMBusSensorReader reader)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            var builder = new StringBuilder();

            builder.AppendLine("SuperIO");

            AppendChip(builder, device, 1);

            AppendMappedReadings(builder, device, reader, 1);

            AppendRegisterDump(builder, device, reader, 1);

            return builder.ToString();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes append chip for the SMBus super I/O hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendChip(StringBuilder builder, SMBusSuperIOChipDevice device, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "SMBusChip"                                                                                                   );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(device.Chip.Index              ) + ": " + device.Chip.Index     .ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(device.ControllerIndex         ) + ": " + device.ControllerIndex.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Address: 0x"          + device.Address.ToString("X2", CultureInfo.InvariantCulture)                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(device.Chip.Identity.Vendor    ) + ": " + device.Chip.Identity.Vendor                                  );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(device.Chip.Identity.VendorName) + ": " + device.Chip.Identity.VendorName                              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Model: " + device.Chip.Identity.Chip                                                                         );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(device.Chip.Identity.ChipName  ) + ": " + device.Chip.Identity.ChipName                                );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "VendorIDRegister: 0x" + device.VendorID.ToString("X2", CultureInfo.InvariantCulture)                         );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ChipIDRegister: 0x"   + device.ChipID  .ToString("X2", CultureInfo.InvariantCulture)                         );
        }

        /// <summary>
        /// Processes append mapped readings for the SMBus super I/O hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendMappedReadings(
            StringBuilder builder,
            SMBusSuperIOChipDevice device,
            NuvotonNct75SMBusSensorReader reader,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "MappedReadings");

            // Sensor decoding is optional diagnostic work; record a provider failure in this section
            // without suppressing the register dump that follows.
            IReadOnlyList<MainboardSensorReading> readings;

            try
            {
                readings = reader.ReadSensors(device);
            }
            catch (Exception ex)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Failed: " + ex.GetType().Name + ": " + ex.Message);

                return;
            }

            if (readings.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(empty)");

                return;
            }

            // Render every mapped SMBus reading with its address, raw value and profile context.
            foreach (var reading in readings)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Reading"                                                                                            );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.SensorID  ) + ": " + reading.SensorID                                                   );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Name      ) + ": " + reading.Name                                                       );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.SensorType) + ": " + reading.SensorType                                                 );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "Register: 0x" + reading.Register.ToString("X4", CultureInfo.InvariantCulture)                         );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "RawValue: 0x" + reading.RawValue.ToString("X8", CultureInfo.InvariantCulture)                         );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Value     ) + ": " + SuperIOHardwareReportFormatting.FormatNullableNumber(reading.Value));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Unit      ) + ": " + reading.Unit                                                       );
            }
        }

        /// <summary>
        /// Processes append register dump for the SMBus super I/O hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendRegisterDump(
            StringBuilder builder,
            SMBusSuperIOChipDevice device,
            NuvotonNct75SMBusSensorReader reader,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "SMBusRegisters");

            SuperIOHardwareReportFormatting.AppendRegisterHeader(builder, indentationLevel + 1, RegisterRowWidth);

            // Render the complete 256-byte register space as fixed-width rows for easy datasheet comparison.
            for (int rowStart = 0; rowStart < RegisterCount; rowStart += RegisterRowWidth)
            {
                builder.Append(' ', Math.Max(0, indentationLevel + 1) * 2);
                builder.Append(rowStart.ToString("X2", CultureInfo.InvariantCulture));
                builder.Append(':');

                // Append each available register byte in the current SMBus dump row.
                for (int column = 0; column < RegisterRowWidth; ++column)
                {
                    var registerIndex = (byte)(rowStart + column);

                    builder.Append(' ');

                    if (reader.TryReadRegister(device, registerIndex, out var value))
                    {
                        builder.Append(value.ToString("X2", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        // Preserve the matrix shape when an individual SMBus transaction fails.
                        builder.Append("??");
                    }
                }

                builder.AppendLine();
            }
        }

        #endregion
    }
}
