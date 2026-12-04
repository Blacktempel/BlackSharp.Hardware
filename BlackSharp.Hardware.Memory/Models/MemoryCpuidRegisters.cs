// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Contains the four registers returned by CPUID.
    /// </summary>
    public readonly struct MemoryCpuidRegisters
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryCpuidRegisters"/> structure.
        /// </summary>
        /// <param name="eax">The EAX register value.</param>
        /// <param name="ebx">The EBX register value.</param>
        /// <param name="ecx">The ECX register value.</param>
        /// <param name="edx">The EDX register value.</param>
        public MemoryCpuidRegisters(uint eax, uint ebx, uint ecx, uint edx)
        {
            Eax = eax;
            Ebx = ebx;
            Ecx = ecx;
            Edx = edx;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the EAX register value.
        /// </summary>
        public uint Eax { get; }

        /// <summary>
        /// Gets the EBX register value.
        /// </summary>
        public uint Ebx { get; }

        /// <summary>
        /// Gets the ECX register value.
        /// </summary>
        public uint Ecx { get; }

        /// <summary>
        /// Gets the EDX register value.
        /// </summary>
        public uint Edx { get; }

        #endregion
    }
}
