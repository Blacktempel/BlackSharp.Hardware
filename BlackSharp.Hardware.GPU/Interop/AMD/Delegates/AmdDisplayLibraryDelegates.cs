// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.AMD.Delegates
{
    /// <summary>
    /// Contains delegate definitions used by the AMD Display Library interop layer.
    /// </summary>
    internal static class AmdDisplayLibraryDelegates
    {
        #region Delegates

        /// <summary>
        /// Represents the callback used to process memory alloc.
        /// </summary>
        /// <param name="size">The size used by the operation.</param>
        /// <returns>The memory alloc delegate result.</returns>
        internal delegate IntPtr AmdDisplayLibraryMemoryAllocDelegate(int size);

        #endregion
    }
}
