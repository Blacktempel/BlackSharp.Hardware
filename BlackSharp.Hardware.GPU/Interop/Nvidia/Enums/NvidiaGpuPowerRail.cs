// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Identifies electrical rails reported by the NVIDIA power monitor.
    /// </summary>
    internal enum NvidiaGpuPowerRail
    {
        /// <summary>
        /// Identifies a channel with an unspecified rail.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Identifies the GPU core regulator output.
        /// </summary>
        CoreOutput = 1,

        /// <summary>
        /// Identifies the FBVDD memory supply output.
        /// </summary>
        MemoryOutput = 2,

        /// <summary>
        /// Identifies the FBVDDQ memory supply output.
        /// </summary>
        MemoryQOutput = 3,

        /// <summary>
        /// Identifies the FBVDD_Q memory supply output.
        /// </summary>
        MemoryAlternateQOutput = 4,

        /// <summary>
        /// Identifies the PEXVDD supply output.
        /// </summary>
        PexVddOutput = 5,

        /// <summary>
        /// Identifies the A3V3 supply output.
        /// </summary>
        A3V3Output = 6,

        /// <summary>
        /// Identifies the 3V3NV supply output.
        /// </summary>
        V3V3NvOutput = 7,

        /// <summary>
        /// Identifies the total GPU supply output.
        /// </summary>
        TotalGpuOutput = 8,

        /// <summary>
        /// Identifies the GPU-side FBVDDQ supply output.
        /// </summary>
        MemoryQGpuOutput = 9,

        /// <summary>
        /// Identifies the memory-side FBVDDQ supply output.
        /// </summary>
        MemoryQMemOutput = 10,

        /// <summary>
        /// Identifies the SRAM supply output.
        /// </summary>
        SramOutput = 11,

        /// <summary>
        /// Identifies the MSVDD supply rail.
        /// </summary>
        Msvdd = 16,

        /// <summary>
        /// Identifies the 12VHPWR connector input.
        /// </summary>
        Connector12VHPWRInput = 218,

        /// <summary>
        /// Identifies the PEX12V1 input.
        /// </summary>
        Pcie12V1Input = 222,

        /// <summary>
        /// Identifies the second board input total.
        /// </summary>
        Board2Input = 223,

        /// <summary>
        /// Identifies the first high-voltage input.
        /// </summary>
        HighVoltage0Input = 224,

        /// <summary>
        /// Identifies the second high-voltage input.
        /// </summary>
        HighVoltage1Input = 225,

        /// <summary>
        /// Identifies the NVVDD1 core supply input.
        /// </summary>
        Core1Input = 226,

        /// <summary>
        /// Identifies the NVVDD2 core supply input.
        /// </summary>
        Core2Input = 227,

        /// <summary>
        /// Identifies external 8-pin input index 2.
        /// </summary>
        External8Pin2Input = 228,

        /// <summary>
        /// Identifies external 8-pin input index 3.
        /// </summary>
        External8Pin3Input = 229,

        /// <summary>
        /// Identifies external 8-pin input index 4.
        /// </summary>
        External8Pin4Input = 230,

        /// <summary>
        /// Identifies external 8-pin input index 5.
        /// </summary>
        External8Pin5Input = 231,

        /// <summary>
        /// Identifies miscellaneous input index 0.
        /// </summary>
        Misc0Input = 232,

        /// <summary>
        /// Identifies miscellaneous input index 1.
        /// </summary>
        Misc1Input = 233,

        /// <summary>
        /// Identifies miscellaneous input index 2.
        /// </summary>
        Misc2Input = 234,

        /// <summary>
        /// Identifies miscellaneous input index 3.
        /// </summary>
        Misc3Input = 235,

        /// <summary>
        /// Identifies the first USB-C supply input.
        /// </summary>
        UsbC0Input = 236,

        /// <summary>
        /// Identifies the second USB-C supply input.
        /// </summary>
        UsbC1Input = 237,

        /// <summary>
        /// Identifies the first fan supply input.
        /// </summary>
        Fan0Input = 238,

        /// <summary>
        /// Identifies the second fan supply input.
        /// </summary>
        Fan1Input = 239,

        /// <summary>
        /// Identifies the SRAM supply input.
        /// </summary>
        SramInput = 240,

        /// <summary>
        /// Identifies the Power Plane (PP) source input channel <c>IN_PWR_SRC_PP</c>.
        /// </summary>
        PPSourceInput = 241,

        /// <summary>
        /// Identifies the 3.3 V Power Plane (PP) supply input.
        /// </summary>
        PP3V3Input = 242,

        /// <summary>
        /// Identifies the 3.3 V MAIN supply input.
        /// </summary>
        Main3V3Input = 243,

        /// <summary>
        /// Identifies the 3.3 V always-on supply input.
        /// </summary>
        AlwaysOn3V3Input = 244,

        /// <summary>
        /// Identifies the board input total.
        /// </summary>
        BoardInput = 245,

        /// <summary>
        /// Identifies the GPU core regulator input.
        /// </summary>
        CoreInput = 246,

        /// <summary>
        /// Identifies the FBVDD memory supply input.
        /// </summary>
        MemoryInput = 247,

        /// <summary>
        /// Identifies the FBVDDQ memory supply input.
        /// </summary>
        MemoryQInput = 248,

        /// <summary>
        /// Identifies the FBVDD_Q memory supply input.
        /// </summary>
        MemoryAlternateQInput = 249,

        /// <summary>
        /// Identifies external 8-pin input index 0.
        /// </summary>
        External8Pin0Input = 250,

        /// <summary>
        /// Identifies external 8-pin input index 1.
        /// </summary>
        External8Pin1Input = 251,

        /// <summary>
        /// Identifies external 6-pin input index 0.
        /// </summary>
        External6Pin0Input = 252,

        /// <summary>
        /// Identifies external 6-pin input index 1.
        /// </summary>
        External6Pin1Input = 253,

        /// <summary>
        /// Identifies the PCI Express 3.3 V input.
        /// </summary>
        Pcie3V3Input = 254,

        /// <summary>
        /// Identifies the PCI Express 12 V input.
        /// </summary>
        Pcie12VInput = 255,
    }
}
