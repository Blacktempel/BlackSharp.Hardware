// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Parsing;
using System.Collections.ObjectModel;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Provides the SMBIOS structure implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SMBIOSStructure
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSStructure"/> class.
        /// </summary>
        /// <param name="formattedData">The formatted data used by the operation.</param>
        /// <param name="rawData">The raw data used by the operation.</param>
        /// <param name="strings">The strings used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="formattedData"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="formattedData"/> is invalid.</exception>
        internal SMBIOSStructure(byte[] formattedData, byte[] rawData, IReadOnlyList<string> strings)
        {
            if (formattedData == null)
            {
                throw new ArgumentNullException(nameof(formattedData));
            }

            if (formattedData.Length < HeaderLength)
            {
                throw new ArgumentException("An SMBIOS structure must contain a complete four-byte header.", nameof(formattedData));
            }

            _formattedDataBytes = formattedData;
            _formattedData      = Array.AsReadOnly(_formattedDataBytes);
            _rawData            = Array.AsReadOnly(rawData ?? throw new ArgumentNullException(nameof(rawData)));

            _strings = strings ?? throw new ArgumentNullException(nameof(strings));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of header length.
        /// </summary>
        public const int HeaderLength = 4;

        private readonly ReadOnlyCollection<byte> _formattedData;

        /// <summary>
        /// Stores the known formatted data bytes entries used by this component.
        /// </summary>
        private readonly byte[]                   _formattedDataBytes;
        private readonly ReadOnlyCollection<byte> _rawData;
        private readonly IReadOnlyList<string>    _strings;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the type.
        /// </summary>
        public byte Type => _formattedData[0];

        /// <summary>
        /// Gets the structure type.
        /// </summary>
        public SMBIOSStructureType StructureType => (SMBIOSStructureType)Type;

        /// <summary>
        /// Gets the length.
        /// </summary>
        public byte Length => _formattedData[1];

        /// <summary>
        /// Gets the native handle owned or referenced by this instance.
        /// </summary>
        public ushort Handle => ReadUInt16(2);

        /// <summary>
        /// Gets the formatted data associated with this instance.
        /// </summary>
        public IReadOnlyList<byte> FormattedData => _formattedData;

        /// <summary>
        /// Gets the raw data associated with this instance.
        /// </summary>
        public IReadOnlyList<byte> RawData => _rawData;

        /// <summary>
        /// Gets the strings associated with this instance.
        /// </summary>
        public IReadOnlyList<string> Strings => _strings;

        #endregion

        #region Public

        /// <summary>
        /// Reads byte from the underlying device or platform.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="defaultValue">The default value used by the operation.</param>
        /// <returns>The byte value read from the underlying device or platform.</returns>
        public byte ReadByte(int offset, byte defaultValue = 0)
        {
            return TryReadByte(offset, out var value) ? value : defaultValue;
        }

        /// <summary>
        /// Reads UInt16 from the underlying device or platform.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="defaultValue">The default value used by the operation.</param>
        /// <returns>The UInt16 value read from the underlying device or platform.</returns>
        public ushort ReadUInt16(int offset, ushort defaultValue = 0)
        {
            return TryReadUInt16(offset, out var value) ? value : defaultValue;
        }

        /// <summary>
        /// Reads UInt32 from the underlying device or platform.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="defaultValue">The default value used by the operation.</param>
        /// <returns>The UInt32 value read from the underlying device or platform.</returns>
        public uint ReadUInt32(int offset, uint defaultValue = 0)
        {
            return TryReadUInt32(offset, out var value) ? value : defaultValue;
        }

        /// <summary>
        /// Reads UInt64 from the underlying device or platform.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="defaultValue">The default value used by the operation.</param>
        /// <returns>The UInt64 value read from the underlying device or platform.</returns>
        public ulong ReadUInt64(int offset, ulong defaultValue = 0)
        {
            return TryReadUInt64(offset, out var value) ? value : defaultValue;
        }

        /// <summary>
        /// Reads string from the underlying device or platform.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The string value read from the underlying device or platform.</returns>
        public string ReadString(int offset)
        {
            return GetString(ReadByte(offset));
        }

        /// <summary>
        /// Retrieves string.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested string.</returns>
        public string GetString(byte index)
        {
            if (index == 0 || index > _strings.Count)
            {
                return string.Empty;
            }

            return _strings[index - 1];
        }

        /// <summary>
        /// Retrieves fields.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <returns>The requested fields entries.</returns>
        public IReadOnlyList<SMBIOSStructureField> GetFields(SMBIOSVersion version)
        {
            return SMBIOSStructureFieldParser.Parse(this, version);
        }

        /// <summary>
        /// Reads bytes from the underlying device or platform.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The bytes entries read from the underlying device or platform.</returns>
        public byte[] ReadBytes(int offset, int count)
        {
            if (offset < 0 || count < 0 || offset > _formattedData.Count - count)
            {
                return Array.Empty<byte>();
            }

            var result = new byte[count];

            for (int index = 0; index < count; ++index)
            {
                result[index] = _formattedData[offset + index];
            }

            return result;
        }

        /// <summary>
        /// Attempts to read byte.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadByte(int offset, out byte value)
        {
            if (offset < 0 || offset >= _formattedData.Count)
            {
                value = 0;

                return false;
            }

            value = _formattedData[offset];

            return true;
        }

        /// <summary>
        /// Attempts to read UInt16.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadUInt16(int offset, out ushort value)
        {
            if (!ContainsRange(offset, 2))
            {
                value = 0;

                return false;
            }

            value = _formattedDataBytes.ToUInt16LittleEndian(offset);

            return true;
        }

        /// <summary>
        /// Attempts to read UInt32.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadUInt32(int offset, out uint value)
        {
            if (!ContainsRange(offset, 4))
            {
                value = 0;

                return false;
            }

            value = _formattedDataBytes.ToUInt32LittleEndian(offset);

            return true;
        }

        /// <summary>
        /// Attempts to read UInt64.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadUInt64(int offset, out ulong value)
        {
            if (!ContainsRange(offset, 8))
            {
                value = 0;

                return false;
            }

            value = _formattedDataBytes.ToUInt64LittleEndian(offset);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether range.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ContainsRange(int offset, int count)
        {
            return offset >= 0 && count >= 0 && offset <= _formattedData.Count - count;
        }

        #endregion
    }
}
