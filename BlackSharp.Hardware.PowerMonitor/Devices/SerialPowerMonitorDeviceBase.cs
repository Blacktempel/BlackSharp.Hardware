// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;
using System.Diagnostics;

namespace BlackSharp.Hardware.PowerMonitor.Devices
{
    /// <summary>
    /// Provides a base implementation for serial power monitor device.
    /// </summary>
    internal abstract class SerialPowerMonitorDeviceBase : PowerMonitorDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SerialPowerMonitorDeviceBase"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="portFactory">The serial port source, or null to open system ports.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="deviceInfo"/> is <see langword="null"/>.
        /// </exception>
        protected SerialPowerMonitorDeviceBase(
            SerialDeviceInfo deviceInfo,
            PowerMonitorHardwareProviderOptions options,
            string manufacturer,
            string model,
            PowerMonitorProtocol protocol,
            IPowerMonitorSerialPortFactory portFactory = null)
            : base(
                PowerMonitorIdentifier.Create(protocol.ToString(), deviceInfo?.PortName),
                string.IsNullOrWhiteSpace(model) ? "Power Monitor" : model,
                manufacturer,
                string.IsNullOrWhiteSpace(model) ? deviceInfo?.FriendlyName : model,
                string.Empty,
                protocol)
        {
            // Retain the discovered port and shared timeout policy for every subsequent transaction.
            DeviceInfo = deviceInfo ?? throw new ArgumentNullException(nameof(deviceInfo));
            Options    = options    ?? throw new ArgumentNullException(nameof(options   ));

            PortFactory = portFactory;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device info state associated with this instance.
        /// </summary>
        protected readonly SerialDeviceInfo                    DeviceInfo;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        protected readonly PowerMonitorHardwareProviderOptions Options;

        /// <summary>
        /// Stores the alternative port source used for serial transactions.
        /// </summary>
        protected readonly IPowerMonitorSerialPortFactory      PortFactory;

        #endregion

        #region Protected

        /// <summary>
        /// Opens a serial port for one transaction.
        /// </summary>
        /// <param name="baudRate">The transmission rate.</param>
        /// <returns>The caller-owned port, or null when it could not be opened.</returns>
        protected IPowerMonitorSerialPort Open(int baudRate)
        {
            return PortFactory == null
                 ? PowerMonitorSerialPort.Open(DeviceInfo.PortName, baudRate, Options.IOTimeoutMilliseconds, false, out _)
                 : PortFactory.Open           (DeviceInfo.PortName, baudRate, Options.IOTimeoutMilliseconds, false);
        }

        /// <summary>
        /// Reads exactly from the underlying device or platform.
        /// </summary>
        /// <param name="port">The port used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected bool ReadExactly(IPowerMonitorSerialPort port, int length, out byte[] data)
        {
            data = null;

            if (port == null || length <= 0)
            {
                return false;
            }

            var buffer    = new byte[length];
            int offset    = 0;
            var stopwatch = Stopwatch.StartNew();

            // Serial reads may return fragments. Accumulate them under one overall timeout instead
            // of restarting the timeout for every partial read.
            while (offset < length && stopwatch.ElapsedMilliseconds < Options.IOTimeoutMilliseconds)
            {
                try
                {
                    var read = port.Read(buffer, offset, length - offset);

                    if (read > 0)
                    {
                        offset += read;
                    }
                }
                catch (TimeoutException)
                {
                    break;
                }
            }

            if (offset != length)
            {
                return false;
            }

            data = buffer;

            return true;
        }

        #endregion
    }
}
