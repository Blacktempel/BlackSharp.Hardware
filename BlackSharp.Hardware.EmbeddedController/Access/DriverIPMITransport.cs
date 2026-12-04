// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Models;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Access.DriverIPMITransport>;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Exchanges BMC monitoring commands through KCS or a Linux IPMI character device.
    /// </summary>
    public sealed class DriverIPMITransport : IIPMITransport
    {
        #region Constructor

        /// <summary>
        /// Initializes a transport on an open hardware device.
        /// </summary>
        /// <param name="device">The hardware device, whose lifetime remains owned by the caller.</param>
        /// <param name="interfaceIndex">The native BMC interface index.</param>
        public DriverIPMITransport(DriverDevice device, uint interfaceIndex = 0)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));

            if (interfaceIndex >= 16)
            {
                throw new ArgumentOutOfRangeException(nameof(interfaceIndex));
            }

            InterfaceIndex = interfaceIndex;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the caller-owned native device.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the native BMC interface index.
        /// </summary>
        public uint InterfaceIndex { get; }

        /// <summary>
        /// Gets the transport failure for the last command on this instance.
        /// </summary>
        internal DriverIoctlFailure? LastFailure { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryExecute(byte netFn, byte lun, byte command, byte[] request, out byte completionCode, out byte[] response)
        {
            var succeeded = _device.TryReadIPMI(InterfaceIndex, netFn, lun, command, request,
                out completionCode, out response, out var failure);

            // Preserve this command's native failure so discovery can distinguish missing interfaces from Windows ownership.
            LastFailure = failure;

            if (!succeeded)
            {
                HardwareLog.Debug($"IPMI transport failed: Interface={InterfaceIndex}, NetFn=0x{netFn:X2}, LUN={lun}, Command=0x{command:X2}, Failure={failure}.");
            }
            else
            {
                HardwareLog.Trace($"IPMI command: Interface={InterfaceIndex}, NetFn=0x{netFn:X2}, LUN={lun}, Command=0x{command:X2}, Completion=0x{completionCode:X2}, Response={BitConverter.ToString(response)}.");
            }

            return succeeded;
        }

        #endregion
    }
}
