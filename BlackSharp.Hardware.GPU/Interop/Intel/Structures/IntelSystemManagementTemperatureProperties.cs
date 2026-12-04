// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management temperature properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementTemperatureProperties
    {
        #region Fields

        /// <summary>
        /// Carries the stype value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementStructureType         Stype;

        /// <summary>
        /// Carries the P next value exchanged with the native API.
        /// </summary>
        public IntPtr                                     PNext;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementTemperatureSensorType Type;

        /// <summary>
        /// Carries the on subdevice value exchanged with the native API.
        /// </summary>
        public byte                                       OnSubdevice;

        /// <summary>
        /// Carries the subdevice ID value exchanged with the native API.
        /// </summary>
        public uint                                       SubdeviceID;

        /// <summary>
        /// Carries the max temperature value exchanged with the native API.
        /// </summary>
        public double                                     MaxTemperature;

        /// <summary>
        /// Carries the is critical temp supported value exchanged with the native API.
        /// </summary>
        public byte                                       IsCriticalTempSupported;

        /// <summary>
        /// Carries the is threshold 1 supported value exchanged with the native API.
        /// </summary>
        public byte                                       IsThreshold1Supported;

        /// <summary>
        /// Carries the is threshold 2 supported value exchanged with the native API.
        /// </summary>
        public byte                                       IsThreshold2Supported;

        #endregion
    }
}
