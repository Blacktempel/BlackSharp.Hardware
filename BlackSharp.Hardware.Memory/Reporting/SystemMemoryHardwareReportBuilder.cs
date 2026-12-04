// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Memory.Models;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Memory.Reporting
{
    /// <summary>
    /// Provides the system memory hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SystemMemoryHardwareReportBuilder
    {
        #region Public

        /// <summary>
        /// Processes build for the system memory hardware report builder component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        public static string Build(SystemMemorySnapshot snapshot)
        {
            var builder = new StringBuilder();

            builder.AppendLine("SystemMemory");

            if (snapshot == null)
            {
                StringBuilderUtilities.AppendLine(builder, 1, "(null)");

                return builder.ToString();
            }

            // Physical and virtual groups are reported separately because their totals have different operating-system
            // semantics and must not be compared as if they described the same address space.
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.PhysicalTotalBytes ) + ": " + FormatNullableBytes(snapshot.PhysicalTotalBytes                 ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.PhysicalFreeBytes  ) + ": " + FormatNullableBytes(snapshot.PhysicalFreeBytes                  ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.PhysicalUsedBytes  ) + ": " + FormatNullableBytes(snapshot.PhysicalUsedBytes                  ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.PhysicalLoadPercent) + ": " + FormatNullableNumber(snapshot.PhysicalLoadPercent               ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.VirtualTotalBytes  ) + ": " + FormatNullableBytes(snapshot.VirtualTotalBytes                  ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.VirtualFreeBytes   ) + ": " + FormatNullableBytes(snapshot.VirtualFreeBytes                   ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.VirtualUsedBytes   ) + ": " + FormatNullableBytes(snapshot.VirtualUsedBytes                   ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.VirtualLoadPercent ) + ": " + FormatNullableNumber(snapshot.VirtualLoadPercent                ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(SystemMemorySnapshot.TimestampUtc       ) + ": " + snapshot.TimestampUtc.ToString("O", CultureInfo.InvariantCulture));

            return builder.ToString();
        }

        #endregion

        #region Private

        /// <summary>
        /// Formats nullable bytes.
        /// </summary>
        /// <param name="value">The value to use for format nullable bytes.</param>
        /// <returns>The formatted nullable bytes text.</returns>
        private static string FormatNullableBytes(ulong? value)
        {
            return StringUtilities.FormatNullableInvariant(value, null, "(null)");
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

        #endregion
    }
}
