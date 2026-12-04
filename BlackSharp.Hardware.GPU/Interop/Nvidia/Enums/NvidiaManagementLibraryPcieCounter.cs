// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA management library PCIe counter values.
    /// </summary>
    internal enum NvidiaManagementLibraryPcieCounter
    {
        /// <summary>
        /// Identifies the tx bytes NVIDIA management library PCIe counter option.
        /// </summary>
        TxBytes = 0,

        /// <summary>
        /// Identifies the rx bytes NVIDIA management library PCIe counter option.
        /// </summary>
        RxBytes = 1,
    }
}
