// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Interop.Windows.Native;
using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.GPU.Sensors.Intel;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Intel
{
    /// <summary>
    /// Verifies Comet Lake identification through synthetic driver responses and checks register request fields.
    /// </summary>
    [TestClass]
    public sealed class DriverIntelCometLakeGpuAccessTests
    {
        #region Public

        /// <summary>
        /// Verifies that access requires the Intel vendor, an available signature leaf and a supported model.
        /// </summary>
        /// <param name="maximumLeaf">The largest available basic CPUID leaf.</param>
        /// <param name="vendorEBX">The first four bytes of the vendor name.</param>
        /// <param name="signature">The processor family and model bits.</param>
        /// <param name="expected">Whether the processor should qualify for Comet Lake telemetry.</param>
        [TestMethod]
        [DataRow(1u, 0x756E6547u, 0xA0650u, true)]
        [DataRow(1u, 0x756E6547u, 0xA0660u, true)]
        [DataRow(1u, 0x756E6547u, 0xA0670u, false)]
        [DataRow(1u, 0x756E6547u, 0xA0560u, false)]
        [DataRow(0u, 0x756E6547u, 0xA0660u, false)]
        [DataRow(1u, 0x68747541u, 0xA0660u, false)]
        public void IsCometLake_ChecksVendorAndProcessorSignature(uint maximumLeaf, uint vendorEBX, uint signature, bool expected)
        {
            // Arrange
            var backend = new ScriptedCPUBackend
            {
                MaximumLeaf = maximumLeaf,
                VendorEBX   = vendorEBX,
                Signature   = signature,
            };

            using var device = new DriverDevice(backend);
            var access       = new DriverIntelCometLakeGpuAccess(device);

            // Act
            var supported = access.IsCometLake();

            // Assert
            Assert.AreEqual(expected, supported);

            CollectionAssert.AreEqual(
                maximumLeaf > 0 && vendorEBX == 0x756E6547u ? new[] { 0u, 1u } : new[] { 0u },
                backend.RequestedLeaves);
        }

        /// <summary>
        /// Verifies the values returned from MCHBAR and MSR reads. The requests address the host bridge and the first logical processor, respectively.
        /// </summary>
        [TestMethod]
        public void RegisterReads_UseExpectedAddressesAndExposeReturnedValues()
        {
            // Arrange
            var backend = new ScriptedCPUBackend();

            using var device = new DriverDevice(backend);
            var access       = new DriverIntelCometLakeGpuAccess(device);

            // Act
            var readMchbar = access.TryReadMCHBAR(0x5848, 8, out var mchbarValue);
            var readMsr    = access.TryReadMSR(0x641, out var msrValue);

            // Assert
            Assert.IsTrue(readMchbar);
            Assert.IsTrue(readMsr);

            Assert.AreEqual(0x12ABCDEF0ul, mchbarValue);
            Assert.AreEqual(0x00010002ul , msrValue   );

            Assert.AreEqual((ushort)0, backend.MchbarRequest.Segment);
            Assert.AreEqual((byte)0  , backend.MchbarRequest.Bus);
            Assert.AreEqual((byte)0  , backend.MchbarRequest.Device);
            Assert.AreEqual((byte)0  , backend.MchbarRequest.Function);
            Assert.AreEqual((byte)0x48, backend.MchbarRequest.BarRegister);
            Assert.AreEqual((byte)8   , backend.MchbarRequest.Width);
            Assert.AreEqual(0x5848u   , backend.MchbarRequest.RegisterOffset);

            Assert.AreEqual((ushort)0, backend.MsrRequest.Target.Group);
            Assert.AreEqual((ushort)0, backend.MsrRequest.Target.Number);
            Assert.AreEqual(0x641u   , backend.MsrRequest.Register);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Answers selected CPU IOCTLs in memory and records their request fields.
        /// </summary>
        private sealed class ScriptedCPUBackend : NativeHardwareBackend
        {
            #region Fields

            /// <summary>
            /// Identifies the buffered CPUID read request.
            /// </summary>
            private static readonly uint s_readCPUID = CreateReadCode(0x08);

            /// <summary>
            /// Identifies the buffered MCHBAR read request.
            /// </summary>
            private static readonly uint s_readMCHBAR = CreateReadCode(0x0F);

            /// <summary>
            /// Identifies the buffered MSR read request.
            /// </summary>
            private static readonly uint s_readMSR = CreateReadCode(0x18);

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <inheritdoc/>
            protected override bool RequiresHardwareSynchronization => false;

            /// <summary>
            /// Gets or sets the highest supported basic CPUID leaf.
            /// </summary>
            public uint MaximumLeaf { get; set; }

            /// <summary>
            /// Gets or sets the first four vendor bytes in the CPUID response.
            /// </summary>
            public uint VendorEBX { get; set; }

            /// <summary>
            /// Gets or sets the family and model signature returned by CPUID leaf 1.
            /// </summary>
            public uint Signature { get; set; }

            /// <summary>
            /// Gets the requested CPUID leaves in call order.
            /// </summary>
            public List<uint> RequestedLeaves { get; } = new();

            /// <summary>
            /// Gets the last MCHBAR request packet.
            /// </summary>
            public CPUIntelMchbarReadPacket MchbarRequest { get; private set; }

            /// <summary>
            /// Gets the last MSR request packet.
            /// </summary>
            public CPUMsrPacket MsrRequest { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                errorCode     = 0;
                bytesReturned = outputBufferSize;

                if (controlCode == s_readCPUID)
                {
                    var packet = Marshal.PtrToStructure<CPUCpuidPacket>(inputBuffer);
                    RequestedLeaves.Add(packet.Leaf);

                    if (packet.Leaf == 0)
                    {
                        packet.Eax = MaximumLeaf;
                        packet.Ebx = VendorEBX;
                        packet.Ecx = 0x6C65746E;
                        packet.Edx = 0x49656E69;
                    }
                    else
                    {
                        packet.Eax = Signature;
                    }

                    Marshal.StructureToPtr(packet, outputBuffer, false);
                    return true;
                }

                if (controlCode == s_readMCHBAR)
                {
                    var packet = Marshal.PtrToStructure<CPUIntelMchbarReadPacket>(inputBuffer);
                    MchbarRequest = packet;
                    packet.Value  = 0x12ABCDEF0ul;

                    Marshal.StructureToPtr(packet, outputBuffer, false);
                    return true;
                }

                if (controlCode == s_readMSR)
                {
                    var packet = Marshal.PtrToStructure<CPUMsrPacket>(inputBuffer);
                    MsrRequest   = packet;
                    packet.Value = 0x00010002ul;

                    Marshal.StructureToPtr(packet, outputBuffer, false);
                    return true;
                }

                bytesReturned = 0;
                errorCode     = 1;
                return false;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion

            #region Private

            /// <summary>
            /// Composes the CPU read IOCTL code for a driver function offset.
            /// </summary>
            /// <param name="offset">The function offset in the CPU IOCTL group.</param>
            /// <returns>The buffered read IOCTL code.</returns>
            private static uint CreateReadCode(uint offset)
            {
                return Kernel32.CtlCode(
                    InteropConstants.HAWK_DEVICE_TYPE,
                    InteropConstants.HAWK_IOCTL_CPU_BASE + offset,
                    IoControlMethod.Buffered,
                    IoControlAccess.Read);
            }

            #endregion
        }

        #endregion
    }
}
