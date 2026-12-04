// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT DEVICE INFO data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct HPT_DEVICE_INFO
    {
        #region Fields

        /// <summary>
        /// Carries the controller ID value exchanged with the native API.
        /// </summary>
        public byte ControllerID;

        /// <summary>
        /// Carries the path ID value exchanged with the native API.
        /// </summary>
        public byte PathID;

        /// <summary>
        /// Carries the target ID value exchanged with the native API.
        /// </summary>
        public byte TargetID;

        /// <summary>
        /// Carries the device mode setting value exchanged with the native API.
        /// </summary>
        public byte DeviceModeSetting;

        /// <summary>
        /// Carries the device type value exchanged with the native API.
        /// </summary>
        public byte DeviceType;

        /// <summary>
        /// Carries the usable mode value exchanged with the native API.
        /// </summary>
        public byte UsableMode;

        /// <summary>
        /// Carries the feature flags 1 value exchanged with the native API.
        /// </summary>
        public byte FeatureFlags1;

        /// <summary>
        /// Carries the feature flags 2 value exchanged with the native API.
        /// </summary>
        public byte FeatureFlags2;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public uint Flags;

        /// <summary>
        /// Carries the identify data value exchanged with the native API.
        /// </summary>
        public HPT_IDENTIFY_DATA2 IdentifyData;

        #endregion
    }
}
