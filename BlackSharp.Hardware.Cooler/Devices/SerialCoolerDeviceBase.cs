// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Cooler.Interop;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Provides a base implementation for serial cooler device.
    /// </summary>
    internal abstract class SerialCoolerDeviceBase : CoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SerialCoolerDeviceBase"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="serialPort">The serial port opener, or <see langword="null"/> for the system opener.</param>
        protected SerialCoolerDeviceBase(
            SerialDeviceInfo deviceInfo,
            CoolerHardwareProviderOptions options,
            string manufacturer,
            string model,
            CoolerProtocol protocol,
            ICoolerSerialPort serialPort)
            : base(
                HardwareIDUtilities.CreatePathID(HardwareIDSegments.Cooler, protocol.ToString(), deviceInfo.PortName),
                string.IsNullOrWhiteSpace(model) ? "Cooler" : model,
                manufacturer,
                string.IsNullOrWhiteSpace(model) ? deviceInfo.FriendlyName : model,
                string.Empty,
                protocol)
        {
            DeviceInfo  = deviceInfo;
            Options     = options;
            _serialPort = serialPort ?? CoolerSerialPort.Instance;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device info state associated with this instance.
        /// </summary>
        protected readonly SerialDeviceInfo              DeviceInfo;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        protected readonly CoolerHardwareProviderOptions Options;

        /// <summary>
        /// Opens connections for the protocol's selected device.
        /// </summary>
        private readonly ICoolerSerialPort               _serialPort;

        #endregion

        #region Protected

        /// <summary>
        /// Opens the device port with the supplied protocol configuration.
        /// </summary>
        /// <param name="baudRate">The serial transmission rate in baud.</param>
        /// <param name="enableRTS">Whether to assert the request-to-send signal.</param>
        /// <param name="purgeAfterConfigure">Whether to discard buffered data after configuring the port.</param>
        /// <returns>An owned connection, or <see langword="null"/> when the port cannot be opened.</returns>
        protected ICoolerSerialConnection Open(
            uint baudRate,
            bool enableRTS = false,
            bool purgeAfterConfigure = true)
        {
            return _serialPort.Open(
                DeviceInfo.PortName,
                baudRate,
                Options.IOTimeoutMilliseconds,
                enableRTS,
                purgeAfterConfigure);
        }

        #endregion
    }
}
