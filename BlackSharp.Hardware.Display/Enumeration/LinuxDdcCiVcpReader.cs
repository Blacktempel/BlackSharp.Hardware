// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Linux.Native;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Reads DDC/CI VCP values from the I2C adapter associated with one DRM connector.
    /// </summary>
    internal static class LinuxDdcCiVcpReader
    {
        #region Fields

        /// <summary>
        /// Selects a target device on an i2c-dev adapter.
        /// </summary>
        private const uint I2CSlaveRequest = 0x0703;

        /// <summary>
        /// Identifies the DDC/CI monitor's seven-bit I2C address.
        /// </summary>
        private const int MonitorAddress = 0x37;

        /// <summary>
        /// Defines the byte count of a Get VCP Feature reply.
        /// </summary>
        private const int ReplyLength = 11;

        /// <summary>
        /// Identifies the DDC/CI reply length and protocol flag.
        /// </summary>
        private const byte ReplyLengthByte = 0x88;

        /// <summary>
        /// Identifies the monitor as the source of a DDC/CI reply.
        /// </summary>
        private const byte ReplySourceAddress = 0x6E;

        /// <summary>
        /// Seeds the checksum of a reply addressed to the host.
        /// </summary>
        private const byte ReplyChecksumSeed = 0x50;

        /// <summary>
        /// Identifies a Get VCP Feature response.
        /// </summary>
        private const byte GetVCPReplyOpcode = 0x02;

        /// <summary>
        /// Identifies the standard VCP brightness feature.
        /// </summary>
        private const byte BrightnessCode = 0x10;

        /// <summary>
        /// Identifies the standard VCP power-mode feature.
        /// </summary>
        private const byte PowerModeCode = 0xD6;

        #endregion

        #region Internal

        /// <summary>
        /// Reads the current values of supported VCP features.
        /// </summary>
        /// <param name="connectorPath">The connected external DRM connector directory.</param>
        /// <param name="brightness">Receives brightness, if supported.</param>
        /// <param name="brightnessMaximum">Receives the brightness maximum, if supported.</param>
        /// <param name="powerMode">Receives the raw power-mode code, if supported.</param>
        internal static void Read(
            string connectorPath,
            out uint? brightness,
            out uint? brightnessMaximum,
            out uint? powerMode)
        {
            brightness        = null;
            brightnessMaximum = null;
            powerMode         = null;

            if (!TryGetDevicePath(connectorPath, out var devicePath))
            {
                return;
            }

            try
            {
                using var stream = new FileStream(devicePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

                if (LibC.ioctl(stream.SafeFileHandle, (UIntPtr)I2CSlaveRequest, new IntPtr(MonitorAddress)) < 0)
                {
                    return;
                }

                if (TryReadFeature(stream, BrightnessCode, out var currentBrightness, out var maximumBrightness))
                {
                    brightness = currentBrightness;
                    brightnessMaximum = maximumBrightness;
                }

                if (TryReadFeature(stream, PowerModeCode, out var currentPowerMode, out _))
                {
                    powerMode = currentPowerMode;
                }
            }
            catch (IOException)
            {
                // A disconnected or inaccessible I2C adapter simply has no VCP values.
            }
            catch (UnauthorizedAccessException)
            {
                // i2c-dev access is permission controlled; display discovery still succeeds.
            }
        }

        /// <summary>
        /// Validates and decodes a Get VCP Feature reply.
        /// </summary>
        /// <param name="reply">The bytes returned by the monitor.</param>
        /// <param name="featureCode">The requested VCP feature code.</param>
        /// <param name="current">Receives the current value.</param>
        /// <param name="maximum">Receives the maximum value.</param>
        /// <returns><see langword="true"/> when the reply matches the request and its checksum is valid.</returns>
        internal static bool TryParseReply(byte[] reply, byte featureCode, out uint current, out uint maximum)
        {
            current = 0;
            maximum = 0;

            if (reply == null || reply.Length < ReplyLength
             || reply[0] != ReplySourceAddress
             || reply[1] != ReplyLengthByte
             || reply[2] != GetVCPReplyOpcode
             || reply[3] != 0
             || reply[4] != featureCode)
            {
                return false;
            }

            byte checksum = ReplyChecksumSeed;

            for (int index = 0; index < ReplyLength; ++index)
            {
                checksum ^= reply[index];
            }

            if (checksum != 0)
            {
                return false;
            }

            maximum = (uint)((reply[6] << 8) | reply[7]);
            current = (uint)((reply[8] << 8) | reply[9]);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves the DRM connector's DDC symlink to its i2c-dev device node.
        /// </summary>
        private static bool TryGetDevicePath(string connectorPath, out string devicePath)
        {
            devicePath = string.Empty;

            var linkPath = Path.Combine(connectorPath, "ddc");

            var targetBytes = new byte[256];
            var length = LibC.readlink(linkPath, targetBytes, (UIntPtr)targetBytes.Length).ToInt64();

            if (length <= 0 || length >= targetBytes.Length)
            {
                return false;
            }

            var targetName = Path.GetFileName(Encoding.UTF8.GetString(targetBytes, 0, (int)length).TrimEnd('/'));

            if (!targetName.StartsWith("i2c-", StringComparison.Ordinal)
             || !int.TryParse(targetName.Substring(4), NumberStyles.None, CultureInfo.InvariantCulture, out var busNumber)
             || busNumber < 0)
            {
                return false;
            }

            devicePath = "/dev/i2c-" + busNumber.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        /// <summary>
        /// Sends a read-only DDC/CI Get VCP request and validates its response.
        /// </summary>
        private static bool TryReadFeature(FileStream stream, byte featureCode, out uint current, out uint maximum)
        {
            current = 0;
            maximum = 0;

            var request = new byte[] { 0x51, 0x82, 0x01, featureCode, 0 };

            byte checksum = ReplySourceAddress;

            for (int index = 0; index < request.Length - 1; ++index)
            {
                checksum ^= request[index];
            }

            request[request.Length - 1] = checksum;

            stream.Write(request, 0, request.Length);
            Thread.Sleep(50);

            var reply = new byte[ReplyLength];
            var received = stream.Read(reply, 0, reply.Length);

            return received == ReplyLength
                && TryParseReply(reply, featureCode, out current, out maximum);
        }

        #endregion
    }
}
