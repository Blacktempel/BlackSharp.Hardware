// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Parsing;

namespace BlackSharp.Hardware.SMBIOS.Reader
{
    /// <summary>
    /// Reads Linux SMBIOS data from the underlying device or platform.
    /// </summary>
    public sealed class LinuxSMBIOSReader : ISMBIOSReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxSMBIOSReader"/> class.
        /// </summary>
        LinuxSMBIOSReader()
            : this(DefaultTablePath, DefaultEntryPointPath)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxSMBIOSReader"/> class.
        /// </summary>
        /// <param name="tablePath">The table path used by the operation.</param>
        /// <param name="entryPointPath">The entry point path used by the operation.</param>
        internal LinuxSMBIOSReader(string tablePath, string entryPointPath)
        {
            _tablePath      = tablePath;
            _entryPointPath = entryPointPath;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared instance state used across component instances.
        /// </summary>
        public static readonly LinuxSMBIOSReader Instance = new();

        /// <summary>
        /// Defines the default table path used when no explicit value is supplied.
        /// </summary>
        private const string DefaultTablePath = "/sys/firmware/dmi/tables/DMI";

        /// <summary>
        /// Defines the default entry point path used when no explicit value is supplied.
        /// </summary>
        private const string DefaultEntryPointPath = "/sys/firmware/dmi/tables/smbios_entry_point";

        /// <summary>
        /// Stores the table path state associated with this instance.
        /// </summary>
        private readonly string _tablePath;

        /// <summary>
        /// Stores the entry point path state associated with this instance.
        /// </summary>
        private readonly string _entryPointPath;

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
        private SMBIOSData ReadSMBIOSData()
        {
            try
            {
                // Rebuild the small Windows-compatible raw-SMBIOS header around Linux's separate DMI
                // table and entry-point files so the common parser can be reused.
                var tableData = File.ReadAllBytes(_tablePath);

                if (tableData.Length == 0)
                {
                    return SMBIOSData.Empty;
                }

                ReadEntryPoint(out var version, out var dmiRevision);

                var rawData = new byte[8 + tableData.Length];

                rawData[1] = version.Major;
                rawData[2] = version.Minor;
                rawData[3] = dmiRevision;

                WriteUInt32LittleEndian(rawData, 4, (uint)tableData.Length);

                Array.Copy(tableData, 0, rawData, 8, tableData.Length);

                return SMBIOSParser.TryParseRawSMBIOSData(rawData, out var data)
                     ? data
                     : SMBIOSData.Empty;
            }
            catch
            {
                return SMBIOSData.Empty;
            }
        }

        /// <summary>
        /// Reads entry point from the underlying device or platform.
        /// </summary>
        /// <param name="version">When this method returns, contains the version result.</param>
        /// <param name="dmiRevision">When this method returns, contains the DMI revision result.</param>
        private void ReadEntryPoint(out SMBIOSVersion version, out byte dmiRevision)
        {
            version     = SMBIOSVersion.Empty;
            dmiRevision = 0;

            // Linux exposes the binary entry point separately from the DMI table. Parse the SMBIOS
            // 3.x anchor first, then fall back to the legacy 2.x structure when present.
            byte[] entryPoint;
            try
            {
                entryPoint = File.ReadAllBytes(_entryPointPath);
            }
            catch
            {
                return;
            }

            if (HasAnchor(entryPoint, "_SM3_")
             && entryPoint.Length >= 0x18
             && entryPoint[6] >= 0x18
             && entryPoint[6] <= entryPoint.Length)
            {
                version     = new SMBIOSVersion(entryPoint[7], entryPoint[8]);
                dmiRevision = entryPoint[9];

                return;
            }

            if (HasAnchor(entryPoint, "_SM_")
             && entryPoint.Length >= 0x1F
             && entryPoint[5] >= 0x1F
             && entryPoint[5] <= entryPoint.Length)
            {
                version     = new SMBIOSVersion(entryPoint[6], entryPoint[7]);
                dmiRevision = entryPoint[0x1E];
            }
        }

        /// <summary>
        /// Determines whether anchor.
        /// </summary>
        /// <param name="entryPoint">The entry point used by the operation.</param>
        /// <param name="anchor">The anchor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasAnchor(byte[] entryPoint, string anchor)
        {
            if (entryPoint == null || entryPoint.Length < anchor.Length)
            {
                return false;
            }

            for (int index = 0; index < anchor.Length; ++index)
            {
                if (entryPoint[index] != (byte)anchor[index])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Writes UInt32 little endian to the underlying device or platform.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteUInt32LittleEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset    ] = (byte)value;
            buffer[offset + 1] = (byte)(value >> 8);
            buffer[offset + 2] = (byte)(value >> 16);
            buffer[offset + 3] = (byte)(value >> 24);
        }

        #endregion
    }
}
