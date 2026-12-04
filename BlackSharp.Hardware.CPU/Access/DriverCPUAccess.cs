// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.CPU.Models;

namespace BlackSharp.Hardware.CPU.Access
{
    /// <summary>
    /// Provides the driver CPU access implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DriverCPUAccess : ICPUAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverCPUAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverCPUAccess(DriverDevice device)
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
        public bool TryExecuteCPUID(CPULogicalProcessorTarget target, uint leaf, uint subleaf, out CPUIDRegisters registers, out DriverIoctlFailure? failure)
        {
            if (_device.TryExecuteCPUID(target, leaf, subleaf, out var packet, out failure))
            {
                registers = new CPUIDRegisters(packet.Eax, packet.Ebx, packet.Ecx, packet.Edx);

                return true;
            }

            registers = default;

            return false;
        }

        /// <inheritdoc/>
        public bool TryReadMSR(CPULogicalProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadMSR(target, register, out value, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadMSRs(
            CPULogicalProcessorTarget target,
            ReadOnlySpan<uint> registers,
            Span<CPUMsrReadResult> results,
            out DriverIoctlFailure? failure)
        {
            return _device.TryReadMSRs(target, registers, results, out failure);
        }

        /// <inheritdoc/>
        public bool TryWriteMSR(CPULogicalProcessorTarget target, uint register, ulong value, out DriverIoctlFailure? failure)
        {
            return _device.TryWriteMSR(target, register, value, out failure);
        }

        /// <inheritdoc/>
        public bool TryMeasureClock(CPULogicalProcessorTarget target, CPUClockMeasurementKind kind, uint durationMicroseconds, out CPUClockMeasurementPacket measurement, out DriverIoctlFailure? failure)
        {
            return _device.TryMeasureCPUClock(target, kind, durationMicroseconds, out measurement, out failure);
        }

        /// <inheritdoc/>
        public bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out CPUAmdPmtConfigurationPacket packet, out DriverIoctlFailure? failure)
        {
            return _device.TryGetAmdPMTConfiguration(hostBridgeIndex, out packet, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadAmdPMT(ref CPUAmdPmtReadPacket packet, out byte[] table, out DriverIoctlFailure? failure)
        {
            return _device.TryReadAmdPMT(ref packet, out table, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadAmdSMN(hostBridgeIndex, register, out value, out failure);
        }

        /// <inheritdoc/>
        public bool TryWriteAmdSMN(uint hostBridgeIndex, uint register, uint value, out DriverIoctlFailure? failure)
        {
            return _device.TryWriteAmdSMN(hostBridgeIndex, register, value, out failure);
        }

        /// <inheritdoc/>
        public bool TryReadAmdPciConfig(byte bus, byte device, byte function, ushort offset, byte width, out uint value, out DriverIoctlFailure? failure)
        {
            return _device.TryReadAmdPciConfig(bus, device, function, offset, width, out value, out failure);
        }

        /// <inheritdoc/>
        public bool TryExecuteAmdSMUCommand(CPUAmdSmuPacket packet, out CPUAmdSmuPacket result, out DriverIoctlFailure? failure)
        {
            return _device.TryExecuteAmdSMUCommand(packet, out result, out failure);
        }

        #endregion
    }
}
