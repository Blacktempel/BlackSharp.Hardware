// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.SuperIO.Reporting
{
    /// <summary>
    /// Provides the super I/O hardware report formatting implementation used by the hardware monitoring system.
    /// </summary>
    static class SuperIOHardwareReportFormatting
    {
        #region Public

        /// <summary>
        /// Processes append register header for the super I/O hardware report formatting component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        /// <param name="registerRowWidth">The register row width used by the operation.</param>
        public static void AppendRegisterHeader(StringBuilder builder, int indentationLevel, int registerRowWidth)
        {
            builder.Append(' ', Math.Max(0, indentationLevel) * 2);
            builder.Append("  ");

            for (int column = 0; column < registerRowWidth; ++column)
            {
                builder.Append(' ');
                builder.Append(column.ToString("X2", CultureInfo.InvariantCulture));
            }

            builder.AppendLine();
        }

        /// <summary>
        /// Formats nullable number.
        /// </summary>
        /// <param name="value">The value to use for format nullable number.</param>
        /// <returns>The formatted nullable number text.</returns>
        public static string FormatNullableNumber(double? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "0.##########", "(null)");
        }

        #endregion
    }
}
