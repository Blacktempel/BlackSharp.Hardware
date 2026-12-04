// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.MacOS.Structures;
using CoreFoundation = BlackSharp.Core.Interop.MacOS.Native.CoreFoundation;
using CoreGraphics = BlackSharp.Core.Interop.MacOS.Native.CoreGraphics;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Routes macOS display enumeration to the operating system frameworks.
    /// </summary>
    internal sealed class MacOSDisplayApi : IMacOSDisplayApi
    {
        #region Public

        /// <inheritdoc/>
        public int GetActiveDisplayList(uint maximumDisplays, uint[] activeDisplays, out uint displayCount)
        {
            return CoreGraphics.CGGetActiveDisplayList(maximumDisplays, activeDisplays, out displayCount);
        }

        /// <inheritdoc/>
        public uint GetDisplayVendorNumber(uint displayID) => CoreGraphics.CGDisplayVendorNumber(displayID);

        /// <inheritdoc/>
        public uint GetDisplayModelNumber(uint displayID) => CoreGraphics.CGDisplayModelNumber(displayID);

        /// <inheritdoc/>
        public uint GetDisplaySerialNumber(uint displayID) => CoreGraphics.CGDisplaySerialNumber(displayID);

        /// <inheritdoc/>
        public CGSize GetDisplayScreenSize(uint displayID) => CoreGraphics.CGDisplayScreenSize(displayID);

        /// <inheritdoc/>
        public bool IsDisplayBuiltIn(uint displayID) => CoreGraphics.CGDisplayIsBuiltin(displayID) != 0;

        /// <inheritdoc/>
        public bool IsDisplayMain(uint displayID) => CoreGraphics.CGDisplayIsMain(displayID) != 0;

        /// <inheritdoc/>
        public IntPtr CopyDisplayMode(uint displayID) => CoreGraphics.CGDisplayCopyDisplayMode(displayID);

        /// <inheritdoc/>
        public IntPtr CopyAllDisplayModes(uint displayID) => CoreGraphics.CGDisplayCopyAllDisplayModes(displayID, IntPtr.Zero);

        /// <inheritdoc/>
        public long GetArrayCount(IntPtr array) => CoreFoundation.CFArrayGetCount(array).ToInt64();

        /// <inheritdoc/>
        public IntPtr GetArrayValue(IntPtr array, long index) => CoreFoundation.CFArrayGetValueAtIndex(array, new IntPtr(index));

        /// <inheritdoc/>
        public long GetDisplayModeWidth(IntPtr mode) => CoreGraphics.CGDisplayModeGetWidth(mode).ToInt64();

        /// <inheritdoc/>
        public long GetDisplayModeHeight(IntPtr mode) => CoreGraphics.CGDisplayModeGetHeight(mode).ToInt64();

        /// <inheritdoc/>
        public double GetDisplayModeRefreshRate(IntPtr mode) => CoreGraphics.CGDisplayModeGetRefreshRate(mode);

        /// <inheritdoc/>
        public void Release(IntPtr value) => CoreFoundation.CFRelease(value);

        #endregion
    }
}
