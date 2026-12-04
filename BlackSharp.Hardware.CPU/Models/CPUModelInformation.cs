// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the CPU model information implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CPUModelInformation
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUModelInformation"/> class.
        /// </summary>
        /// <param name="microarchitecture">The microarchitecture used by the operation.</param>
        /// <param name="platform">The platform used by the operation.</param>
        internal CPUModelInformation(string microarchitecture, string platform)
        {
            Microarchitecture = microarchitecture ?? string.Empty;
            Platform          = platform          ?? string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the microarchitecture.
        /// </summary>
        public string Microarchitecture { get; }

        /// <summary>
        /// Gets the platform.
        /// </summary>
        public string Platform { get; }

        #endregion
    }
}
