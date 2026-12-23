// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics.CodeAnalysis;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Queries the Windows ACPI firmware provider through Kernel32.
    /// </summary>
    /// <remarks>
    /// The native methods read live firmware.
    /// </remarks>
    internal sealed class WindowsACPIFirmwareSource : IWindowsACPIFirmwareSource
    {
        #region Fields

        /// <summary>
        /// Selects the Windows ACPI firmware-table provider.
        /// </summary>
        private const uint ACPIProvider = 'A' << 24 | 'C' << 16 | 'P' << 8 | 'I';

        #endregion

        #region Public

        /// <inheritdoc/>
        [ExcludeFromCodeCoverage]
        public uint Enumerate(byte[] buffer, uint bufferSize)
        {
            return Kernel32.EnumSystemFirmwareTables(ACPIProvider, buffer, bufferSize);
        }

        /// <inheritdoc/>
        [ExcludeFromCodeCoverage]
        public uint Read(uint identifier, byte[] buffer, uint bufferSize)
        {
            return buffer == null
                 ? Kernel32.GetSystemFirmwareTable(ACPIProvider, identifier, IntPtr.Zero, 0)
                 : Kernel32.GetSystemFirmwareTable(ACPIProvider, identifier, buffer, bufferSize);
        }

        #endregion
    }
}

#pragma warning restore CA1416
