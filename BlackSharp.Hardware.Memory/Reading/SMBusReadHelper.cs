// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Provides reusable operations for SMBus read.
    /// </summary>
    internal static class SMBusReadHelper
    {
        #region Public

        /// <summary>
        /// Attempts to read.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRead(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            int retries,
            out byte[] data)
        {
            return TryRead(
                access,
                options,
                controllerIndex,
                address,
                command,
                length,
                accessKind,
                flags,
                retries,
                false,
                out data,
                out _);
        }

        /// <summary>
        /// Attempts to read.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="retryMissingDevice">The retry missing device involved in the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRead(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            int retries,
            bool retryMissingDevice,
            out byte[] data,
            out MemoryAccessError error)
        {
            var attempts = Math.Max(1, retries);

            error = MemoryAccessError.None;

            // Missing-device errors usually mean an empty slot and should stop immediately. Other controller errors may
            // be transient, so they retain the configured retry budget and inter-transfer delay.
            for (int attempt = 0; attempt < attempts; ++attempt)
            {
                if (TryReadOnce(
                    access,
                    controllerIndex,
                    address,
                    command,
                    length,
                    accessKind,
                    flags,
                    out data,
                    out var currentErrorCode))
                {
                    error = MemoryAccessError.None;

                    ApplyDelay(options);

                    return true;
                }

                error = currentErrorCode;

                if (!retryMissingDevice
                 && SMBusErrorCodeUtilities.IsDeviceMissing(error))
                {
                    break;
                }

                ApplyDelay(options);
            }

            data = Array.Empty<byte>();

            return false;
        }

        /// <summary>
        /// Attempts to read a little-endian UInt16 value.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryReadUInt16LittleEndian(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            uint controllerIndex,
            ushort address,
            ushort command,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            int retries,
            out ushort value)
        {
            value = 0;

            if (!TryRead(
                access,
                options,
                controllerIndex,
                address,
                command,
                sizeof(ushort),
                accessKind,
                flags,
                retries,
                out var data)
             || data.Length < sizeof(ushort))
            {
                return false;
            }

            value = data.ToUInt16LittleEndian(0);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read once.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadOnce(
            IMemorySMBusAccess access,
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out byte[] data,
            out MemoryAccessError error)
        {
            return access.TryReadSMBus(controllerIndex, address, command, length, accessKind, flags, out data, out error);
        }

        /// <summary>
        /// Applies delay.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        private static void ApplyDelay(MemoryReaderOptions options)
        {
            int delay = options?.IOReadDelayMilliseconds ?? 0;

            if (delay > 0)
            {
                Thread.Sleep(delay);
            }
        }

        #endregion
    }
}
