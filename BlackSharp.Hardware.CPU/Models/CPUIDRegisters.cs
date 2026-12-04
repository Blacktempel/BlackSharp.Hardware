// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Represents CPUID registers data.
    /// </summary>
    public readonly struct CPUIDRegisters
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUIDRegisters"/> class.
        /// </summary>
        /// <param name="eax">The eax used by the operation.</param>
        /// <param name="ebx">The ebx used by the operation.</param>
        /// <param name="ecx">The ecx used by the operation.</param>
        /// <param name="edx">The edx used by the operation.</param>
        public CPUIDRegisters(uint eax, uint ebx, uint ecx, uint edx)
        {
            Eax = eax;
            Ebx = ebx;
            Ecx = ecx;
            Edx = edx;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the eax.
        /// </summary>
        public uint Eax { get; }

        /// <summary>
        /// Gets the ebx.
        /// </summary>
        public uint Ebx { get; }

        /// <summary>
        /// Gets the ecx.
        /// </summary>
        public uint Ecx { get; }

        /// <summary>
        /// Gets the edx.
        /// </summary>
        public uint Edx { get; }

        #endregion
    }
}
