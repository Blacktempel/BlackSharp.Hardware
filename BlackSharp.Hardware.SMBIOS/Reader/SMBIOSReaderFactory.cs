// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Models;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.SMBIOS.Reader
{
    /// <summary>
    /// Provides the shared SMBIOS reader for the current operating system.
    /// </summary>
    public static class SMBIOSReaderFactory
    {
        #region Properties

        /// <summary>
        /// Gets the platform reader.
        /// </summary>
        public static ISMBIOSReader Instance { get; } = Create();

        #endregion

        #region Private

        /// <summary>
        /// Selects the reader for the current operating system.
        /// </summary>
        /// <returns>The platform reader or an empty reader on unsupported systems.</returns>
        private static ISMBIOSReader Create()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return WindowsSMBIOSReader.Instance;
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return LinuxSMBIOSReader.Instance;
            }

            return EmptySMBIOSReader.Instance;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Reads empty SMBIOS data from the underlying device or platform.
        /// </summary>
        sealed class EmptySMBIOSReader : ISMBIOSReader
        {
            #region Fields

            /// <summary>
            /// Stores the shared instance state used across component instances.
            /// </summary>
            internal static readonly EmptySMBIOSReader Instance = new();

            #endregion

            #region Properties

            /// <inheritdoc/>
            public SMBIOSVersion Version => SMBIOSVersion.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public SMBIOSData GetSMBIOSData()
            {
                return SMBIOSData.Empty;
            }

            /// <inheritdoc/>
            public SMBIOSData Refresh()
            {
                return SMBIOSData.Empty;
            }

            #endregion
        }

        #endregion
    }
}
