// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Display.Interop.Windows.Structures
{
    /// <summary>
    /// Represents dev mode data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DevMode
    {
        #region Fields

        /// <summary>
        /// Carries the device name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        /// <summary>
        /// Carries the spec version value exchanged with the native API.
        /// </summary>
        public ushort SpecVersion;

        /// <summary>
        /// Carries the driver version value exchanged with the native API.
        /// </summary>
        public ushort DriverVersion;

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public ushort Size;

        /// <summary>
        /// Carries the driver extra value exchanged with the native API.
        /// </summary>
        public ushort DriverExtra;

        /// <summary>
        /// Carries the fields value exchanged with the native API.
        /// </summary>
        public uint   Fields;

        /// <summary>
        /// Carries the position X value exchanged with the native API.
        /// </summary>
        public int    PositionX;

        /// <summary>
        /// Carries the position Y value exchanged with the native API.
        /// </summary>
        public int    PositionY;

        /// <summary>
        /// Carries the display orientation value exchanged with the native API.
        /// </summary>
        public uint   DisplayOrientation;

        /// <summary>
        /// Carries the display fixed output value exchanged with the native API.
        /// </summary>
        public uint   DisplayFixedOutput;

        /// <summary>
        /// Carries the color value exchanged with the native API.
        /// </summary>
        public short  Color;

        /// <summary>
        /// Carries the duplex value exchanged with the native API.
        /// </summary>
        public short  Duplex;

        /// <summary>
        /// Carries the Y resolution value exchanged with the native API.
        /// </summary>
        public short  YResolution;

        /// <summary>
        /// Carries the TT option value exchanged with the native API.
        /// </summary>
        public short  TTOption;

        /// <summary>
        /// Carries the collate value exchanged with the native API.
        /// </summary>
        public short  Collate;

        /// <summary>
        /// Carries the form name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string FormName;

        /// <summary>
        /// Carries the log pixels value exchanged with the native API.
        /// </summary>
        public ushort LogPixels;

        /// <summary>
        /// Carries the bits per pixel value exchanged with the native API.
        /// </summary>
        public uint   BitsPerPixel;

        /// <summary>
        /// Carries the pixels width value exchanged with the native API.
        /// </summary>
        public uint   PixelsWidth;

        /// <summary>
        /// Carries the pixels height value exchanged with the native API.
        /// </summary>
        public uint   PixelsHeight;

        /// <summary>
        /// Carries the display flags value exchanged with the native API.
        /// </summary>
        public uint   DisplayFlags;

        /// <summary>
        /// Carries the display frequency value exchanged with the native API.
        /// </summary>
        public uint   DisplayFrequency;

        /// <summary>
        /// Carries the ICM method value exchanged with the native API.
        /// </summary>
        public uint   ICMMethod;

        /// <summary>
        /// Carries the ICM intent value exchanged with the native API.
        /// </summary>
        public uint   ICMIntent;

        /// <summary>
        /// Carries the media type value exchanged with the native API.
        /// </summary>
        public uint   MediaType;

        /// <summary>
        /// Carries the dither type value exchanged with the native API.
        /// </summary>
        public uint   DitherType;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        public uint   Reserved1;

        /// <summary>
        /// Carries the reserved 2 value exchanged with the native API.
        /// </summary>
        public uint   Reserved2;

        /// <summary>
        /// Carries the panning width value exchanged with the native API.
        /// </summary>
        public uint   PanningWidth;

        /// <summary>
        /// Carries the panning height value exchanged with the native API.
        /// </summary>
        public uint   PanningHeight;

        #endregion
    }
}
