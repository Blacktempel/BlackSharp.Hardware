// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Imports Windows Runtime apartment and string functions from combase.dll.
    /// </summary>
    internal static class Combase
    {
        #region Fields

        /// <summary>
        /// Names the Windows DLL that exports the imported functions.
        /// </summary>
        private const string DLL_NAME = "combase.dll";

        #endregion

        #region Public

        /// <summary>
        /// Initializes the current thread for Windows Runtime calls.
        /// </summary>
        /// <param name="initializationType">The requested apartment model.</param>
        /// <returns>The initialization HRESULT.</returns>
        [DllImport(DLL_NAME, ExactSpelling = true)]
        public static extern int RoInitialize(uint initializationType);

        /// <summary>
        /// Balances a successful Windows Runtime initialization on the current thread.
        /// </summary>
        [DllImport(DLL_NAME, ExactSpelling = true)]
        public static extern void RoUninitialize();

        /// <summary>
        /// Gets a Windows Runtime class's activation factory interface.
        /// </summary>
        /// <param name="classID">The HSTRING containing the runtime class name.</param>
        /// <param name="interfaceID">The factory interface identifier.</param>
        /// <param name="factory">Receives the referenced factory interface pointer.</param>
        /// <returns>The activation HRESULT.</returns>
        [DllImport(DLL_NAME, ExactSpelling = true)]
        public static extern int RoGetActivationFactory(IntPtr classID, ref Guid interfaceID, out IntPtr factory);

        /// <summary>
        /// Creates an HSTRING from UTF-16 text.
        /// </summary>
        /// <param name="text">The source text.</param>
        /// <param name="length">The number of UTF-16 code units.</param>
        /// <param name="value">Receives the HSTRING handle.</param>
        /// <returns>The allocation HRESULT.</returns>
        [DllImport(DLL_NAME, CharSet = CharSet.Unicode, ExactSpelling = true)]
        public static extern int WindowsCreateString(string text, uint length, out IntPtr value);

        /// <summary>
        /// Gets the text buffer owned by an HSTRING.
        /// </summary>
        /// <param name="value">The HSTRING handle.</param>
        /// <param name="length">Receives the number of UTF-16 code units.</param>
        /// <returns>The UTF-16 buffer pointer.</returns>
        [DllImport(DLL_NAME, ExactSpelling = true)]
        public static extern IntPtr WindowsGetStringRawBuffer(IntPtr value, out uint length);

        /// <summary>
        /// Releases an HSTRING handle.
        /// </summary>
        /// <param name="value">The HSTRING handle to release.</param>
        /// <returns>The release HRESULT.</returns>
        [DllImport(DLL_NAME, ExactSpelling = true)]
        public static extern int WindowsDeleteString(IntPtr value);

        #endregion
    }
}
