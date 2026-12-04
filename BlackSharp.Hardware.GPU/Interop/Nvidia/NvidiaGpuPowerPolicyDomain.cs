// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia
{
    /// <summary>
    /// Names the known NVIDIA power-policy domain indices.
    /// </summary>
    internal static class NvidiaGpuPowerPolicyDomain
    {
        #region Fields

        /// <summary>
        /// Identifies aggregate GPU board power.
        /// </summary>
        public const int BoardPower = 2;

        /// <summary>
        /// Identifies the first additional board-power channel.
        /// </summary>
        public const int BoardPower1 = 7;

        /// <summary>
        /// Identifies the second additional board-power channel.
        /// </summary>
        public const int BoardPower2 = 8;

        /// <summary>
        /// Identifies board-input current.
        /// </summary>
        public const int BoardInputCurrent = 9;

        /// <summary>
        /// Identifies MSVDD current.
        /// </summary>
        public const int MsvddCurrent = 13;

        /// <summary>
        /// Identifies NVVDD current.
        /// </summary>
        public const int NvvddCurrent = 14;

        #endregion
    }
}
