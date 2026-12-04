// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using DriverClockKind = BlackSharp.Driver.Interop.Enums.CPUClockMeasurementKind;
using DriverHardwareAccessSpace = BlackSharp.Driver.Interop.Enums.DriverHardwareAccessSpace;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Provides memory-controller access through <see cref="DriverDevice"/>.
    /// </summary>
    public sealed class DriverMemoryControllerAccess : IMemoryControllerAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverMemoryControllerAccess"/> class.
        /// </summary>
        /// <param name="device">The caller-owned driver device used by the adapter.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is <see langword="null"/>.</exception>
        public DriverMemoryControllerAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryExecuteCPUID(MemoryProcessorTarget target, uint leaf, uint subleaf, out MemoryCpuidRegisters registers, out DriverIoctlFailure? failure)
        {
            if (_device.TryExecuteCPUID(MapTarget(target), leaf, subleaf, out var packet, out failure))
            {
                registers = new MemoryCpuidRegisters(packet.Eax, packet.Ebx, packet.Ecx, packet.Edx);
                return true;
            }

            registers = default;
            return false;
        }

        /// <inheritdoc/>
        public bool TryReadMSR(MemoryProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadMSR(MapTarget(target), register, out value, out failure);
        }

        /// <inheritdoc/>
        public bool TryMeasureClock(
            MemoryProcessorTarget target,
            MemoryClockMeasurementKind kind,
            uint durationMicroseconds,
            out MemoryClockMeasurement measurement,
            out DriverIoctlFailure? failure)
        {
            measurement = default;

            if (!_device.TryMeasureCPUClock(
                    MapTarget(target),
                    DriverClockKind.TimestampCounter,
                    durationMicroseconds,
                    out var packet,
                    out failure))
            {
                return false;
            }

            measurement = new MemoryClockMeasurement(
                    packet.TimestampStart,
                    packet.TimestampEnd,
                    packet.ElapsedNanoseconds);

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out MemoryAmdPmtConfiguration configuration, out DriverIoctlFailure? failure)
        {
            if (_device.TryGetAmdPMTConfiguration(hostBridgeIndex, out var packet, out failure))
            {
                configuration = new MemoryAmdPmtConfiguration
                {
                    Bus               = packet.Bus,
                    Device            = packet.Device,
                    Function          = packet.Function,
                    MessageRegister   = packet.MessageRegister,
                    ResponseRegister  = packet.ResponseRegister,
                    ArgumentRegisters = packet.ArgumentRegisters == null
                        ? Array.Empty<uint>()
                        : (uint[])packet.ArgumentRegisters.Clone(),
                };

                return true;
            }

            configuration = null;
            return false;
        }

        /// <inheritdoc/>
        public bool TryReadAmdPMT(MemoryAmdPmtRequest request, out MemoryAmdPmtTable table, out DriverIoctlFailure? failure)
        {
            table   = null;
            failure = null;

            if (request?.Configuration == null)
            {
                return false;
            }

            var configuration = request.Configuration;
            var packet = CPUAmdPmtReadPacket.Create(
                configuration.Bus,
                configuration.Device,
                configuration.Function,
                configuration.MessageRegister,
                configuration.ResponseRegister,
                configuration.ArgumentRegisters?.ToArray(),
                request.EnableMessage,
                request.VersionMessage,
                request.TransferMessage,
                request.TransferArgument,
                request.SetMessage,
                request.SetArgument,
                request.AddressMessage,
                request.AddressArgument);

            if (!_device.TryReadAmdPMT(ref packet, out var data, out failure))
            {
                return false;
            }

            table = new MemoryAmdPmtTable
            {
                Version = packet.TableVersion,
                Data    = data ?? Array.Empty<byte>(),
            };

            return true;
        }

        /// <inheritdoc/>
        public bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadAmdSMN(hostBridgeIndex, register, out value, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadAmdPciConfiguration(byte bus, byte device, byte function, ushort offset, byte width, out uint value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadAmdPciConfig(bus, device, function, offset, width, out value, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadPciConfiguration(uint address, uint offset, byte width, out ulong value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadHardwareAccessValue(
                DriverHardwareAccessSpace.PciConfiguration,
                address,
                offset,
                width,
                out value,
                out failure);
        }

        /// <inheritdoc/>
        public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
        {
            return new DriverMemorySMBusTransport(_device).TryGetSMBusControllers(out controllers, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadIntelMCHBAR(
            ushort segment,
            byte bus,
            byte device,
            byte function,
            byte barRegister,
            byte width,
            uint registerOffset,
            out ulong value,
            out DriverIoctlFailure? failure)
        {
            var packet = CPUIntelMchbarReadPacket.Create(
                segment,
                bus,
                device,
                function,
                barRegister,
                width,
                registerOffset);

            return _device.TryReadIntelMCHBAR(packet, out value, out failure);
        }

        #endregion

        #region Private

        private static CPULogicalProcessorTarget MapTarget(MemoryProcessorTarget target)
        {
            return new CPULogicalProcessorTarget(target.Group, target.Number);
        }

        #endregion
    }
}
