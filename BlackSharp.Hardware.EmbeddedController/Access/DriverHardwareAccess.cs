// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.EmbeddedControllerHardwareProvider>;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Provides the driver hardware access implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DriverHardwareAccess : IAcpiEmbeddedControllerExternalAccess, IEmbeddedControllerMmioAccess, ISmiCallAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverHardwareAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverHardwareAccess(DriverDevice device)
            : this(device, DriverEmbeddedControllerAccessLocks.Instance)
        {
        }

        /// <summary>
        /// Initializes hardware access with the supplied embedded-controller guard provider.
        /// </summary>
        /// <param name="device">The device used for hardware requests.</param>
        /// <param name="accessLocks">The provider of embedded-controller access guards.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> or <paramref name="accessLocks"/>
        /// is <see langword="null"/>.</exception>
        internal DriverHardwareAccess(DriverDevice device, IEmbeddedControllerAccessLocks accessLocks)
        {
            _device      = device      ?? throw new ArgumentNullException(nameof(device));
            _accessLocks = accessLocks ?? throw new ArgumentNullException(nameof(accessLocks));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Submits hardware requests to the driver backend.
        /// </summary>
        private readonly DriverDevice                   _device;

        /// <summary>
        /// Supplies the lock for embedded-controller transfers.
        /// </summary>
        private readonly IEmbeddedControllerAccessLocks _accessLocks;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to read I/O port byte.
        /// </summary>
        /// <param name="port">The port used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadIoPortByte(ushort port, out byte value)
        {
            value = 0;

            if (!_device.TryReadHardwareAccessValue(DriverHardwareAccessSpace.IoPort, port, 0, sizeof(byte), out var raw, out _))
            {
                return false;
            }

            value = (byte)(raw & 0xFF);

            return true;
        }

        /// <summary>
        /// Attempts to write I/O port byte.
        /// </summary>
        /// <param name="port">The port used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryWriteIoPortByte(ushort port, byte value)
        {
            return _device.TryWriteHardwareAccessValue(DriverHardwareAccessSpace.IoPort, port, 0, sizeof(byte), value, out _);
        }

        /// <summary>
        /// Attempts to read indexed I/O port byte.
        /// </summary>
        /// <param name="indexPort">The index port used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadIndexedIoPortByte(ushort indexPort, byte index, out byte value)
        {
            value = 0;

            if (!_device.TryReadHardwareAccessValue(
                DriverHardwareAccessSpace.IndexedIoPort,
                indexPort,
                index,
                sizeof(byte),
                out var raw,
                out _))
            {
                return false;
            }

            value = (byte)(raw & 0xFF);

            return true;
        }

        /// <summary>
        /// Attempts to write indexed I/O port byte.
        /// </summary>
        /// <param name="indexPort">The index port used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryWriteIndexedIoPortByte(ushort indexPort, byte index, byte value)
        {
            return _device.TryWriteHardwareAccessValue(
                DriverHardwareAccessSpace.IndexedIoPort,
                indexPort,
                index,
                sizeof(byte),
                value,
                out _);
        }

        /// <inheritdoc/>
        public bool TryExecuteSmiCall(ushort command, ushort argument, out ushort result)
        {
            return _device.TryExecuteSmiCall(command, argument, out result, out _);
        }

        /// <inheritdoc/>
        public bool TryWriteSmiCall(ushort command, ushort argument)
        {
            return _device.TryWriteSmiCall(command, argument, out _);
        }

        /// <inheritdoc/>
        public bool TryReadEmbeddedControllerMmioValue(
            EmbeddedControllerMmioReadKind kind,
            uint registerOffset,
            byte width,
            out ulong value)
        {
            value = 0;

            if (!_accessLocks.TryAcquireEmbeddedControllerAccess(out var guard))
            {
                HardwareLog.Trace("Embedded-controller access skipped because its mutex timed out.");

                return false;
            }

            using (guard)
            {
                var success = _device.TryReadEmbeddedControllerMmioValue(kind, registerOffset, width, out value, out _);

                HardwareLog.Trace($"ACPI/EC MMIO read: kind={kind}, offset=0x{registerOffset:X6}, width={width}, success={success}, value=0x{value:X16}.");

                return success;
            }
        }

        /// <summary>
        /// Attempts to read PCI configuration byte.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadPciConfigurationByte(uint pciAddress, uint offset, out byte value)
        {
            value = 0;

            if (!_device.TryReadHardwareAccessValue(
                DriverHardwareAccessSpace.PciConfiguration,
                pciAddress,
                offset,
                sizeof(byte),
                out var raw,
                out _))
            {
                return false;
            }

            value = (byte)(raw & 0xFF);

            return true;
        }

        /// <summary>
        /// Attempts to write PCI configuration byte.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryWritePciConfigurationByte(uint pciAddress, uint offset, byte value)
        {
            return _device.TryWriteHardwareAccessValue(
                DriverHardwareAccessSpace.PciConfiguration,
                pciAddress,
                offset,
                sizeof(byte),
                value,
                out _);
        }

        /// <summary>
        /// Attempts to read physical memory byte.
        /// </summary>
        /// <param name="physicalAddress">The physical address used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadPhysicalMemoryByte(ulong physicalAddress, out byte value)
        {
            value = 0;

            if (!_device.TryReadHardwareAccessValue(
                DriverHardwareAccessSpace.PhysicalMemory,
                physicalAddress,
                0,
                sizeof(byte),
                out var raw,
                out _))
            {
                return false;
            }

            value = (byte)(raw & 0xFF);

            return true;
        }

        /// <summary>
        /// Attempts to write physical memory byte.
        /// </summary>
        /// <param name="physicalAddress">The physical address used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryWritePhysicalMemoryByte(ulong physicalAddress, byte value)
        {
            return _device.TryWriteHardwareAccessValue(
                DriverHardwareAccessSpace.PhysicalMemory,
                physicalAddress,
                0,
                sizeof(byte),
                value,
                out _);
        }

        /// <inheritdoc/>
        public bool TryReadEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            out byte value)
        {
            value = 0;

            if (!_accessLocks.TryAcquireEmbeddedControllerAccess(out var guard))
            {
                HardwareLog.Trace("Embedded-controller access skipped because its mutex timed out.");

                return false;
            }

            using (guard)
            {
                value = 0;

                // Route the logical EC register through the access mechanism declared by the firmware descriptor.
                bool success = false;

                switch (accessKind)
                {
                    case AcpiEmbeddedControllerExternalAccessKind.PortIo:
                    {
                        success = TryReadIoPortByte((ushort)(register + index), out value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo:
                    {
                        success = register <= ushort.MaxValue - 1 && TryReadIndexedIoPortByte(register, index, out value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.SmiCall:
                    {
                        if (TryExecuteSmiCall(register, index, out var smiResult))
                        {
                            value   = (byte)(smiResult & 0xFF);
                            success = true;
                        }
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.PciConfiguration:
                    {
                        success = TryReadPciConfigurationByte(profileID, (uint)(register + index), out value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.MappedMemory:
                    {
                        success = TryReadPhysicalMemoryByte(((ulong)profileID << 16) | register | index, out value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand:
                    {
                        success = TryReadEmbeddedControllerCommandByte(chip, register, index, out value);
                    } break;
                }

                var chipIndex = chip == null ? "n/a" : chip.Index.ToString();

                HardwareLog.Trace($"ACPI/EC byte read: chip=#{chipIndex}, profileID=0x{profileID:X8}, kind={accessKind}, register=0x{register:X4}, index=0x{index:X2}, success={success}, value=0x{value:X2}.");

                return success;
            }
        }

        /// <inheritdoc/>
        public bool TryWriteEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            byte value)
        {
            if (!_accessLocks.TryAcquireEmbeddedControllerAccess(out var guard))
            {
                HardwareLog.Trace("Embedded-controller access skipped because its mutex timed out.");

                return false;
            }

            using (guard)
            {
                bool success;

                // Writes use the same descriptor-selected transport as reads so port, memory, and ACPI paths stay symmetric.
                switch (accessKind)
                {
                    case AcpiEmbeddedControllerExternalAccessKind.PortIo:
                    {
                        success = TryWriteIoPortByte((ushort)(register + index), value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo:
                    {
                        success = register <= ushort.MaxValue - 1 && TryWriteIndexedIoPortByte(register, index, value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.SmiCall:
                    {
                        success = TryWriteSmiCall(register, (ushort)(index | (value << 8)));
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.PciConfiguration:
                    {
                        success = TryWritePciConfigurationByte(profileID, (uint)(register + index), value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.MappedMemory:
                    {
                        success = TryWritePhysicalMemoryByte(((ulong)profileID << 16) | register | index, value);
                    } break;
                    case AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand:
                    {
                        success = TryWriteEmbeddedControllerCommandByte(chip, register, value);
                    } break;
                    default:
                    {
                        success = false;
                    } break;
                }

                var chipIndex = chip == null ? "n/a" : chip.Index.ToString();

                HardwareLog.Debug($"ACPI/EC byte write: chip=#{chipIndex}, profileID=0x{profileID:X8}, kind={accessKind}, register=0x{register:X4}, index=0x{index:X2}, value=0x{value:X2}, success={success}.");

                return success;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read embedded controller command byte.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadEmbeddedControllerCommandByte(MainboardChipDevice chip, ushort command, byte index, out byte value)
        {
            value = 0;

            if (chip == null || command > byte.MaxValue)
            {
                return false;
            }

            return _device.TryReadEmbeddedControllerCommandByte(chip.Index, (byte)command, index, out value, out _);
        }

        /// <summary>
        /// Attempts to write embedded controller command byte.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteEmbeddedControllerCommandByte(MainboardChipDevice chip, ushort command, byte value)
        {
            if (chip == null || command > byte.MaxValue)
            {
                return false;
            }

            return _device.TryWriteEmbeddedControllerCommandByte(chip.Index, (byte)command, value, out _);
        }

        #endregion
    }
}
