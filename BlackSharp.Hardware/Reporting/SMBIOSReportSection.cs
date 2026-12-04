// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Reporting;
using System.Text;

namespace BlackSharp.Hardware.Reporting
{
    /// <summary>
    /// Holds the result of collecting the SMBIOS data for a hardware report.
    /// </summary>
    internal sealed class SMBIOSReportSection
    {
        #region Constructor

        /// <summary>
        /// Creates a section for the supplied SMBIOS data.
        /// </summary>
        /// <param name="data">The collected SMBIOS data, or <see langword="null"/> for an empty table.</param>
        internal SMBIOSReportSection(SMBIOSData data)
        {
            _data = data;
        }

        /// <summary>
        /// Creates a section that reports a failed SMBIOS read.
        /// </summary>
        /// <param name="error">The error reported by the firmware reader.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="error"/> is <see langword="null"/>.</exception>
        internal SMBIOSReportSection(Exception error)
        {
            _error = error ?? throw new ArgumentNullException(nameof(error));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the collected firmware data for formatting.
        /// </summary>
        private readonly SMBIOSData _data;

        /// <summary>
        /// Stores the collection error, if the firmware read failed.
        /// </summary>
        private readonly Exception  _error;

        #endregion

        #region Internal

        /// <summary>
        /// Appends the SMBIOS section or an error description to the report buffer.
        /// </summary>
        /// <param name="builder">The destination report buffer.</param>
        internal void AppendTo(StringBuilder builder)
        {
            var error = _error;

            if (error == null)
            {
                var sectionStart = builder.Length;

                try
                {
                    SMBIOSReportBuilder.Append(builder, _data);

                    return;
                }
                catch (Exception ex)
                {
                    // Discard the partial SMBIOS section before writing its error.
                    builder.Length = sectionStart;
                    error          = ex;
                }
            }

            builder.AppendLine("SMBIOS");

            StringBuilderUtilities.AppendLine(builder, 1, "Failed: " + error.GetType().Name + ": " + error.Message);
        }

        #endregion
    }
}
