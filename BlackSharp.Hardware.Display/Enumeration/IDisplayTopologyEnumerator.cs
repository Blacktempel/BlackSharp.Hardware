// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Defines the contract for display topology operations.
    /// </summary>
    public interface IDisplayTopologyEnumerator
    {
        #region Public

        /// <summary>
        /// Retrieves display topology keys.
        /// </summary>
        /// <returns>The requested display topology keys entries.</returns>
        IReadOnlyList<string> GetDisplayTopologyKeys();

        #endregion
    }
}
