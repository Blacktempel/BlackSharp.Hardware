// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.CPU.Models;

namespace BlackSharp.Hardware.CPU.Access
{
    /// <summary>
    /// Defines the contract for CPU access operations.
    /// </summary>
    public interface ICPUAccess
    {
        #region Public

        /// <summary>
        /// Attempts to execute CPUID.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="leaf">The CPUID leaf to query.</param>
        /// <param name="subleaf">The CPUID subleaf to query.</param>
        /// <param name="registers">When this method returns, contains the registers result.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryExecuteCPUID(CPULogicalProcessorTarget target, uint leaf, uint subleaf, out CPUIDRegisters registers, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read MSR.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadMSR(CPULogicalProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Reads a set of model-specific registers on one logical processor.
        /// </summary>
        /// <param name="target">The processor shared by all reads.</param>
        /// <param name="registers">The register addresses in request order.</param>
        /// <param name="results">Receives one result per requested register on batch success.</param>
        /// <param name="failure">Receives a batch-level I/O control failure, if any.</param>
        /// <returns>Whether the batch returned results; each result reports whether its read succeeded.</returns>
        bool TryReadMSRs(
            CPULogicalProcessorTarget target,
            ReadOnlySpan<uint> registers,
            Span<CPUMsrReadResult> results,
            out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to write MSR.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryWriteMSR(CPULogicalProcessorTarget target, uint register, ulong value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to measure a processor clock or performance counter.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="durationMicroseconds">The measurement duration, in microseconds.</param>
        /// <param name="measurement">Receives the measurement on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether a valid measurement was returned.</returns>
        bool TryMeasureClock(CPULogicalProcessorTarget target, CPUClockMeasurementKind kind, uint durationMicroseconds, out CPUClockMeasurementPacket measurement, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read an AMD SMN register.
        /// </summary>
        /// <param name="hostBridgeIndex">The host bridge index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">Receives the register value on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the register was read.</returns>
        bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to get AMD PMT configuration.
        /// </summary>
        /// <param name="hostBridgeIndex">The host bridge index used by the operation.</param>
        /// <param name="packet">When this method returns, contains the packet result.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out CPUAmdPmtConfigurationPacket packet, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read AMD PMT.
        /// </summary>
        /// <param name="packet">The packet used by the operation.</param>
        /// <param name="table">When this method returns, contains the table result.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadAmdPMT(ref CPUAmdPmtReadPacket packet, out byte[] table, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to write an AMD SMN register.
        /// </summary>
        /// <param name="hostBridgeIndex">The host bridge index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the register was written.</returns>
        bool TryWriteAmdSMN(uint hostBridgeIndex, uint register, uint value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read AMD PCI config.
        /// </summary>
        /// <param name="bus">The bus used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="function">The function used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadAmdPciConfig(byte bus, byte device, byte function, ushort offset, byte width, out uint value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to execute an AMD SMU command.
        /// </summary>
        /// <param name="packet">The packet used by the operation.</param>
        /// <param name="result">Receives the command result on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the command succeeded.</returns>
        bool TryExecuteAmdSMUCommand(CPUAmdSmuPacket packet, out CPUAmdSmuPacket result, out DriverIoctlFailure? failure);

        #endregion
    }
}
