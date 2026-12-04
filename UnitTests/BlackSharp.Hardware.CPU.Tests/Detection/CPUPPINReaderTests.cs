// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.CPU.Access;
using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Monitoring;
using BlackSharp.Hardware.CPU.Provider;

namespace BlackSharp.Hardware.CPU.Tests.Detection
{
    /// <summary>
    /// Verifies CPU PPIN capability checks, safe reads and exposure as package identity.
    /// </summary>
    [TestClass]
    public sealed class CPUPPINReaderTests
    {
        #region Public

        /// <summary>
        /// Reads an enabled Intel PPIN advertised by the architectural CPUID leaf.
        /// </summary>
        [TestMethod]
        public void IntelCPUIDFeatureExposesEnabledPPIN()
        {
            // Arrange
            var access = new TestCPUAccess { IntelPPINFeature = true };
            access.MSRValues[0x4E] = 2;
            access.MSRValues[0x4F] = 0x1122334455667788;

            // Act
            var ppin = CPUPPINReader.ReadFromMSR(access, CPUVendor.Intel, 6, 0xAD, 7, 0, default);

            // Assert
            Assert.AreEqual(0x1122334455667788UL, ppin);
            Assert.AreEqual(0, access.WriteCount);
        }

        /// <summary>
        /// Verifies PPIN retrieval on an older Intel server model through its supported MSR.
        /// </summary>
        [TestMethod]
        public void LegacyIntelServerModelCanExposePPIN()
        {
            // Arrange
            var access = new TestCPUAccess();
            access.MSRValues[0x4E] = 3;
            access.MSRValues[0x4F] = 0xAABBCCDDEEFF0011;

            // Act
            var ppin = CPUPPINReader.ReadFromMSR(access, CPUVendor.Intel, 6, 0x55, 7, 0, default);

            // Assert
            Assert.AreEqual(0xAABBCCDDEEFF0011UL, ppin);
        }

        /// <summary>
        /// Reads an AMD PPIN only when its extended CPUID bit is set.
        /// </summary>
        [TestMethod]
        public void AmdCPUIDFeatureUsesAmdMSRs()
        {
            // Arrange
            var access = new TestCPUAccess { AmdPPINFeature = true };
            access.MSRValues[0xC00102F0] = 2;
            access.MSRValues[0xC00102F1] = 0x123456789ABCDEF0;

            // Act
            var ppin = CPUPPINReader.ReadFromMSR(access, CPUVendor.Amd, 0x19, 0, 7, 0x80000008, default);

            // Assert
            Assert.AreEqual(0x123456789ABCDEF0UL, ppin);
        }

        /// <summary>
        /// Leaves disabled PPIN control untouched and does not read its value register.
        /// </summary>
        [TestMethod]
        public void DisabledPPINIsNotEnabledOrRead()
        {
            // Arrange
            var access = new TestCPUAccess { IntelPPINFeature = true };
            access.MSRValues[0x4E] = 1;
            access.MSRValues[0x4F] = 0x1122334455667788;

            // Act
            var ppin = CPUPPINReader.ReadFromMSR(access, CPUVendor.Intel, 6, 0xAD, 7, 0, default);

            // Assert
            Assert.IsNull(ppin);

            CollectionAssert.AreEqual(new uint[] { 0x4E }, access.ReadRegisters);
            Assert.AreEqual(0, access.WriteCount);
        }

        /// <summary>
        /// Does not probe MSRs on CPUs that do not advertise PPIN.
        /// </summary>
        [TestMethod]
        public void UnsupportedCPUIsNotProbed()
        {
            // Arrange
            var access = new TestCPUAccess();

            // Act
            var intelPPIN = CPUPPINReader.ReadFromMSR(access, CPUVendor.Intel, 6, 0x97, 7, 0, default);
            var amdPPIN   = CPUPPINReader.ReadFromMSR(access, CPUVendor.Amd, 0x19, 0, 7, 0x80000008, default);

            // Assert
            Assert.IsNull(intelPPIN);
            Assert.IsNull(amdPPIN);

            Assert.AreEqual(0, access.ReadRegisters.Count);
        }

        /// <summary>
        /// Rejects a missing, zero or unreadable PPIN even when the CPU supports it.
        /// </summary>
        [TestMethod]
        public void UnavailablePPINRemainsUnknown()
        {
            // Arrange
            var missingAccess = new TestCPUAccess { IntelPPINFeature = true };
            var zeroAccess    = new TestCPUAccess { IntelPPINFeature = true };
            zeroAccess.MSRValues[0x4E] = 2;
            zeroAccess.MSRValues[0x4F] = 0;

            // Act
            var missingPPIN = CPUPPINReader.ReadFromMSR(missingAccess, CPUVendor.Intel, 6, 0xAD, 7, 0, default);
            var zeroPPIN    = CPUPPINReader.ReadFromMSR(zeroAccess, CPUVendor.Intel, 6, 0xAD, 7, 0, default);

            // Assert
            Assert.IsNull(missingPPIN);
            Assert.IsNull(zeroPPIN);
        }

        /// <summary>
        /// Parses valid hexadecimal PPIN values from Linux CPU topology.
        /// </summary>
        [TestMethod]
        public void LinuxTopologyPPINRequiresNonzeroHexadecimalValue()
        {
            // Arrange
            const string ValidText       = "0x1234abcd\n";
            const string ZeroText        = "0x0\n";
            const string UnavailableText = "unavailable";

            // Act
            var valid       = CPUPPINReader.TryParseLinuxPPIN(ValidText, out var ppin);
            var zero        = CPUPPINReader.TryParseLinuxPPIN(ZeroText, out _);
            var unavailable = CPUPPINReader.TryParseLinuxPPIN(UnavailableText, out _);

            // Assert
            Assert.IsTrue(valid);

            Assert.AreEqual(0x1234ABCDUL, ppin);

            Assert.IsFalse(zero);
            Assert.IsFalse(unavailable);
        }

        /// <summary>
        /// Exposes a known PPIN as both package serial number and hardware information.
        /// </summary>
        [TestMethod]
        public void CPUHardwareReportsPPINAsPackageIdentifier()
        {
            // Arrange
            var access = new TestCPUAccess();
            var processor = new CPULogicalProcessor(default, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, CPUFeature.None);

            var identity = new CPUIdentity(CPUVendor.Intel, "GenuineIntel", "CPU", 0, 6, 0xAD, 0, 0, -1, 0,
                0x1234ABCDUL, CPUFeature.None, CPUFeature.None, null,
                Array.Empty<CPUCacheInfo>(), new[] { processor }, 7, 0);

            var monitor = new CPUMonitor(identity, access, new CPUHardwareProviderOptions());

            // Act
            var hardware = new CPUHardware(identity, monitor);

            // Assert
            Assert.AreEqual("000000001234ABCD", hardware.SerialNumber);
            Assert.AreEqual(1, hardware.Information.Count);
            Assert.AreEqual("PPIN", hardware.Information[0].Name);
            Assert.AreEqual(HardwareInformationKind.Identifier, hardware.Information[0].InformationKind);
            Assert.AreEqual(hardware.SerialNumber, hardware.Information[0].Value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies scripted CPUID and MSR results. A counter records attempts to write an MSR.
        /// </summary>
        private sealed class TestCPUAccess : ICPUAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets whether Intel's PPIN CPUID bit is present.
            /// </summary>
            public bool IntelPPINFeature { get; set; }

            /// <summary>
            /// Gets or sets whether AMD's PPIN CPUID bit is present.
            /// </summary>
            public bool AmdPPINFeature { get; set; }

            /// <summary>
            /// Gets configured MSR values.
            /// </summary>
            public Dictionary<uint, ulong> MSRValues { get; } = new Dictionary<uint, ulong>();

            /// <summary>
            /// Gets the MSR registers that were read.
            /// </summary>
            public List<uint> ReadRegisters { get; } = new List<uint>();

            /// <summary>
            /// Gets the number of attempted MSR writes.
            /// </summary>
            public int WriteCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryExecuteCPUID(CPULogicalProcessorTarget target, uint leaf, uint subleaf, out CPUIDRegisters registers, out DriverIoctlFailure? failure)
            {
                failure = null;

                if (leaf == 7 && subleaf == 0)
                {
                    registers = new CPUIDRegisters(1, 0, 0, 0);
                    return true;
                }

                if (leaf == 7 && subleaf == 1)
                {
                    registers = new CPUIDRegisters(0, IntelPPINFeature ? 1u : 0u, 0, 0);
                    return true;
                }

                if (leaf == 0x80000008)
                {
                    registers = new CPUIDRegisters(0, AmdPPINFeature ? 1u << 23 : 0u, 0, 0);
                    return true;
                }

                registers = default;
                return false;
            }

            /// <inheritdoc/>
            public bool TryReadMSR(CPULogicalProcessorTarget target, uint register, out ulong value, out DriverIoctlFailure? failure)
            {
                failure = null;

                ReadRegisters.Add(register);
                return MSRValues.TryGetValue(register, out value);
            }

            /// <inheritdoc/>
            public bool TryReadMSRs(CPULogicalProcessorTarget target, ReadOnlySpan<uint> registers, Span<CPUMsrReadResult> results, out DriverIoctlFailure? failure)
            {
                throw new NotSupportedException("PPIN detection uses individual MSR reads.");
            }

            /// <inheritdoc/>
            public bool TryWriteMSR(CPULogicalProcessorTarget target, uint register, ulong value, out DriverIoctlFailure? failure)
            {
                failure = null;

                ++WriteCount;
                return false;
            }

            /// <inheritdoc/>
            public bool TryMeasureClock(CPULogicalProcessorTarget target, CPUClockMeasurementKind kind, uint durationMicroseconds, out CPUClockMeasurementPacket measurement, out DriverIoctlFailure? failure)
            {
                measurement = default;
                failure     = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetAmdPMTConfiguration(uint hostBridgeIndex, out CPUAmdPmtConfigurationPacket packet, out DriverIoctlFailure? failure)
            {
                packet  = default;
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadAmdPMT(ref CPUAmdPmtReadPacket packet, out byte[] table, out DriverIoctlFailure? failure)
            {
                table   = Array.Empty<byte>();
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadAmdSMN(uint hostBridgeIndex, uint register, out uint value, out DriverIoctlFailure? failure)
            {
                value   = 0;
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryWriteAmdSMN(uint hostBridgeIndex, uint register, uint value, out DriverIoctlFailure? failure)
            {
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadAmdPciConfig(byte bus, byte device, byte function, ushort offset, byte width, out uint value, out DriverIoctlFailure? failure)
            {
                value   = 0;
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryExecuteAmdSMUCommand(CPUAmdSmuPacket packet, out CPUAmdSmuPacket result, out DriverIoctlFailure? failure)
            {
                result  = default;
                failure = null;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
