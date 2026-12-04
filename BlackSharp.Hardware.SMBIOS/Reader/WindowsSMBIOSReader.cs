// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Parsing;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.SMBIOS.Reader
{
    /// <summary>
    /// Reads Windows SMBIOS data from the underlying device or platform.
    /// </summary>
    public sealed class WindowsSMBIOSReader : ISMBIOSReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowsSMBIOSReader"/> class.
        /// </summary>
        WindowsSMBIOSReader()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared instance state used across component instances.
        /// </summary>
        public static readonly WindowsSMBIOSReader Instance = new();

        /// <summary>
        /// Defines the fixed firmware table provider RSMB value used by this component.
        /// </summary>
        private const uint FirmwareTableProviderRSMB = 'R' << 24 | 'S' << 16 | 'M' << 8 | 'B';

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _SyncRoot = new();

        /// <summary>
        /// Stores the data state associated with this instance.
        /// </summary>
        private SMBIOSData      _data;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public SMBIOSVersion Version => GetSMBIOSData().Version;

        #endregion

        #region Public

        /// <inheritdoc/>
        public SMBIOSData GetSMBIOSData()
        {
            lock (_SyncRoot)
            {
                if (_data == null)
                {
                    _data = ReadSMBIOSData();
                }

                return _data;
            }
        }

        /// <inheritdoc/>
        public SMBIOSData Refresh()
        {
            lock (_SyncRoot)
            {
                _data = ReadSMBIOSData();

                return _data;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads SMBIOS data from the underlying device or platform.
        /// </summary>
        /// <returns>The SMBIOS data value read from the underlying device or platform.</returns>
        /// <exception cref="Win32Exception">Thrown when the operation cannot be completed.</exception>
        private static SMBIOSData ReadSMBIOSData()
        {
            if (!PlatformOperatingSystem.IsWindows())
            {
                return SMBIOSData.Empty;
            }

            var size = Kernel32.GetSystemFirmwareTable(FirmwareTableProviderRSMB, 0, IntPtr.Zero, 0);

            // Query the firmware-table size first because Windows returns a variable-length raw SMBIOS container.
            if (size == 0 || size > int.MaxValue)
            {
                return SMBIOSData.Empty;
            }

            var buffer = new byte[(int)size];

            var result = Kernel32.GetSystemFirmwareTable(FirmwareTableProviderRSMB, 0, buffer, size);

            if (result == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "GetSystemFirmwareTable(RSMB) failed.");
            }

            if (result > buffer.Length)
            {
                if (result > int.MaxValue)
                {
                    return SMBIOSData.Empty;
                }

                buffer = new byte[(int)result];
                result = Kernel32.GetSystemFirmwareTable(FirmwareTableProviderRSMB, 0, buffer, result);

                if (result == 0)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "GetSystemFirmwareTable(RSMB) failed.");
                }

                if (result > buffer.Length)
                {
                    return SMBIOSData.Empty;
                }
            }

            return SMBIOSParser.TryParseRawSMBIOSData(buffer, (int)result, out var data)
                 ? data
                 : SMBIOSData.Empty;
        }

        #endregion
    }
}
