// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PowerMonitor.Devices
{
    /// <summary>
    /// Provides a base implementation for HID power monitor device.
    /// </summary>
    internal abstract class HIDPowerMonitorDeviceBase : PowerMonitorDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HIDPowerMonitorDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected HIDPowerMonitorDeviceBase(
            HIDDevice device,
            PowerMonitorHardwareProviderOptions options,
            string manufacturer,
            string model,
            PowerMonitorProtocol protocol)
            : this(device, options, protocol, HIDDeviceMetadata.Create(device, manufacturer, model, "Power Monitor"))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HIDPowerMonitorDeviceBase"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="metadata">The metadata used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        HIDPowerMonitorDeviceBase(
            HIDDevice device,
            PowerMonitorHardwareProviderOptions options,
            PowerMonitorProtocol protocol,
            HIDDeviceMetadata metadata)
            : base(
                PowerMonitorIdentifier.Create(protocol.ToString(), metadata.DevicePath),
                metadata.Name,
                metadata.Manufacturer,
                metadata.Model,
                metadata.SerialNumber,
                protocol)
        {
            // Retain the transport context and cache its fixed report size for protocol-specific readers.
            Device  = device  ?? throw new ArgumentNullException(nameof(device ));
            Options = options ?? throw new ArgumentNullException(nameof(options));

            InputReportLength = device.MaximumInputReportLength;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        protected readonly HIDDevice                           Device;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        protected readonly PowerMonitorHardwareProviderOptions Options;

        /// <summary>
        /// Defines the expected size of input report length.
        /// </summary>
        protected readonly int                                 InputReportLength;

        #endregion
    }
}
