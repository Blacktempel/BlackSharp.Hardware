// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Models;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Defines the contract for display device operations.
    /// </summary>
    public interface IDisplayDeviceEnumerator
    {
        #region Public

        /// <summary>
        /// Retrieves displays.
        /// </summary>
        /// <returns>The requested displays entries.</returns>
        IReadOnlyList<DisplayDeviceInfo> GetDisplays();

        #endregion
    }
}
