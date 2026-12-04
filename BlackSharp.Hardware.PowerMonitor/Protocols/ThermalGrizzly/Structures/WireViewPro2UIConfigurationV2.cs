// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents the current WireView Pro II display configuration.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct WireViewPro2UIConfigurationV2
    {
        /// <summary>
        /// Contains the screen shown when the display starts.
        /// </summary>
        public WireViewScreen DefaultScreen;

        /// <summary>
        /// Contains the current graph scale.
        /// </summary>
        public WireViewCurrentScale CurrentScale;

        /// <summary>
        /// Contains the power graph scale.
        /// </summary>
        public WireViewPowerScale PowerScale;

        /// <summary>
        /// Contains the display orientation.
        /// </summary>
        public WireViewDisplayRotation DisplayRotation;

        /// <summary>
        /// Contains the configured timeout behavior.
        /// </summary>
        public WireViewTimeoutMode TimeoutMode;

        /// <summary>
        /// Contains the screen-cycle selection bit mask.
        /// </summary>
        public byte CycleScreens;

        /// <summary>
        /// Contains the interval between cycled screens.
        /// </summary>
        public byte CycleTime;

        /// <summary>
        /// Contains the display timeout duration.
        /// </summary>
        public byte Timeout;

        /// <summary>
        /// Contains the primary interface color.
        /// </summary>
        public uint PrimaryColor;

        /// <summary>
        /// Contains the secondary interface color.
        /// </summary>
        public uint SecondaryColor;

        /// <summary>
        /// Contains the interface highlight color.
        /// </summary>
        public uint HighlightColor;

        /// <summary>
        /// Contains the display background color.
        /// </summary>
        public uint BackgroundColor;

        /// <summary>
        /// Contains the selected background bitmap identifier.
        /// </summary>
        public byte BackgroundBitmapID;

        /// <summary>
        /// Contains the selected fan bitmap identifier.
        /// </summary>
        public byte FanBitmapID;

        /// <summary>
        /// Contains the display inversion setting.
        /// </summary>
        public WireViewDisplayInversion DisplayInversion;
    }
}
