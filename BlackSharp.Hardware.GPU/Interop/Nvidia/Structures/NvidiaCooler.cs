// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA cooler data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaCooler
    {
        #region Fields

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public int Type;

        /// <summary>
        /// Carries the controller value exchanged with the native API.
        /// </summary>
        public int Controller;

        /// <summary>
        /// Defines the default min used when no explicit value is supplied.
        /// </summary>
        public int DefaultMin;

        /// <summary>
        /// Defines the default max used when no explicit value is supplied.
        /// </summary>
        public int DefaultMax;

        /// <summary>
        /// Carries the current min value exchanged with the native API.
        /// </summary>
        public int CurrentMin;

        /// <summary>
        /// Carries the current max value exchanged with the native API.
        /// </summary>
        public int CurrentMax;

        /// <summary>
        /// Carries the current level value exchanged with the native API.
        /// </summary>
        public int CurrentLevel;

        /// <summary>
        /// Defines the default policy used when no explicit value is supplied.
        /// </summary>
        public int DefaultPolicy;

        /// <summary>
        /// Carries the current policy value exchanged with the native API.
        /// </summary>
        public int CurrentPolicy;

        /// <summary>
        /// Carries the target value exchanged with the native API.
        /// </summary>
        public int Target;

        /// <summary>
        /// Carries the control type value exchanged with the native API.
        /// </summary>
        public int ControlType;

        /// <summary>
        /// Carries the active value exchanged with the native API.
        /// </summary>
        public int Active;

        #endregion
    }
}
