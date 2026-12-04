// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.MacOS.Structures;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Abstracts the CoreGraphics and CoreFoundation calls required for macOS display enumeration.
    /// </summary>
    internal interface IMacOSDisplayApi
    {
        #region Public

        /// <summary>
        /// Gets the value produced by the GetActiveDisplayList operation.
        /// </summary>
        int GetActiveDisplayList(uint maximumDisplays, uint[] activeDisplays, out uint displayCount);

        /// <summary>
        /// Gets the value produced by the GetDisplayVendorNumber operation.
        /// </summary>
        uint GetDisplayVendorNumber(uint displayID);

        /// <summary>
        /// Gets the value produced by the GetDisplayModelNumber operation.
        /// </summary>
        uint GetDisplayModelNumber(uint displayID);

        /// <summary>
        /// Gets the value produced by the GetDisplaySerialNumber operation.
        /// </summary>
        uint GetDisplaySerialNumber(uint displayID);

        /// <summary>
        /// Gets the value produced by the GetDisplayScreenSize operation.
        /// </summary>
        CGSize GetDisplayScreenSize(uint displayID);

        /// <summary>
        /// Determines the value produced by the IsDisplayBuiltIn operation.
        /// </summary>
        bool IsDisplayBuiltIn(uint displayID);

        /// <summary>
        /// Determines the value produced by the IsDisplayMain operation.
        /// </summary>
        bool IsDisplayMain(uint displayID);

        /// <summary>
        /// Executes the CopyDisplayMode operation.
        /// </summary>
        IntPtr CopyDisplayMode(uint displayID);

        /// <summary>
        /// Executes the CopyAllDisplayModes operation.
        /// </summary>
        IntPtr CopyAllDisplayModes(uint displayID);

        /// <summary>
        /// Gets the value produced by the GetArrayCount operation.
        /// </summary>
        long GetArrayCount(IntPtr array);

        /// <summary>
        /// Gets the value produced by the GetArrayValue operation.
        /// </summary>
        IntPtr GetArrayValue(IntPtr array, long index);

        /// <summary>
        /// Gets the value produced by the GetDisplayModeWidth operation.
        /// </summary>
        long GetDisplayModeWidth(IntPtr mode);

        /// <summary>
        /// Gets the value produced by the GetDisplayModeHeight operation.
        /// </summary>
        long GetDisplayModeHeight(IntPtr mode);

        /// <summary>
        /// Gets the value produced by the GetDisplayModeRefreshRate operation.
        /// </summary>
        double GetDisplayModeRefreshRate(IntPtr mode);

        /// <summary>
        /// Releases the supplied native object.
        /// </summary>
        void Release(IntPtr value);

        #endregion
    }
}
