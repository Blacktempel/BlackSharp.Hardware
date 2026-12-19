// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Devices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the NVMe probe util implementation used by the hardware monitoring system.
    /// </summary>
    public static class NvmeProbeUtil
    {
        #region Fields

        /// <summary>
        /// The byte offset of the serial number in the Identify Controller response.
        /// </summary>
        private const int IdentifySerialOffset = 4;

        /// <summary>
        /// The byte offset of the model number in the Identify Controller response.
        /// </summary>
        private const int IdentifyModelOffset = 24;

        /// <summary>
        /// The byte offset of the firmware revision in the Identify Controller response.
        /// </summary>
        private const int IdentifyFirmwareOffset = 64;

        /// <summary>
        /// The byte width of the Identify Controller serial number.
        /// </summary>
        internal const int IdentifySerialLength = 20;

        /// <summary>
        /// The byte width of the Identify Controller model number.
        /// </summary>
        internal const int IdentifyModelLength = 40;

        /// <summary>
        /// The byte width of the Identify Controller firmware revision.
        /// </summary>
        internal const int IdentifyFirmwareLength = 8;

        /// <summary>
        /// The byte count required to read the Identify Controller identity fields.
        /// </summary>
        internal const int MinimumIdentifyControllerLength = IdentifyFirmwareOffset + IdentifyFirmwareLength;

        #endregion

        #region Public

        /// <summary>
        /// Applies identify controller strings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="controllerData">The controller data used by the operation.</param>
        public static void ApplyIdentifyControllerStrings(StorageDevice device, byte[] controllerData)
        {
            IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(device, controllerData);
        }

        /// <summary>
        /// Reads ascii from the underlying device or platform.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The ascii value read from the underlying device or platform.</returns>
        public static string ReadAscii(byte[] data, int offset, int count)
        {
            if (data == null || offset < 0 || offset + count > data.Length)
            {
                return string.Empty;
            }

            return StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(data, offset, count));
        }

        /// <summary>
        /// Determines whether any non zero byte.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool HasAnyNonZeroByte(byte[] data)
        {
            if (data == null)
            {
                return false;
            }

            for (int i = 0; i < data.Length; ++i)
            {
                if (data[i] != 0)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Checks whether the response contains the complete serial, model, and firmware fields.
        /// </summary>
        /// <param name="data">The Identify Controller response.</param>
        /// <returns>Whether all three fixed-width fields fit in the response.</returns>
        internal static bool HasIdentifyControllerStrings(byte[] data)
        {
            return data != null && data.Length >= MinimumIdentifyControllerLength;
        }

        /// <summary>
        /// Reads the serial number from an Identify Controller response.
        /// </summary>
        /// <param name="data">The Identify Controller response.</param>
        /// <returns>The decoded serial number, or an empty string if the field is unavailable.</returns>
        internal static string ReadIdentifyControllerSerial(byte[] data)
        {
            return ReadAscii(data, IdentifySerialOffset, IdentifySerialLength);
        }

        /// <summary>
        /// Reads the model number from an Identify Controller response.
        /// </summary>
        /// <param name="data">The Identify Controller response.</param>
        /// <returns>The decoded model number, or an empty string if the field is unavailable.</returns>
        internal static string ReadIdentifyControllerModel(byte[] data)
        {
            return ReadAscii(data, IdentifyModelOffset, IdentifyModelLength);
        }

        /// <summary>
        /// Reads the firmware revision from an Identify Controller response.
        /// </summary>
        /// <param name="data">The Identify Controller response.</param>
        /// <returns>The decoded firmware revision, or an empty string if the field is unavailable.</returns>
        internal static string ReadIdentifyControllerFirmware(byte[] data)
        {
            return ReadAscii(data, IdentifyFirmwareOffset, IdentifyFirmwareLength);
        }

        #endregion
    }
}
