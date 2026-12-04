// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Reader;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.SuperIO.Reporting
{
    /// <summary>
    /// Provides the super I/O hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SuperIOHardwareReportBuilder
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of banked runtime bank count.
        /// </summary>
        private const int BankedRuntimeBankCount = 16;

        /// <summary>
        /// Defines the expected size of register count.
        /// </summary>
        private const int RegisterCount          = 256;

        /// <summary>
        /// Defines the fixed register row width value used by this component.
        /// </summary>
        private const int RegisterRowWidth       = 16;

        #endregion

        #region Public

        /// <summary>
        /// Processes build for the super I/O hardware report builder component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="chip"/> is <see langword="null"/>.
        /// </exception>
        public static string Build(MainboardChipDevice chip, SuperIOReader reader)
        {
            if (chip == null)
            {
                throw new ArgumentNullException(nameof(chip));
            }

            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            var builder = new StringBuilder();

            builder.AppendLine("SuperIO");

            AppendChip(builder, chip, 1);

            AppendMappedReadings(builder, chip, reader, 1);

            AppendRegisterDump(builder, chip, reader, MainboardChipRegisterSpace.Configuration, 1);
            AppendRegisterDump(builder, chip, reader, MainboardChipRegisterSpace.Runtime      , 1);

            return builder.ToString();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes append chip for the super I/O hardware report builder component.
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
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(chip.Identity.VendorName) + ": " + chip.Identity.VendorName                                             );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Model: " + chip.Identity.Chip                                                                                 );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(chip.Identity.ChipName  ) + ": " + chip.Identity.ChipName                                               );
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
        /// Processes append mapped readings for the super I/O hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendMappedReadings(
            StringBuilder builder,
            MainboardChipDevice chip,
            SuperIOReader reader,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "MappedReadings");

            // A provider failure is recorded within this report section so raw chip information and
            // other diagnostics remain available.
            IReadOnlyList<MainboardSensorReading> readings;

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

            // Render every mapped Super I/O reading with its raw register and board-profile metadata.
            foreach (var reading in readings)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Reading"                                                                                             );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.SensorID   ) + ": " + reading.SensorID                                                   );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Name       ) + ": " + reading.Name                                                       );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.SensorType ) + ": " + reading.SensorType                                                 );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "Register: 0x" + reading.Register.ToString("X4", CultureInfo.InvariantCulture)                          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "RawValue: 0x" + reading.RawValue.ToString("X8", CultureInfo.InvariantCulture)                          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Value      ) + ": " + SuperIOHardwareReportFormatting.FormatNullableNumber(reading.Value));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.Unit       ) + ": " + reading.Unit                                                       );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.ProfileName) + ": " + reading.ProfileName                                                );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.BoardVendor) + ": " + reading.BoardVendor                                                );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(reading.BoardName  ) + ": " + reading.BoardName                                                  );
            }
        }

        /// <summary>
        /// Processes append register dump for the super I/O hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="registerSpace">The register space used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendRegisterDump(
            StringBuilder builder,
            MainboardChipDevice chip,
            SuperIOReader reader,
            MainboardChipRegisterSpace registerSpace,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, registerSpace + "Registers");

            if (registerSpace == MainboardChipRegisterSpace.Runtime && HasBankedRuntimeRegisters(chip))
            {
                for (int bank = 0; bank < BankedRuntimeBankCount; ++bank)
                {
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Bank 0x" + bank.ToString("X2", CultureInfo.InvariantCulture));

                    AppendRegisterRows(builder, chip, reader, registerSpace, (byte)bank, MainboardChipRegisterAccessFlags.UseBank, indentationLevel + 2);
                }

                return;
            }

            AppendRegisterRows(builder, chip, reader, registerSpace, 0, MainboardChipRegisterAccessFlags.None, indentationLevel + 1);
        }

        /// <summary>
        /// Processes append register rows for the super I/O hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="registerSpace">The register space used by the operation.</param>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendRegisterRows(
            StringBuilder builder,
            MainboardChipDevice chip,
            SuperIOReader reader,
            MainboardChipRegisterSpace registerSpace,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            int indentationLevel)
        {
            SuperIOHardwareReportFormatting.AppendRegisterHeader(builder, indentationLevel, RegisterRowWidth);

            // Format the complete register image as fixed-width hexadecimal rows.
            for (int rowStart = 0; rowStart < RegisterCount; rowStart += RegisterRowWidth)
            {
                builder.Append(' ', Math.Max(0, indentationLevel) * 2);
                builder.Append(rowStart.ToString("X2", CultureInfo.InvariantCulture));
                builder.Append(':');

                // Append each register byte belonging to the current dump row.
                for (int column = 0; column < RegisterRowWidth; ++column)
                {
                    var registerIndex = (byte)(rowStart + column);

                    builder.Append(' ');

                    if (reader.TryReadRegister(chip, registerSpace, registerIndex, bank, flags, out var value))
                    {
                        builder.Append(value.ToString("X2", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append("??");
                    }
                }

                builder.AppendLine();
            }
        }

        /// <summary>
        /// Determines whether banked runtime registers.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasBankedRuntimeRegisters(MainboardChipDevice chip)
        {
            return chip.Info.RuntimeBankPort != 0 || chip.Info.BankSelectRegister != 0;
        }

        #endregion
    }
}
