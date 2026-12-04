// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Monitoring
{
    /// <summary>
    /// Provides decisions based on a hardware item's latest refresh status.
    /// </summary>
    public static class HardwareRefreshStatusUtilities
    {
        #region Public

        /// <summary>
        /// Determines whether a discovered hardware item should replace an existing item.
        /// </summary>
        /// <param name="hardware">The existing hardware item.</param>
        /// <returns>
        /// <see langword="true"/> when the item reports a failed latest refresh; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        public static bool ShouldReplace(IHardware hardware)
        {
            return hardware is IHardwareRefreshStatus refreshStatus
                && !refreshStatus.LastRefreshSucceeded;
        }

        #endregion
    }
}
