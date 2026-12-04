// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Provides the driver SMBus access implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class DriverSMBusAccess : ISMBusAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverSMBusAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverSMBusAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryGetSMBusControllers(out IReadOnlyList<SMBusIdentificationResult> controllers, out DriverIoctlFailure? failure)
        {
            controllers = Array.Empty<SMBusIdentificationResult>();

            if (!_device.TryGetSMBusIdentificationResults(out var identifiedControllers, out failure))
            {
                return false;
            }

            controllers = identifiedControllers
                .Where(controller => controller.Descriptor.Type != SMBusType.I801_Experimental
                                  && controller.Descriptor.Type != SMBusType.Piix4_Experimental)
                .ToArray();

            return true;
        }

        /// <inheritdoc/>
        public bool TryReadByte(uint controllerIndex, byte address, byte command, out byte value, out DriverIoctlFailure? failure)
        {
            value = 0;

            var packet = SMBusTransferPacket.Create();

            packet.Index      = controllerIndex;
            packet.Address    = address;
            packet.Command    = command;
            packet.AccessKind = SMBusTransferAccessKind.Default;
            packet.Flags      = SMBusTransferFlags.None;
            packet.Length     = 1;

            if (!_device.TryReadSMBus(ref packet, out _, out failure)
             || packet.Data == null
             || packet.Data.Length == 0)
            {
                return false;
            }

            value = packet.Data[0];

            return true;
        }

        #endregion
    }
}
