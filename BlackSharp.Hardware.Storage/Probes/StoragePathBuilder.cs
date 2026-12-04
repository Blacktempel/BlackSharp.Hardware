// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the storage path builder implementation used by the hardware monitoring system.
    /// </summary>
    public static class StoragePathBuilder
    {
        #region Public

        /// <summary>
        /// Builds SCSI port path.
        /// </summary>
        /// <param name="portNumber">The port number used by the operation.</param>
        /// <returns>The constructed SCSI port path value.</returns>
        public static string BuildScsiPortPath(byte portNumber)
        {
            return $@"{PathConstants.ScsiDevicePathPrefix}{portNumber}:";
        }

        #endregion
    }
}
