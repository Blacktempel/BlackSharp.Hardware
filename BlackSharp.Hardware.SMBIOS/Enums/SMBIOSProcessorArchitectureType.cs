// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SMBIOS.Enums
{
    /// <summary>
    /// Defines the processor architecture type values used by SMBIOS processor-specific blocks.
    /// </summary>
    public enum SMBIOSProcessorArchitectureType : byte
    {
        /// <summary>
        /// Indicates that the value is reserved.
        /// </summary>
        Reserved    = 0x00,

        /// <summary>
        /// Identifies the IA-32 architecture.
        /// </summary>
        IA32        = 0x01,

        /// <summary>
        /// Identifies the x64 architecture.
        /// </summary>
        X64         = 0x02,

        /// <summary>
        /// Identifies the Intel Itanium architecture.
        /// </summary>
        Itanium     = 0x03,

        /// <summary>
        /// Identifies the 32-bit ARM architecture.
        /// </summary>
        AArch32     = 0x04,

        /// <summary>
        /// Identifies the 64-bit ARM architecture.
        /// </summary>
        AArch64     = 0x05,

        /// <summary>
        /// Identifies the 32-bit RISC-V architecture.
        /// </summary>
        RISCV32     = 0x06,

        /// <summary>
        /// Identifies the 64-bit RISC-V architecture.
        /// </summary>
        RISCV64     = 0x07,

        /// <summary>
        /// Identifies the 128-bit RISC-V architecture.
        /// </summary>
        RISCV128    = 0x08,

        /// <summary>
        /// Identifies the 32-bit LoongArch architecture.
        /// </summary>
        LoongArch32 = 0x09,

        /// <summary>
        /// Identifies the 64-bit LoongArch architecture.
        /// </summary>
        LoongArch64 = 0x0A,
    }
}
