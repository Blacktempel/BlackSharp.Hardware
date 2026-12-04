// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the cm device registry property raw implementation used by the hardware monitoring system.
    /// </summary>
    internal static class CmDeviceRegistryPropertyRaw
    {
        #region Fields

        /// <summary>
        /// Defines the fixed device description value used by this component.
        /// </summary>
        public const uint DeviceDescription = 0x00000001;

        /// <summary>
        /// Defines the fixed driver value used by this component.
        /// </summary>
        public const uint Driver = 0x0000000A;

        /// <summary>
        /// Defines the fixed friendly name value used by this component.
        /// </summary>
        public const uint FriendlyName = 0x0000000D;

        /// <summary>
        /// Defines the fixed physical device object name value used by this component.
        /// </summary>
        public const uint PhysicalDeviceObjectName = 0x0000000F;

        #endregion
    }
}
