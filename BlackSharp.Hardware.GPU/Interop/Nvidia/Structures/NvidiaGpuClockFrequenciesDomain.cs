// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA GPU clock frequencies domain data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaGpuClockFrequenciesDomain
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGpuClockFrequenciesDomain"/> structure.
        /// </summary>
        /// <param name="frequency">The frequency used by the operation.</param>
        /// <param name="isPresent">Whether the domain is present.</param>
        internal NvidiaGpuClockFrequenciesDomain(uint frequency, bool isPresent)
        {
            _isPresent = isPresent ? 1u : 0u;
            Frequency  = frequency;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Carries the is present value exchanged with the native API.
        /// </summary>
        private readonly uint _isPresent;

        /// <summary>
        /// Carries the frequency value exchanged with the native API.
        /// </summary>
        public uint           Frequency;

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether the present condition is present.
        /// </summary>
        public bool IsPresent => (_isPresent & 1) != 0;

        #endregion
    }
}
