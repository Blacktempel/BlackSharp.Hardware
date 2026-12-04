// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Delegates
{
    /// <summary>
    /// Contains delegate definitions used by the Intel GPU system management interop layer.
    /// </summary>
    internal static class IntelGpuSystemManagementDelegates
    {
        #region Delegates

        /// <summary>
        /// Represents the callback used to process Intel system management component enumerator.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="handles">The handles used by the operation.</param>
        /// <returns>The Intel system management component enumerator result.</returns>
        internal delegate IntelSystemManagementResult IntelSystemManagementComponentEnumerator(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] handles);

        /// <summary>
        /// Represents a callback that attempts to get Intel system management properties.
        /// </summary>
        /// <typeparam name="TProperties">The properties type.</typeparam>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal delegate bool TryGetIntelSystemManagementProperties<TProperties>(
            IntPtr handle,
            out TProperties properties);

        #endregion
    }
}
