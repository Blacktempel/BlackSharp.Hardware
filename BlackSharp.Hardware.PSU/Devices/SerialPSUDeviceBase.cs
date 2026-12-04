// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Provides a base implementation for serial PSU device.
    /// </summary>
    internal abstract class SerialPSUDeviceBase : PSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SerialPSUDeviceBase"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected SerialPSUDeviceBase(
            SerialDeviceInfo deviceInfo,
            PSUHardwareProviderOptions options,
            string manufacturer,
            string model,
            PSUProtocol protocol)
            : base(
                HardwareIDUtilities.CreatePathID(HardwareIDSegments.PSU, protocol.ToString(), deviceInfo.PortName),
                string.IsNullOrWhiteSpace(model) ? "Power Supply" : model,
                manufacturer,
                string.IsNullOrWhiteSpace(model) ? deviceInfo.FriendlyName : model,
                string.Empty,
                protocol)
        {
            DeviceInfo = deviceInfo;
            Options    = options;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device info state associated with this instance.
        /// </summary>
        protected readonly SerialDeviceInfo           DeviceInfo;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        protected readonly PSUHardwareProviderOptions Options;

        #endregion

        #region Protected

        /// <summary>
        /// Processes open for the serial PSU device component.
        /// </summary>
        /// <param name="baudRate">The baud rate used by the operation.</param>
        /// <param name="enableRTS">The enable RTS used by the operation.</param>
        /// <param name="readIntervalTimeout">The read interval timeout used by the operation.</param>
        /// <returns>The value produced by open.</returns>
        protected ISerialPSUStream Open(uint baudRate, bool enableRTS = false, uint readIntervalTimeout = 50)
        {
            _ = readIntervalTimeout;

            var factory = Options.SerialStreamFactory;

            return factory == null
                 ? OpenStream  (DeviceInfo, baudRate, Options.IOTimeoutMilliseconds, enableRTS)
                 : factory.Open(DeviceInfo, baudRate, Options.IOTimeoutMilliseconds, enableRTS);
        }

        #endregion

        #region Private

        private static ISerialPSUStream OpenStream(SerialDeviceInfo deviceInfo, uint baudRate, int timeoutMilliseconds, bool enableRTS)
        {
            var stream = SerialDeviceStream.Open(
                deviceInfo.PortName,
                baudRate,
                timeoutMilliseconds,
                enableRTS,
                true);

            return stream == null ? null : new SerialPSUStream(stream);
        }

        #endregion
    }
}
