// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Memory.Models;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Memory.Reporting
{
    /// <summary>
    /// Provides the memory controller hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MemoryControllerHardwareReportBuilder
    {
        #region Public

        /// <summary>
        /// Processes build for the memory controller hardware report builder component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        public static string Build(MemoryControllerSnapshot snapshot)
        {
            var builder = new StringBuilder();

            builder.AppendLine("MemoryController");

            if (snapshot == null)
            {
                StringBuilderUtilities.AppendLine(builder, 1, "(null)");

                return builder.ToString();
            }

            // Keep source and timestamp beside the derived clocks so differences between controller backends can be
            // diagnosed from a standalone report.
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryClockHz                   ) + ": " + FormatNullableNumber(snapshot.MemoryClockHz                     ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryEffectiveClockHz          ) + ": " + FormatNullableNumber(snapshot.MemoryEffectiveClockHz            ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryClockRatio                ) + ": " + FormatNullableNumber(snapshot.MemoryClockRatio                  ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryReferenceClockHz          ) + ": " + FormatNullableNumber(snapshot.MemoryReferenceClockHz            ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryControllerClockHz         ) + ": " + FormatNullableNumber(snapshot.MemoryControllerClockHz           ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryControllerClockRatio      ) + ": " + FormatNullableNumber(snapshot.MemoryControllerClockRatio        ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.MemoryControllerReferenceClockHz) + ": " + FormatNullableNumber(snapshot.MemoryControllerReferenceClockHz  ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.InfinityFabricClockHz           ) + ": " + FormatNullableNumber(snapshot.InfinityFabricClockHz             ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.UncoreClockHz                   ) + ": " + FormatNullableNumber(snapshot.UncoreClockHz                     ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.GearMode                        ) + ": " + FormatNullableNumber(snapshot.GearMode                          ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.Source                          ) + ": " + snapshot.Source                                                  );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryControllerSnapshot.TimestampUtc                    ) + ": " + snapshot.TimestampUtc.ToString("O", CultureInfo.InvariantCulture));

            return builder.ToString();
        }

        #endregion

        #region Private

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
        /// Formats nullable number.
        /// </summary>
        /// <param name="value">The value to use for format nullable number.</param>
        /// <returns>The formatted nullable number text.</returns>
        private static string FormatNullableNumber(int? value)
        {
            return StringUtilities.FormatNullableInvariant(value, null, "(null)");
        }

        #endregion
    }
}
