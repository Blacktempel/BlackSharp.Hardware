// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Devices;

namespace BlackSharp.Hardware.Cooler.Provider
{
    /// <summary>
    /// Specifies configuration used by the cooler hardware provider component.
    /// </summary>
    public sealed class CoolerHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include HID devices.
        /// </summary>
        public bool IncludeHIDDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include serial devices.
        /// </summary>
        public bool IncludeSerialDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include asetek devices.
        /// </summary>
        public bool IncludeAsetekDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include aqua computer devices.
        /// </summary>
        public bool IncludeAquaComputerDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include Corsair devices.
        /// </summary>
        public bool IncludeCorsairDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include EK devices.
        /// </summary>
        public bool IncludeEKDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include generic controller devices.
        /// </summary>
        public bool IncludeGenericControllerDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets an explicit FanPico serial port when its system name does not identify it.
        /// An empty value restricts discovery to ports named FanPico by the operating system.
        /// </summary>
        public string FanPicoPortName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the include MSI core liquid devices.
        /// </summary>
        public bool IncludeMSICoreLiquidDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets the include NZXT devices.
        /// </summary>
        public bool IncludeNZXTDevices { get; set; } = true;

        /// <summary>
        /// Gets or sets whether supported fan-control writes are enabled by default.
        /// Set this to <see langword="false"/> to expose only read-only controls.
        /// </summary>
        public bool EnableFanControlWrites { get; set; } = true;

        /// <summary>
        /// Gets or sets the I/O timeout milliseconds.
        /// </summary>
        public int IOTimeoutMilliseconds { get; set; } = 1500;

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        /// <summary>
        /// Gets or sets an alternate source of HID report connections.
        /// </summary>
        internal ICoolerHIDConnectionFactory HIDConnectionFactory { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the cooler hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public CoolerHardwareProviderOptions Clone()
        {
            return new CoolerHardwareProviderOptions
            {
                IncludeHIDDevices               = IncludeHIDDevices,
                IncludeSerialDevices            = IncludeSerialDevices,
                IncludeAsetekDevices            = IncludeAsetekDevices,
                IncludeAquaComputerDevices      = IncludeAquaComputerDevices,
                IncludeCorsairDevices           = IncludeCorsairDevices,
                IncludeEKDevices                = IncludeEKDevices,
                IncludeGenericControllerDevices = IncludeGenericControllerDevices,
                FanPicoPortName                 = FanPicoPortName,
                IncludeMSICoreLiquidDevices     = IncludeMSICoreLiquidDevices,
                IncludeNZXTDevices              = IncludeNZXTDevices,
                EnableFanControlWrites          = EnableFanControlWrites,
                IOTimeoutMilliseconds           = IOTimeoutMilliseconds,
                LogFilePath                     = LogFilePath,
                HIDConnectionFactory            = HIDConnectionFactory,
            };
        }

        #endregion
    }
}
