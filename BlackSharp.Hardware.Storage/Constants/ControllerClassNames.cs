// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the controller class names implementation used by the hardware monitoring system.
    /// </summary>
    internal static class ControllerClassNames
    {
        #region Fields

        /// <summary>
        /// Defines the fixed USB value used by this component.
        /// </summary>
        public const string Usb = "USB";

        /// <summary>
        /// Defines the fixed SAS value used by this component.
        /// </summary>
        public const string Sas = "SAS";

        /// <summary>
        /// Defines the fixed raid value used by this component.
        /// </summary>
        public const string Raid = "RAID";

        /// <summary>
        /// Defines the fixed SCSI adapter value used by this component.
        /// </summary>
        public const string ScsiAdapter = "SCSIAdapter";

        #endregion
    }
}
