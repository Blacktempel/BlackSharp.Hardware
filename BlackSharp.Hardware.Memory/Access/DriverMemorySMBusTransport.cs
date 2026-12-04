// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Driver.Synchronization;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using DriverSMBusTransferAccessKind = BlackSharp.Driver.Interop.Enums.SMBusTransferAccessKind;
using DriverSMBusTransferFlags = BlackSharp.Driver.Interop.Enums.SMBusTransferFlags;
using DriverSMBusType = BlackSharp.Driver.Interop.Enums.SMBusType;
using LinuxErrorCodes = BlackSharp.Core.Interop.Linux.LinuxErrorCodes;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Provides raw memory SMBus access through <see cref="DriverDevice"/>.
    /// </summary>
    public sealed class DriverMemorySMBusTransport : IMemorySMBusTransport, IMemorySMBusReceiveByteTransport
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverMemorySMBusTransport"/> class.
        /// </summary>
        /// <param name="device">The caller-owned driver device used by the adapter.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is <see langword="null"/>.</exception>
        public DriverMemorySMBusTransport(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Holds the caller-owned device used for SMBus discovery and transfers.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IDisposable AcquireExclusiveAccess()
        {
            return DriverHardwareAccessMutexes.AcquireSMBusAccess();
        }

        /// <inheritdoc/>
        public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
        {
            controllers = Array.Empty<MemorySMBusController>();

            if (!_device.TryGetSMBusIdentificationResults(out var results, out failure))
            {
                return false;
            }

            controllers = results.Select(MapController).ToArray();
            return true;
        }

        /// <inheritdoc/>
        public bool TryRead(
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusTransferFlags flags,
            out byte[] data,
            out MemoryAccessError error)
        {
            data  = Array.Empty<byte>();
            error = MemoryAccessError.None;

            var packet = new SMBusTransferPacket
            {
                Index      = controllerIndex,
                Address    = address,
                Command    = command,
                Length     = length,
                AccessKind = DriverSMBusTransferAccessKind.Default,
                Flags      = MapFlags(flags),
            };

            if (!_device.TryReadSMBus(ref packet, out var nativeError, out var failure))
            {
                error = MapError(nativeError, failure);
                return false;
            }

            data = new byte[packet.Length];
            Array.Copy(packet.Data, 0, data, 0, data.Length);
            return true;
        }

        /// <inheritdoc/>
        public bool TryReceiveByte(uint controllerIndex, ushort address, out byte value, out MemoryAccessError error)
        {
            var packet = new SMBusTransferPacket
            {
                Index      = controllerIndex,
                Address    = address,
                Length     = sizeof(byte),
                AccessKind = DriverSMBusTransferAccessKind.ReceiveByte,
            };

            if (!_device.TryReadSMBus(ref packet, out var nativeError, out var failure))
            {
                value = 0;
                error = MapError(nativeError, failure);
                return false;
            }

            if (packet.Length != sizeof(byte))
            {
                value = 0;
                error = new MemoryAccessError(MemoryAccessErrorKind.TransportFailure);
                return false;
            }

            value = packet.Data[0];
            error = MemoryAccessError.None;
            return true;
        }

        /// <inheritdoc/>
        public bool TryWrite(
            uint controllerIndex,
            ushort address,
            ushort command,
            byte[] data,
            MemorySMBusTransferAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out MemoryAccessError error)
        {
            error = MemoryAccessError.None;

            if (data == null || data.Length == 0 || data.Length > InteropConstants.SMBUS_TRANSFER_MAX_LENGTH)
            {
                error = new MemoryAccessError(MemoryAccessErrorKind.InvalidRequest);
                return false;
            }

            var packet = new SMBusTransferPacket
            {
                Index      = controllerIndex,
                Address    = address,
                Command    = command,
                Length     = (ushort)data.Length,
                AccessKind = accessKind == MemorySMBusTransferAccessKind.ProcessCallRead
                    ? DriverSMBusTransferAccessKind.ProcessCallRead
                    : DriverSMBusTransferAccessKind.Default,
                Flags      = MapFlags(flags),
            };

            Array.Copy(data, 0, packet.Data, 0, data.Length);

            if (_device.TryWriteSMBus(packet, out var nativeError, out var failure))
            {
                return true;
            }

            error = MapError(nativeError, failure);
            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Maps a driver identification result to the memory transport's controller model.
        /// </summary>
        /// <param name="controller">The identification result returned by the driver.</param>
        /// <returns>The mapped identity, access flags and transfer limit.</returns>
        private static MemorySMBusController MapController(SMBusIdentificationResult controller)
        {
            return new MemorySMBusController
            {
                Index                  = controller.DriverIndex,
                Type                   = MapControllerType(controller.Descriptor.Type),
                IsExperimental         = controller.Descriptor.Type == DriverSMBusType.I801_Experimental
                                      || controller.Descriptor.Type == DriverSMBusType.Piix4_Experimental,
                Name                   = DecodeName(controller.Descriptor.Name),
                PCIAddress             = controller.PCIAddress,
                VendorID               = controller.Descriptor.VendorID,
                DeviceID               = controller.Descriptor.DeviceID,
                IsEnabled              = controller.Descriptor.Type == DriverSMBusType.SkylakeIMC || controller.IsIOEnabled,
                HasSPDWriteProtection  = controller.HasSPDWriteProtection,
                SMBusBaseAddress       = controller.SMBusBaseAddress,
                MaximumTransferLength  = InteropConstants.SMBUS_TRANSFER_MAX_LENGTH,
            };
        }

        /// <summary>
        /// Classifies the controller type returned by the driver.
        /// </summary>
        /// <param name="type">The driver's SMBus controller type.</param>
        /// <returns>The matching memory controller type, or <see cref="MemorySMBusControllerType.Unknown"/>.</returns>
        private static MemorySMBusControllerType MapControllerType(DriverSMBusType type)
        {
            if (type > DriverSMBusType.I801_Start && type < DriverSMBusType.I801_End)
            {
                return MemorySMBusControllerType.IntelI801;
            }

            if (type > DriverSMBusType.Piix4_Start && type < DriverSMBusType.Piix4_End)
            {
                return MemorySMBusControllerType.AmdPiix4;
            }

            return type switch
            {
                DriverSMBusType.SkylakeIMC      => MemorySMBusControllerType.IntelSkylakeIMC,
                DriverSMBusType.NuvotonNct679x  => MemorySMBusControllerType.NuvotonNct679x,
                _                               => MemorySMBusControllerType.Unknown,
            };
        }

        /// <summary>
        /// Maps the word-swap option to the driver packet.
        /// </summary>
        /// <param name="flags">The requested memory transfer flags.</param>
        /// <returns>The driver word-swap flag for a word-swap request; otherwise, no flags.</returns>
        private static DriverSMBusTransferFlags MapFlags(MemorySMBusTransferFlags flags)
        {
            return flags == MemorySMBusTransferFlags.WordSwap
                 ? DriverSMBusTransferFlags.WordSwap
                 : DriverSMBusTransferFlags.None;
        }

        /// <summary>
        /// Decodes the ASCII controller name up to the first null byte.
        /// </summary>
        /// <param name="name">The descriptor's name buffer, or <see langword="null"/>.</param>
        /// <returns>The decoded name, or an empty string if the buffer has no name.</returns>
        private static string DecodeName(byte[] name)
        {
            if (name == null || name.Length == 0)
            {
                return string.Empty;
            }

            var length = Array.IndexOf(name, (byte)0);
            if (length < 0)
            {
                length = name.Length;
            }

            return System.Text.Encoding.ASCII.GetString(name, 0, length);
        }

        /// <summary>
        /// Distinguishes a missing SMBus target from other driver failures.
        /// </summary>
        /// <param name="nativeError">The platform-specific error code.</param>
        /// <param name="failure">The driver failure details, if supplied.</param>
        /// <returns>The mapped error, or <see cref="MemoryAccessError.None"/> when no failure was reported.</returns>
        private static MemoryAccessError MapError(int nativeError, DriverIoctlFailure? failure)
        {
            if (nativeError == 0 && !failure.HasValue)
            {
                return MemoryAccessError.None;
            }

            bool deviceMissing = PlatformOperatingSystem.IsLinux()
                ? nativeError == LinuxErrorCodes.NoSuchDevice
                    || nativeError == LinuxErrorCodes.NoSuchDeviceOrAddress
                    || nativeError == LinuxErrorCodes.RemoteInputOutput
                : nativeError == Win32ErrorCodes.NoSuchDevice;

            return new MemoryAccessError(
                deviceMissing ? MemoryAccessErrorKind.DeviceMissing : MemoryAccessErrorKind.TransportFailure,
                nativeError,
                failure);
        }

        #endregion
    }
}
