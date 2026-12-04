// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Defines optional low-level operations used to discover memory-controller telemetry.
    /// </summary>
    public interface IMemoryControllerAccess
    {
        #region Public

        /// <summary>
        /// Attempts to execute CPUID on a logical processor.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="leaf">The CPUID leaf used by the operation.</param>
        /// <param name="subleaf">The CPUID subleaf used by the operation.</param>
        /// <param name="registers">When this method returns, contains the CPUID register values.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryExecuteCPUID(
            MemoryProcessorTarget target,
            uint leaf,
            uint subleaf,
            out MemoryCpuidRegisters registers,
            out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read a model-specific register from a logical processor.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="register">The model-specific register address used by the operation.</param>
        /// <param name="value">When this method returns, contains the register value.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadMSR(MemoryProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to measure a processor clock.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="kind">The clock measurement kind used by the operation.</param>
        /// <param name="durationMicroseconds">The measurement duration, in microseconds.</param>
        /// <param name="measurement">When this method returns, contains the clock measurement.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryMeasureClock(
            MemoryProcessorTarget target,
            MemoryClockMeasurementKind kind,
            uint durationMicroseconds,
            out MemoryClockMeasurement measurement,
            out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to obtain the AMD PMT mailbox configuration.
        /// </summary>
        /// <param name="hostBridgeIndex">The host bridge index used by the operation.</param>
        /// <param name="configuration">When this method returns, contains the AMD PMT mailbox configuration.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out MemoryAmdPmtConfiguration configuration, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read an AMD PMT table.
        /// </summary>
        /// <param name="request">The AMD PMT table-read request.</param>
        /// <param name="table">When this method returns, contains the AMD PMT table.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadAmdPMT(MemoryAmdPmtRequest request, out MemoryAmdPmtTable table, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read an AMD SMN register.
        /// </summary>
        /// <param name="hostBridgeIndex">The host bridge index used by the operation.</param>
        /// <param name="register">The AMD SMN register address used by the operation.</param>
        /// <param name="value">When this method returns, contains the register value.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read AMD PCI configuration space.
        /// </summary>
        /// <param name="bus">The PCI bus used by the operation.</param>
        /// <param name="device">The PCI device used by the operation.</param>
        /// <param name="function">The PCI function used by the operation.</param>
        /// <param name="offset">The byte offset within PCI configuration space.</param>
        /// <param name="width">The number of bytes to read.</param>
        /// <param name="value">When this method returns, contains the PCI configuration value.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadAmdPciConfiguration(
            byte bus,
            byte device,
            byte function,
            ushort offset,
            byte width,
            out uint value,
            out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read PCI configuration space using an encoded PCI address.
        /// </summary>
        /// <param name="address">The encoded PCI address used by the operation.</param>
        /// <param name="offset">The byte offset within PCI configuration space.</param>
        /// <param name="width">The number of bytes to read.</param>
        /// <param name="value">When this method returns, contains the PCI configuration value.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadPciConfiguration(uint address, uint offset, byte width, out ulong value, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to retrieve SMBus controller identities that can aid PCI-target discovery.
        /// </summary>
        /// <param name="controllers">Receives the controllers on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether controller enumeration succeeded.</returns>
        bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read an Intel MCHBAR register.
        /// </summary>
        /// <param name="segment">The PCI segment used by the operation.</param>
        /// <param name="bus">The PCI bus used by the operation.</param>
        /// <param name="device">The PCI device used by the operation.</param>
        /// <param name="function">The PCI function used by the operation.</param>
        /// <param name="barRegister">The PCI base-address register used by the operation.</param>
        /// <param name="width">The number of bytes to read.</param>
        /// <param name="registerOffset">The byte offset within MCHBAR.</param>
        /// <param name="value">When this method returns, contains the MCHBAR register value.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadIntelMCHBAR(
            ushort segment,
            byte bus,
            byte device,
            byte function,
            byte barRegister,
            byte width,
            uint registerOffset,
            out ulong value,
            out DriverIoctlFailure? failure);

        #endregion
    }
}
