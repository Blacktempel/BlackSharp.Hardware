// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Memory.Provider.MemoryHardwareProvider>;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads SPD dump data from the underlying device or platform.
    /// </summary>
    internal sealed class SPDDumpReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SPDDumpReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public SPDDumpReader(IMemorySMBusAccess access, MemoryReaderOptions options)
            : this(access, options, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SPDDumpReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="performanceMeasurements">The performance measurements used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public SPDDumpReader(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            HardwarePerformanceMeasurementCollector performanceMeasurements)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _options                 = (options ?? new MemoryReaderOptions()).Clone();
            _performanceMeasurements = performanceMeasurements;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMemorySMBusAccess                      _access;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly MemoryReaderOptions                     _options;

        /// <summary>
        /// Stores the performance measurements state associated with this instance.
        /// </summary>
        private readonly HardwarePerformanceMeasurementCollector _performanceMeasurements;

        #endregion

        #region Public

        /// <summary>
        /// Processes dump SPD for the SPD dump component.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The dump SPD entries.</returns>
        public byte[] DumpSPD(MemoryModuleLocation location, int length)
        {
            if (TryDumpSPD(location, length, out var SPD))
            {
                return SPD;
            }

            HardwareLog.Debug(
                "The complete SPD dump could not be read from SMBus controller " +
                location.SMBusControllerIndex +
                ", address 0x" +
                location.SPDAddress.ToString("X2") +
                ".");

            return Array.Empty<byte>();
        }

        /// <summary>
        /// Attempts to dump SPD.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="SPD">When this method returns, contains the SPD result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="location"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="length"/> is outside the supported range.
        /// </exception>
        public bool TryDumpSPD(MemoryModuleLocation location, int length, out byte[] SPD)
        {
            if (location == null)
            {
                throw new ArgumentNullException(nameof(location));
            }

            if (length <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            SPD = new byte[length];

            if (_access is IMemorySPDBlockAccess blockAccess)
            {
                // Block access performs page selection atomically and is preferred when the platform supplies it.
                return TryReadBlock(blockAccess, location, length, out SPD);
            }

            int offset = 0;
            var maximumReadLength = MathEx.Clamp(_options.MaximumSMBusReadLength, 1, 32);

            // Fall back to SMBus chunks of at most 32 bytes. Publish only a complete SPD image because partial data may
            // decode to plausible but incorrect module values.
            while (offset < SPD.Length)
            {
                var readLength = (ushort)Math.Min(maximumReadLength, SPD.Length - offset);

                if (!TryReadChunk(location, (ushort)offset, readLength, out var chunk))
                {
                    SPD = Array.Empty<byte>();

                    return false;
                }

                if (chunk.Length < readLength)
                {
                    SPD = Array.Empty<byte>();

                    return false;
                }

                Array.Copy(chunk, 0, SPD, offset, Math.Min(readLength, chunk.Length));

                offset += readLength;
            }

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read block.
        /// </summary>
        /// <param name="blockAccess">The block access used by the operation.</param>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="SPD">When this method returns, contains the SPD result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadBlock(IMemorySPDBlockAccess blockAccess, MemoryModuleLocation location, int length, out byte[] SPD)
        {
            if (length > ushort.MaxValue)
            {
                SPD = Array.Empty<byte>();

                return false;
            }

            // Read the dump in SMBus-sized blocks and retain partial progress only when every requested block succeeds.
            var  data     = Array.Empty<byte>();
            var  attempts = Math.Max(1, _options.SPDDataRetries);
            bool success  = false;

            void Read()
            {
                // Retry the complete SPD block transfer until one attempt succeeds or the configured limit is reached.
                for (int attempt = 0; attempt < attempts; ++attempt)
                {
                    success = blockAccess.TryReadSPDBlock(
                        location.SMBusControllerIndex,
                        location.SPDAddress,
                        0,
                        (ushort)length,
                        MemorySMBusTransferFlags.None,
                        (ushort)MathEx.Clamp(_options.MaximumSMBusReadLength, 1, 32),
                        _options.IOReadDelayMilliseconds,
                        out data,
                        out _);

                    if (success)
                    {
                        break;
                    }

                    ApplyReadDelay();
                }
            }

            if (_performanceMeasurements == null)
            {
                Read();
            }
            else
            {
                _performanceMeasurements.Measure(
                    "Controller " +
                    location.SMBusControllerIndex +
                    " Slot " +
                    location.SlotIndex +
                    " SPD Block Read Length " +
                    length,
                    Read);
            }

            if (!success || data.Length < length)
            {
                SPD = Array.Empty<byte>();

                return false;
            }

            SPD = data;

            return true;
        }

        /// <summary>
        /// Applies read delay.
        /// </summary>
        private void ApplyReadDelay()
        {
            if (_options.IOReadDelayMilliseconds > 0)
            {
                Thread.Sleep(_options.IOReadDelayMilliseconds);
            }
        }

        /// <summary>
        /// Creates chunk measurement name.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>A new chunk measurement name instance.</returns>
        private static string CreateChunkMeasurementName(MemoryModuleLocation location, ushort offset, ushort length)
        {
            return "Controller " +
                location.SMBusControllerIndex +
                " Slot " +
                location.SlotIndex +
                " SPD Read Offset " +
                offset +
                " Length " +
                length;
        }

        /// <summary>
        /// Attempts to read chunk.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="chunk">When this method returns, contains the chunk result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadChunk(MemoryModuleLocation location, ushort offset, ushort length, out byte[] chunk)
        {
            if (_performanceMeasurements == null)
            {
                return SMBusReadHelper.TryRead(
                    _access,
                    _options,
                    location.SMBusControllerIndex,
                    location.SPDAddress,
                    offset,
                    length,
                    MemorySMBusAccessKind.Default,
                    MemorySMBusTransferFlags.None,
                    _options.SPDDataRetries,
                    out chunk);
            }

            var data = Array.Empty<byte>();

            var success = _performanceMeasurements.Measure(
                CreateChunkMeasurementName(location, offset, length),
                () => SMBusReadHelper.TryRead(
                    _access,
                    _options,
                    location.SMBusControllerIndex,
                    location.SPDAddress,
                    offset,
                    length,
                    MemorySMBusAccessKind.Default,
                    MemorySMBusTransferFlags.None,
                    _options.SPDDataRetries,
                    out data));

            chunk = data;

            return success;
        }

        #endregion
    }
}
