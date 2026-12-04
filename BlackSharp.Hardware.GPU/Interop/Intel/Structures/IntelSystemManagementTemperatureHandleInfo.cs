// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management temperature handle info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct IntelSystemManagementTemperatureHandleInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelSystemManagementTemperatureHandleInfo"/> class.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        public IntelSystemManagementTemperatureHandleInfo(IntPtr handle, IntelSystemManagementTemperatureSensorType type)
        {
            Handle = handle;
            Type   = type;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the native handle owned or referenced by this instance.
        /// </summary>
        public IntPtr Handle { get; }

        /// <summary>
        /// Gets the type.
        /// </summary>
        public IntelSystemManagementTemperatureSensorType Type { get; }

        #endregion
    }
}
