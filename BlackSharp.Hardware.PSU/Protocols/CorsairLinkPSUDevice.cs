// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;
using System.Globalization;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the Corsair link PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairLinkPSUDevice : CorsairLinkPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairLinkPSUDevice"/> class.
        /// </summary>
        /// <param name="controller">The controller used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        CorsairLinkPSUDevice(CorsairLinkController controller, byte channel)
            : base(
                HardwareIDUtilities.CreatePathID(
                    HardwareIDSegments.PSU,
                    PSUProtocol.CorsairLinkHID.ToString(),
                    HardwareIDUtilities.CombineSegments(controller.Device.GetDevicePathOrEmpty(), channel.ToString(CultureInfo.InvariantCulture))),
                controller.Device.GetProductNameOrDefault("Power Supply"),
                "Corsair",
                controller.Device.GetProductNameOrDefault("Power Supply"),
                controller.Device.GetSerialNumberOrEmpty(),
                PSUProtocol.CorsairLinkHID)
        {
            _controller = controller;
            _channel    = channel;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the controller state associated with this instance.
        /// </summary>
        private readonly CorsairLinkController _controller;

        /// <summary>
        /// Stores the channel state associated with this instance.
        /// </summary>
        private readonly byte                  _channel;

        #endregion

        #region Public

        /// <summary>
        /// Processes discover for the Corsair link PSU device component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The discover entries.</returns>
        public static IReadOnlyList<IPSUDevice> Discover(HIDDevice device, PSUHardwareProviderOptions options)
        {
            return Discover(device, options, Thread.Sleep);
        }

        /// <summary>
        /// Discovers Corsair Link devices with an explicit retry-delay boundary.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="delay">Waits between retry attempts.</param>
        /// <returns>The discover entries.</returns>
        internal static IReadOnlyList<IPSUDevice> Discover(
            HIDDevice device,
            PSUHardwareProviderOptions options,
            Action<int> delay)
        {
            var result = new List<IPSUDevice>();

            if (!IsController(device))
            {
                return result;
            }

            var controller = new CorsairLinkController(
                device,
                options,
                device.ProductID == PSUUSBProductIDs.CorsairHydroSeries7289USBController,
                delay);

            if (!controller.ReadChannelTypes(out var channelTypes))
            {
                return result;
            }

            for (byte channel = 0; channel < channelTypes.Length; ++channel)
            {
                if (channelTypes[channel] == 1)
                {
                    result.Add(new CorsairLinkPSUDevice(controller, channel));
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (_controller.ReadModel(_channel, out var model))
            {
                Model = model;
                Name  = model;
            }

            return true;
        }

        /// <summary>
        /// Determines whether controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsController(HIDDevice device)
        {
            return device != null
                && device.VendorID == PSUUSBVendorIDs.Corsair
                && (device.ProductID == PSUUSBProductIDs.CorsairLinkHIDController
                 || device.ProductID == PSUUSBProductIDs.CorsairHydroSeries7289USBController);
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool TryReadValue(byte page, byte register, out double value)
        {
            value = 0;

            if (!_controller.ReadWord(_channel, page, register, out var rawValue))
            {
                return false;
            }

            value = PSUValueDecoder.DecodeLinear11(rawValue);

            return SensorValue.IsValid(value);
        }

        #endregion
    }
}
