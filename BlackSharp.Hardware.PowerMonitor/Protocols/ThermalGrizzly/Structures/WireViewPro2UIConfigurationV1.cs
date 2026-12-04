// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures
{
    /// <summary>
    /// Represents the original WireView Pro II display configuration.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct WireViewPro2UIConfigurationV1
    {
        /// <summary>
        /// Contains the current graph scale.
        /// </summary>
        public WireViewCurrentScale CurrentScale;

        /// <summary>
        /// Contains the power graph scale.
        /// </summary>
        public WireViewPowerScale PowerScale;

        /// <summary>
        /// Contains the selected display theme.
        /// </summary>
        public WireViewTheme Theme;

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
    }
}
