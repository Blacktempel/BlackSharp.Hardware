// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.EmbeddedController.Reporting
{
    /// <summary>
    /// Provides the embedded controller hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class EmbeddedControllerHardwareReportBuilder
    {
        #region Public

        /// <summary>
        /// Processes build for the embedded controller hardware report builder component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="chip"/> is <see langword="null"/>.
        /// </exception>
        public static string Build(MainboardChipDevice chip, EmbeddedControllerReader reader)
        {
            if (chip == null)
            {
                throw new ArgumentNullException(nameof(chip));
            }

            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            // Keep chip discovery metadata and the mapped live readings together so reports can explain both how the
            // controller was addressed and how its raw channels were interpreted.
            var builder = new StringBuilder();

            builder.AppendLine("EmbeddedController");

            AppendChip(builder, chip, 1);

            AppendMappedReadings(builder, chip, reader, 1);

            return builder.ToString();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes append chip for the embedded controller hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendChip(StringBuilder builder, MainboardChipDevice chip, int indentationLevel)
        {
            var info = chip.Info;

            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "Chip"                                                                                                         );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(chip.Index              ) + ": " + chip.Index.ToString(CultureInfo.InvariantCulture)                    );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(chip.Identity.Vendor    ) + ": " + chip.Identity.Vendor                                                 );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(chip.Identity.VendorName) + ": " + FormatText(chip.Identity.VendorName)                                 );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Model: "                        + chip.Identity.Chip                                                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(chip.Identity.ChipName  ) + ": " + FormatText(chip.Identity.ChipName  )                                 );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RawChipID: 0x"                  + info.RawChipID                 .ToString("X8", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RawRevision: 0x"                + info.RawRevision               .ToString("X8", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(info.Flags              ) + ": " + info.Flags                                                           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(info.AccessKind         ) + ": " + info.AccessKind                                                      );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ConfigIndexPort: 0x"            + info.ConfigIndexPort           .ToString("X4", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ConfigDataPort: 0x"             + info.ConfigDataPort            .ToString("X4", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeIndexPort: 0x"           + info.RuntimeIndexPort          .ToString("X4", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeDataPort: 0x"            + info.RuntimeDataPort           .ToString("X4", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeBankPort: 0x"            + info.RuntimeBankPort           .ToString("X4", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "BaseAddress: 0x"                + info.BaseAddress               .ToString("X4", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "LogicalDeviceNumber: 0x"        + info.LogicalDeviceNumber       .ToString("X2", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "CurrentLogicalDeviceNumber: 0x" + info.CurrentLogicalDeviceNumber.ToString("X2", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "BankSelectRegister: 0x"         + info.BankSelectRegister        .ToString("X2", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeAddressRegister: 0x"     + info.RuntimeAddressRegister    .ToString("X2", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ChipHandle: 0x"                 + info.ChipHandle                .ToString("X8", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Processes append mapped readings for the embedded controller hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendMappedReadings(
            StringBuilder builder,
            MainboardChipDevice chip,
            EmbeddedControllerReader reader,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "MappedReadings");

            IReadOnlyList<MainboardSensorReading> readings;

            // A diagnostic report remains useful when live access fails, so record the failure alongside the chip
            // metadata instead of aborting the entire report.
            try
            {
                readings = reader.ReadSensors(chip);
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

            // Render every captured EC reading with its raw value, decoded value and profile context.
            foreach (var reading in readings)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Reading"                                                                   );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.SensorID   ) + ": " + FormatText(reading.SensorID   )          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Name       ) + ": " + FormatText(reading.Name       )          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.SensorType ) + ": " + reading.SensorType                       );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "Register: 0x" + reading.Register.ToString("X4", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "RawValue: 0x" + reading.RawValue.ToString("X8", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Value      ) + ": " + FormatNullableNumber(reading.Value)      );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Unit       ) + ": " + FormatText(reading.Unit       )          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.ProfileName) + ": " + FormatText(reading.ProfileName)          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.BoardVendor) + ": " + FormatText(reading.BoardVendor)          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.BoardName  ) + ": " + FormatText(reading.BoardName  )          );
            }
        }

        /// <summary>
        /// Formats nullable number.
        /// </summary>
        /// <param name="value">The value to use for format nullable number.</param>
        /// <returns>The formatted nullable number text.</returns>
        private static string FormatNullableNumber(double? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "0.##########", "(null)");
        }

        /// <summary>
        /// Formats text.
        /// </summary>
        /// <param name="value">The value to use for format text.</param>
        /// <returns>The formatted text text.</returns>
        private static string FormatText(string value)
        {
            return StringUtilities.FormatNullOrEmpty(value, "(null)", "(empty)");
        }

        #endregion
    }
}
