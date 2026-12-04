// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Represents the Windows firmware API's buffer-based ACPI table access.
    /// </summary>
    internal interface IWindowsACPIFirmwareSource
    {
        #region Public

        /// <summary>
        /// Enumerates ACPI table identifiers.
        /// </summary>
        /// <param name="buffer">The destination buffer, or <see langword="null"/> to query the required size.</param>
        /// <param name="bufferSize">The destination capacity in bytes.</param>
        /// <returns>The byte count returned by the source, or zero on failure.</returns>
        uint Enumerate(byte[] buffer, uint bufferSize);

        /// <summary>
        /// Reads the first table with the specified identifier.
        /// </summary>
        /// <param name="identifier">The packed four-byte table signature.</param>
        /// <param name="buffer">The destination buffer, or <see langword="null"/> to query the required size.</param>
        /// <param name="bufferSize">The destination capacity in bytes.</param>
        /// <returns>The byte count returned by the source, or zero on failure.</returns>
        uint Read(uint identifier, byte[] buffer, uint bufferSize);

        #endregion
    }
}
