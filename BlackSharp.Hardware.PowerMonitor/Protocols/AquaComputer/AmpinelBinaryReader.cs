// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Reads AMPINEL binary data from the underlying device or platform.
    /// </summary>
    internal sealed class AmpinelBinaryReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmpinelBinaryReader"/> class.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="buffer"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="length"/> is outside the supported range.
        /// </exception>
        public AmpinelBinaryReader(byte[] buffer, int offset, int length)
        {
            _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));

            _start    = offset;
            _end      = checked(offset + length);
            _position = offset;

            if (offset < 0 || length < 0 || _end > buffer.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known buffer entries used by this component.
        /// </summary>
        private readonly byte[] _buffer;

        /// <summary>
        /// Stores the start state associated with this instance.
        /// </summary>
        private readonly int    _start;

        /// <summary>
        /// Stores the end state associated with this instance.
        /// </summary>
        private readonly int    _end;

        /// <summary>
        /// Stores the position state associated with this instance.
        /// </summary>
        private int             _position;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the position.
        /// </summary>
        public int Position => _position - _start;

        #endregion

        #region Public

        /// <summary>
        /// Reads byte from the underlying device or platform.
        /// </summary>
        /// <returns>The byte value read from the underlying device or platform.</returns>
        public byte ReadByte()
        {
            EnsureAvailable(1);

            return _buffer[_position++];
        }

        /// <summary>
        /// Reads Int16 big endian from the underlying device or platform.
        /// </summary>
        /// <returns>The Int16 big endian value read from the underlying device or platform.</returns>
        public short ReadInt16BigEndian()
        {
            EnsureAvailable(2);

            var value = _buffer.ToInt16BigEndian(_position);

            _position += 2;

            return value;
        }

        /// <summary>
        /// Reads UInt16 big endian from the underlying device or platform.
        /// </summary>
        /// <returns>The UInt16 big endian value read from the underlying device or platform.</returns>
        public ushort ReadUInt16BigEndian()
        {
            EnsureAvailable(2);

            var value = _buffer.ToUInt16BigEndian(_position);

            _position += 2;

            return value;
        }

        /// <summary>
        /// Reads UInt32 big endian from the underlying device or platform.
        /// </summary>
        /// <returns>The UInt32 big endian value read from the underlying device or platform.</returns>
        public uint ReadUInt32BigEndian()
        {
            EnsureAvailable(4);

            var value = _buffer.ToUInt32BigEndian(_position);

            _position += 4;

            return value;
        }

        /// <summary>
        /// Reads bytes from the underlying device or platform.
        /// </summary>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The bytes entries read from the underlying device or platform.</returns>
        public byte[] ReadBytes(int count)
        {
            EnsureAvailable(count);

            var value = new byte[count];

            Buffer.BlockCopy(_buffer, _position, value, 0, count);

            _position += count;

            return value;
        }

        /// <summary>
        /// Reads Int16 big endian array from the underlying device or platform.
        /// </summary>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The Int16 big endian array entries read from the underlying device or platform.</returns>
        public short[] ReadInt16BigEndianArray(int count)
        {
            var values = new short[count];

            for (int index = 0; index < values.Length; ++index)
            {
                values[index] = ReadInt16BigEndian();
            }

            return values;
        }

        /// <summary>
        /// Reads UInt16 big endian array from the underlying device or platform.
        /// </summary>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The UInt16 big endian array entries read from the underlying device or platform.</returns>
        public ushort[] ReadUInt16BigEndianArray(int count)
        {
            var values = new ushort[count];

            for (int index = 0; index < values.Length; ++index)
            {
                values[index] = ReadUInt16BigEndian();
            }

            return values;
        }

        #endregion

        #region Private

        /// <summary>
        /// Ensures available.
        /// </summary>
        /// <param name="count">The number of entries to process.</param>
        /// <exception cref="InvalidDataException">Thrown when the operation cannot be completed.</exception>
        private void EnsureAvailable(int count)
        {
            if (count < 0 || _position > _end - count)
            {
                throw new InvalidDataException("The AMPINEL report ended before the verified structure was complete.");
            }
        }

        #endregion
    }
}
