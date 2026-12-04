// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Memory.Tests.Access
{
    /// <summary>
    /// Verifies the memory adapter's translation between provider models and simulated driver packets.
    /// </summary>
    [TestClass]
    public sealed class DriverMemoryControllerAccessTests
    {
        #region Public

        /// <summary>
        /// Verifies that CPUID targets the selected processor and maps the four response registers in order.
        /// </summary>
        [TestMethod]
        public void CPUIDPreservesProcessorGroupAndRegisterOrder()
        {
            // Arrange
            var reply = new CPUCpuidPacket { Eax = 11, Ebx = 22, Ecx = 33, Edx = 44 };
            var backend = new PacketBackend<CPUCpuidPacket>(reply);

            using var device = new DriverDevice(backend);

            var adapter = new DriverMemoryHardwareAccess(device);
            Assert.IsTrue(adapter.TryGetMemoryControllerAccess(out var access));

            // Act
            var success = access.TryExecuteCPUID(new MemoryProcessorTarget(2, 7), 4, 3, out var registers, out var failure);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNull(failure);
            Assert.AreEqual((ushort)2, backend.Request.Target.Group);
            Assert.AreEqual((ushort)7, backend.Request.Target.Number);
            Assert.AreEqual(4u, backend.Request.Leaf);
            Assert.AreEqual(3u, backend.Request.Subleaf);
            Assert.AreEqual(11u, registers.Eax);
            Assert.AreEqual(22u, registers.Ebx);
            Assert.AreEqual(33u, registers.Ecx);
            Assert.AreEqual(44u, registers.Edx);
        }

        /// <summary>
        /// Verifies that a timestamp-counter measurement preserves the processor and timing units.
        /// </summary>
        [TestMethod]
        public void ClockMeasurementPreservesDurationAndResponseTimestamps()
        {
            // Arrange
            var reply = new CPUClockMeasurementPacket
            {
                TimestampStart     = 1400,
                TimestampEnd       = 87_400,
                ElapsedNanoseconds = 20_000,
            };
            var backend = new PacketBackend<CPUClockMeasurementPacket>(reply);

            using var device = new DriverDevice(backend);
            var access       = new DriverMemoryControllerAccess(device);

            // Act
            var success = access.TryMeasureClock(
                new MemoryProcessorTarget(1, 9), MemoryClockMeasurementKind.TimestampCounter, 20, out var measurement, out var failure);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNull(failure);
            Assert.AreEqual(CPUClockMeasurementKind.TimestampCounter, backend.Request.Kind);
            Assert.AreEqual(20u, backend.Request.DurationMicroseconds);
            Assert.AreEqual((ushort)1, backend.Request.Target.Group);
            Assert.AreEqual((ushort)9, backend.Request.Target.Number);
            Assert.AreEqual(1400UL, measurement.TimestampStart);
            Assert.AreEqual(87_400UL, measurement.TimestampEnd);
            Assert.AreEqual(20_000UL, measurement.ElapsedNanoseconds);
        }

        /// <summary>
        /// Verifies that the selected host bridge resolves to a mailbox usable by the table-read adapter.
        /// </summary>
        [TestMethod]
        public void AmdMailboxConfigurationIsCarriedIntoTheTableRead()
        {
            // Arrange
            var mailbox = new CPUAmdPmtConfigurationPacket
            {
                Bus               = 2,
                Device            = 8,
                Function          = 3,
                MessageRegister   = 0x104,
                ResponseRegister  = 0x108,
                ArgumentRegisters = new uint[] { 0x200, 0x204, 0x208, 0x20C, 0x210, 0x214 },
            };
            var backend = new PacketBackend<CPUAmdPmtConfigurationPacket>(mailbox);

            using var discoveryDevice = new DriverDevice(backend);
            var discovery             = new DriverMemoryControllerAccess(discoveryDevice);
            var payload               = new byte[] { 1, 2, 3, 4 };
            var tableReply            = new CPUAmdPmtReadPacket
            {
                ArgumentRegisters = new uint[6],
                TableVersion      = 0x10002,
                TableLength       = (uint)payload.Length,
                BytesReturned     = (uint)payload.Length,
            };
            var tableBackend = new PacketBackend<CPUAmdPmtReadPacket>(tableReply) { Payload = payload };

            using var tableDevice = new DriverDevice(tableBackend);
            var reader            = new DriverMemoryControllerAccess(tableDevice);

            // Act
            var configured = discovery.TryGetAmdPMTConfiguration(4, out var configuration, out var configurationFailure);
            var read       = reader.TryReadAmdPMT(new MemoryAmdPmtRequest
            {
                Configuration    = configuration,
                EnableMessage    = 1,
                VersionMessage   = 2,
                TransferMessage  = 3,
                TransferArgument = 4,
                SetMessage       = 5,
                SetArgument      = 6,
                AddressMessage   = 7,
                AddressArgument  = 8,
            }, out var table, out var tableFailure);

            // Assert
            Assert.IsTrue(configured);
            Assert.IsNull(configurationFailure);
            Assert.AreEqual(4u, backend.Request.HostBridgeIndex);
            Assert.IsTrue(read);
            Assert.IsNull(tableFailure);

            var request = tableBackend.Request;
            Assert.AreEqual(mailbox.Bus, request.Bus);
            Assert.AreEqual(mailbox.Device, request.Device);
            Assert.AreEqual(mailbox.Function, request.Function);
            Assert.AreEqual(mailbox.MessageRegister, request.MessageRegister);
            Assert.AreEqual(mailbox.ResponseRegister, request.ResponseRegister);
            CollectionAssert.AreEqual(mailbox.ArgumentRegisters, request.ArgumentRegisters);
            CollectionAssert.AreEqual(new uint[] { 1, 2, 3, 4, 5, 6, 7, 8 }, new[]
            {
                request.EnableMessage, request.VersionMessage, request.TransferMessage, request.TransferArgument,
                request.SetMessage, request.SetArgument, request.AddressMessage, request.AddressArgument,
            });
            Assert.AreEqual(tableReply.TableVersion, table.Version);
            CollectionAssert.AreEqual(payload, table.Data);
        }

        /// <summary>
        /// Verifies that failed driver requests never publish partial register, clock, or PMT results.
        /// </summary>
        [TestMethod]
        public void FailedReadsLeaveOutputsUnavailable()
        {
            // Arrange
            var backend = new PacketBackend<CPUCpuidPacket>(default) { FailRequests = true };
            using var device = new DriverDevice(backend);
            var access       = new DriverMemoryControllerAccess(device);
            var processor    = new MemoryProcessorTarget(0, 0);

            // Act and assert
            Assert.IsFalse(access.TryReadAmdPMT(new MemoryAmdPmtRequest(), out var missing, out var missingFailure));
            Assert.IsNull(missing);
            Assert.IsNull(missingFailure);
            Assert.AreEqual(0, backend.RequestCount);

            Assert.IsFalse(access.TryExecuteCPUID(processor, 1, 0, out var registers, out var cpuidFailure));
            Assert.AreEqual(default, registers);
            Assert.IsTrue(cpuidFailure.HasValue);

            Assert.IsFalse(access.TryGetAmdPMTConfiguration(0, out var configuration, out var configurationFailure));
            Assert.IsNull(configuration);
            Assert.IsTrue(configurationFailure.HasValue);

            Assert.IsFalse(access.TryReadAmdPMT(new MemoryAmdPmtRequest { Configuration = new MemoryAmdPmtConfiguration() },
                out var table, out var tableFailure));
            Assert.IsNull(table);
            Assert.IsTrue(tableFailure.HasValue);

            Assert.IsFalse(access.TryMeasureClock(processor, MemoryClockMeasurementKind.TimestampCounter, 20,
                out var measurement, out var measurementFailure));
            Assert.AreEqual(default, measurement);
            Assert.IsTrue(measurementFailure.HasValue);
        }

        /// <summary>
        /// Verifies that an Intel MCHBAR read forwards all address fields and preserves a 64-bit value.
        /// </summary>
        [TestMethod]
        public void IntelMchbarReadUsesRequestedRegisterWidthAndOffset()
        {
            // Arrange
            const ulong expected = 0xA0B0C0D0E0F00102;
            var backend          = new PacketBackend<CPUIntelMchbarReadPacket>(new CPUIntelMchbarReadPacket { Value = expected });
            using var device     = new DriverDevice(backend);
            var access           = new DriverMemoryControllerAccess(device);

            // Act
            var success = access.TryReadIntelMCHBAR(1, 4, 12, 3, 0x48, 8, 0x5918, out var value, out var failure);

            // Assert
            Assert.IsTrue(success);
            Assert.IsNull(failure);
            Assert.AreEqual(expected, value);

            var request = backend.Request;
            Assert.AreEqual((ushort)1, request.Segment);
            Assert.AreEqual((byte)4, request.Bus);
            Assert.AreEqual((byte)12, request.Device);
            Assert.AreEqual((byte)3, request.Function);
            Assert.AreEqual((byte)0x48, request.BarRegister);
            Assert.AreEqual((byte)8, request.Width);
            Assert.AreEqual(0x5918u, request.RegisterOffset);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Captures request packets and writes a prescribed response to the managed driver buffer.
        /// </summary>
        /// <typeparam name="TPacket">The fixed packet type for successful requests.</typeparam>
        private sealed class PacketBackend<TPacket> : NativeHardwareBackend where TPacket : struct
        {
            #region Constructor

            /// <summary>
            /// Stores the response packet for successful reads.
            /// </summary>
            /// <param name="response">The packet copied into the output buffer.</param>
            internal PacketBackend(TPacket response)
            {
                _response = response;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Contains the scripted response header.
            /// </summary>
            private readonly TPacket _response;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <inheritdoc/>
            protected override bool RequiresHardwareSynchronization => false;

            /// <summary>
            /// Gets the request packet from the latest successful read.
            /// </summary>
            internal TPacket Request { get; private set; }

            /// <summary>
            /// Gets the number of requests observed by this simulated driver.
            /// </summary>
            internal int RequestCount { get; private set; }

            /// <summary>
            /// Gets or sets the payload appended after the response header.
            /// </summary>
            internal byte[] Payload { get; set; } = Array.Empty<byte>();

            /// <summary>
            /// Gets or sets whether requests fail before decoding a packet.
            /// </summary>
            internal bool FailRequests { get; set; }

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
                ++RequestCount;

                if (FailRequests)
                {
                    bytesReturned = 0;
                    errorCode     = 5;

                    return false;
                }

                var packetSize = Marshal.SizeOf<TPacket>();
                var replySize  = (uint)(packetSize + Payload.Length);

                Assert.AreEqual((uint)packetSize, inputBufferSize);
                Assert.IsGreaterThanOrEqualTo(replySize, outputBufferSize);

                Request = Marshal.PtrToStructure<TPacket>(inputBuffer);
                Marshal.StructureToPtr(_response, outputBuffer, false);
                Marshal.Copy(Payload, 0, IntPtr.Add(outputBuffer, packetSize), Payload.Length);

                bytesReturned = replySize;
                errorCode     = 0;

                return true;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
