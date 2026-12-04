// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies deterministic memory-controller register data for tests.
    /// </summary>
    internal sealed class TestMemoryControllerAccess : IMemoryControllerAccess
    {
        #region Properties

        public Dictionary<AmdPciKey, uint> AmdPciValues { get; } = new();

        public Dictionary<uint, uint> AmdSmnValues { get; } = new();

        public Dictionary<CpuidKey, MemoryCpuidRegisters> CpuidValues { get; } = new();

        public Dictionary<uint, ulong> MchbarValues { get; } = new();

        public Dictionary<uint, ulong> MsrValues { get; } = new();

        public Dictionary<PciRegisterKey, ulong> PciValues { get; } = new();

        public MemoryAmdPmtConfiguration AmdPmtConfiguration { get; set; }

        public MemoryAmdPmtTable AmdPmtTable { get; set; }

        public MemoryClockMeasurement? ClockMeasurement { get; set; }

        public IReadOnlyList<MemorySMBusController> SMBusControllers { get; set; } = Array.Empty<MemorySMBusController>();

        #endregion

        #region Public

        public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
        {
            failure     = null;
            controllers = SMBusControllers;

            return true;
        }

        public bool TryExecuteCPUID(
            MemoryProcessorTarget target,
            uint leaf,
            uint subleaf,
            out MemoryCpuidRegisters registers,
            out DriverIoctlFailure? failure)
        {
            failure = null;

            return CpuidValues.TryGetValue(new CpuidKey(leaf, subleaf), out registers);
        }

        public bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out MemoryAmdPmtConfiguration configuration, out DriverIoctlFailure? failure)
        {
            failure       = null;
            configuration = AmdPmtConfiguration;

            return configuration != null;
        }

        public bool TryMeasureClock(
            MemoryProcessorTarget target,
            MemoryClockMeasurementKind kind,
            uint durationMicroseconds,
            out MemoryClockMeasurement measurement,
            out DriverIoctlFailure? failure)
        {
            failure     = null;
            measurement = ClockMeasurement.GetValueOrDefault();

            return ClockMeasurement.HasValue;
        }

        public bool TryReadAmdPciConfiguration(
            byte bus,
            byte device,
            byte function,
            ushort offset,
            byte width,
            out uint value,
            out DriverIoctlFailure? failure)
        {
            failure = null;

            return AmdPciValues.TryGetValue(new AmdPciKey(bus, device, function), out value);
        }

        public bool TryReadAmdPMT(MemoryAmdPmtRequest request, out MemoryAmdPmtTable table, out DriverIoctlFailure? failure)
        {
            failure = null;
            table = AmdPmtTable;

            return table != null;
        }

        public bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure)
        {
            failure = null;

            return AmdSmnValues.TryGetValue(register, out value);
        }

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
            failure = null;
            return MchbarValues.TryGetValue(registerOffset, out value);
        }

        public bool TryReadMSR(MemoryProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure)
        {
            failure = null;

            return MsrValues.TryGetValue(register, out value);
        }

        public bool TryReadPciConfiguration(uint address, uint offset, byte width, out ulong value, out DriverIoctlFailure? failure)
        {
            failure = null;

            return PciValues.TryGetValue(new PciRegisterKey(address, offset), out value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies a scripted AMD PCI function.
        /// </summary>
        internal readonly record struct AmdPciKey
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a scripted AMD PCI function.
            /// </summary>
            /// <param name="bus">The PCI bus number.</param>
            /// <param name="device">The PCI device number.</param>
            /// <param name="function">The PCI function number.</param>
            public AmdPciKey(byte bus, byte device, byte function)
            {
                Bus      = bus;
                Device   = device;
                Function = function;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the PCI bus number.
            /// </summary>
            public byte Bus { get; }

            /// <summary>
            /// Gets the PCI device number.
            /// </summary>
            public byte Device { get; }

            /// <summary>
            /// Gets the PCI function number.
            /// </summary>
            public byte Function { get; }

            #endregion
        }

        /// <summary>
        /// Identifies a scripted CPUID query.
        /// </summary>
        internal readonly record struct CpuidKey
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a scripted CPUID query.
            /// </summary>
            /// <param name="leaf">The CPUID leaf.</param>
            /// <param name="subleaf">The CPUID subleaf.</param>
            public CpuidKey(uint leaf, uint subleaf)
            {
                Leaf    = leaf;
                Subleaf = subleaf;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the CPUID leaf.
            /// </summary>
            public uint Leaf { get; }

            /// <summary>
            /// Gets the CPUID subleaf.
            /// </summary>
            public uint Subleaf { get; }

            #endregion
        }

        /// <summary>
        /// Identifies a scripted PCI register.
        /// </summary>
        internal readonly record struct PciRegisterKey
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a scripted PCI register.
            /// </summary>
            /// <param name="address">The PCI address.</param>
            /// <param name="offset">The register offset.</param>
            public PciRegisterKey(uint address, uint offset)
            {
                Address = address;
                Offset  = offset;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the PCI address.
            /// </summary>
            public uint Address { get; }

            /// <summary>
            /// Gets the register offset.
            /// </summary>
            public uint Offset { get; }

            #endregion
        }

        #endregion
    }
}
