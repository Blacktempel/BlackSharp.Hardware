// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the Intel NVMe probe util implementation used by the hardware monitoring system.
    /// </summary>
    public static class IntelNvmeProbeUtil
    {
        #region Public

        /// <summary>
        /// Applies identify controller strings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="controllerData">The controller data used by the operation.</param>
        public static void ApplyIdentifyControllerStrings(StorageDevice device, byte[] controllerData)
        {
            if (device == null || !NvmeProbeUtil.HasIdentifyControllerStrings(controllerData))
            {
                return;
            }

            var serial   = NvmeProbeUtil.ReadIdentifyControllerSerial  (controllerData);
            var model    = NvmeProbeUtil.ReadIdentifyControllerModel   (controllerData);
            var firmware = NvmeProbeUtil.ReadIdentifyControllerFirmware(controllerData);

            var serialOk   = IsPlausibleNvmeIdentifyField(serial  , NvmeProbeUtil.IdentifySerialLength  );
            var modelOk    = IsPlausibleNvmeIdentifyField(model   , NvmeProbeUtil.IdentifyModelLength   );
            var firmwareOk = IsPlausibleNvmeIdentifyField(firmware, NvmeProbeUtil.IdentifyFirmwareLength);

            if (!serialOk && !modelOk && !firmwareOk)
            {
                return;
            }

            //Prefer using Serial Number from Identify Controller data, as IOCTL_STORAGE_QUERY_PROPERTY may
            //return a different value which does not match the drive's actual serial number.
            if (serialOk)
            {
                serial              = StringUtilities.TrimNullPadding(serial);
                device.SerialNumber = serial;
            }

            if (modelOk)
            {
                model = StringUtilities.TrimNullPadding(model);

                if (string.IsNullOrWhiteSpace(device.ProductName)
                 || device.ProductName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase)
                 || device.ProductName.Equals(StorageTextConstants.DiskDrive, StringComparison.OrdinalIgnoreCase))
                {
                    device.ProductName = model;
                }

                if (string.IsNullOrWhiteSpace(device.DisplayName)
                 || device.DisplayName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase)
                 || device.DisplayName.Equals(StorageTextConstants.DiskDrive, StringComparison.OrdinalIgnoreCase))
                {
                    device.DisplayName = model;
                }
            }

            //Prefer using Firmware / Revision from Identify Controller data, as IOCTL_STORAGE_QUERY_PROPERTY may
            //return a different value which does not match the drive's actual version.
            if (firmwareOk)
            {
                firmware               = StringUtilities.TrimNullPadding(firmware);
                device.ProductRevision = firmware;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether plausible NVMe identify field.
        /// </summary>
        /// <param name="value">The value to use for is plausible NVMe identify field.</param>
        /// <param name="maxLength">The max length used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsPlausibleNvmeIdentifyField(string value, int maxLength)
        {
            // Reject erased, blank, and control-character-heavy fields so bridge noise is not mistaken for NVMe identify text.
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            value = StringUtilities.TrimNullPadding(value);

            if (value.Length == 0 || value.Length > maxLength)
            {
                return false;
            }

            int printableCount    = 0;
            int alphaNumericCount = 0;

            // Classify every character to reject binary payloads masquerading as NVMe identity text.
            for (int i = 0; i < value.Length; ++i)
            {
                char c = value[i];

                if (char.IsLetterOrDigit(c))
                {
                    ++alphaNumericCount;
                }

                if (c >= 0x20 && c <= 0x7E)
                {
                    ++printableCount;
                    continue;
                }

                return false;
            }

            if (printableCount != value.Length)
            {
                return false;
            }

            return alphaNumericCount > 0;
        }

        #endregion
    }
}
