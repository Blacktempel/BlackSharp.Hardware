// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage NVMe probe I/O.
    /// </summary>
    [TestClass]
    public sealed class StorageNvmeProbeIoTests
    {
        #region Public

        /// <summary>
        /// Verifies that standard NVMe probe populates controller namespace and SMART data.
        /// </summary>
        [TestMethod]
        public void StandardNvmeProbePopulatesControllerNamespaceAndSmartData()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                RawIoControlHandler = SuccessfulNvmeStorageQuery,
            };

            var device = CreateDevice();

            // Act
            var result = NvmeProbe.TryPopulateStandardNvmeData(device, io);

            // Assert
            Assert.IsTrue(result);

            Assert.AreEqual("NVME-SERIAL"    , device.SerialNumber             );
            Assert.AreEqual("BlackSharp NVMe", device.ProductName              );
            Assert.AreEqual("FW9"            , device.ProductRevision          );
            Assert.AreEqual((ulong)1000      , device.Nvme.NamespaceSize       );
            Assert.AreEqual((ulong)900       , device.Nvme.NamespaceCapacity   );
            Assert.AreEqual((uint)4096       , device.Nvme.NamespaceLbaDataSize);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(30                       , device.Temperature  );
            Assert.AreEqual(StorageBusType.Nvme      , device.BusType      );
            Assert.AreEqual(StorageTransportKind.Nvme, device.TransportKind);
        }

        /// <summary>
        /// Verifies that standard NVMe probe exercises property and namespace fallbacks.
        /// </summary>
        [TestMethod]
        public void StandardNvmeProbeExercisesPropertyAndNamespaceFallbacks()
        {
            // Arrange
            int calls = 0;
            var io    = new StorageProbeTestIoControl();

            io.RawIoControlHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                calls++;
                var query    = ReadNvmeQuery(request);
                var protocol = ReadNvmeProtocol(request);

                bool controller = protocol.DataType == 1
                               && protocol.ProtocolDataRequestValue == 1
                               && query.PropertyID == 50;
                bool namespaceZero = protocol.DataType == 1
                                  && protocol.ProtocolDataRequestValue == 0
                                  && protocol.ProtocolDataRequestSubValue == 0
                                  && query.PropertyID == 50;
                bool smartZero = protocol.DataType == 2
                              && protocol.ProtocolDataRequestSubValue == 0
                              && query.PropertyID == 50;

                if (!controller && !namespaceZero && !smartZero)
                {
                    bytesReturned = 0;

                    return false;
                }

                byte[] payload;

                if (controller)
                {
                    payload = StorageTestData.CreateIdentifyController();
                }
                else if (namespaceZero)
                {
                    payload = CreateIdentifyNamespace();
                }
                else
                {
                    payload = StorageTestData.CreateNvmeSmartLog();
                }

                bytesReturned = WriteNvmeResponse(request, response, payload);

                return true;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(NvmeProbe.TryPopulateStandardNvmeData(device, io));

            Assert.AreEqual(14         , calls                    );
            Assert.AreEqual((ulong)1000, device.Nvme.NamespaceSize);

            Assert.IsTrue(device.SupportsSmart);
        }

        /// <summary>
        /// Verifies that standard NVMe SMART refresh updates telemetry.
        /// </summary>
        [TestMethod]
        public void StandardNvmeSmartRefreshUpdatesTelemetry()
        {
            // Arrange
            var log = StorageTestData.CreateNvmeSmartLog(percentageUsed: 44);
            var io  = new StorageProbeTestIoControl();

            io.RawIoControlHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var protocol = ReadNvmeProtocol(request);

                if (protocol.DataType != 2)
                {
                    bytesReturned = 0;

                    return false;
                }

                bytesReturned = WriteNvmeResponse(request, response, log);

                return true;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(NvmeProbe.TryRefreshStandardNvmeSmartLog(device, io));

            Assert.AreEqual(56, device.Health);
            CollectionAssert.AreEqual(log, device.Nvme.SmartLogData);

            Assert.IsTrue(device.SupportsSmart);
        }

        /// <summary>
        /// Verifies that standard NVMe probe rejects malformed and zero storage query responses.
        /// </summary>
        [TestMethod]
        public void StandardNvmeProbeRejectsMalformedAndZeroStorageQueryResponses()
        {
            // Arrange
            var shortResponse = new StorageProbeTestIoControl
            {
                RawIoControlHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    bytesReturned = 1;

                    return true;
                },
            };

            // Act and assert
            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(CreateDevice(), shortResponse));

            var invalidOffset = new StorageProbeTestIoControl();

            invalidOffset.RawIoControlHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var protocol = ReadNvmeProtocol(request);

                protocol.ProtocolDataOffset = 0;
                protocol.ProtocolDataLength = 16;

                WriteNvmeProtocol(response, protocol);

                bytesReturned = response.Length;

                return true;
            };

            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(CreateDevice(), invalidOffset));

            var outOfRange = new StorageProbeTestIoControl();

            outOfRange.RawIoControlHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var protocol = ReadNvmeProtocol(request);

                protocol.ProtocolDataOffset = (uint)Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();
                protocol.ProtocolDataLength = uint.MaxValue;

                WriteNvmeProtocol(response, protocol);

                bytesReturned = response.Length;

                return true;
            };

            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(CreateDevice(), outOfRange));

            var zeroPayload = new StorageProbeTestIoControl();

            zeroPayload.RawIoControlHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                bytesReturned = WriteNvmeResponse(request, response, new byte[512]);

                return true;
            };

            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(CreateDevice(), zeroPayload));
        }

        /// <summary>
        /// Verifies that standard NVMe probe rejects invalid input open and refresh failures.
        /// </summary>
        [TestMethod]
        public void StandardNvmeProbeRejectsInvalidInputOpenAndRefreshFailures()
        {
            // Act
            var device     = CreateDevice();
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Assert
            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(null, failedOpen));
            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(device, null));
            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(new StorageDevice(), failedOpen));
            Assert.IsFalse(NvmeProbe.TryPopulateStandardNvmeData(device, failedOpen));
            Assert.IsFalse(NvmeProbe.TryRefreshStandardNvmeSmartLog(null, failedOpen));
            Assert.IsFalse(NvmeProbe.TryRefreshStandardNvmeSmartLog(device, null));
            Assert.IsFalse(NvmeProbe.TryRefreshStandardNvmeSmartLog(new StorageDevice(), failedOpen));
            Assert.IsFalse(NvmeProbe.TryRefreshStandardNvmeSmartLog(device, failedOpen));

            var failedIo = new StorageProbeTestIoControl
            {
                RawIoControlHandler = AlwaysFail,
            };

            Assert.IsFalse(NvmeProbe.TryRefreshStandardNvmeSmartLog(device, failedIo));
        }

        /// <summary>
        /// Verifies the Intel adapter path for controller, namespace and SMART data.
        /// </summary>
        [TestMethod]
        public void IntelNvmeProbePopulatesAllThreePayloadsAndCommandCoordinates()
        {
            // Arrange
            var commands = new List<NvmeCommandCoordinates>();
            using var adapter = new SafeFileHandle(new IntPtr(7), false);

            var io = new StorageProbeTestIoControl { OpenDeviceHandler = _ => adapter };

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                Assert.AreSame(adapter, handle);

                var packet = AssertIntelMiniportRequest(request);
                var opcode = packet.Payload.Cmd.CDW0 & 0xFF;

                commands.Add(new NvmeCommandCoordinates(opcode, packet.Payload.Cmd.NSID, packet.Payload.Cmd.CDW10));
                byte[] payload;

                if (opcode == 0x06 && packet.Payload.Cmd.CDW10 == 1)
                {
                    payload = StorageTestData.CreateIdentifyController();
                }
                else if (opcode == 0x06)
                {
                    payload = CreateIdentifyNamespace();
                }
                else
                {
                    payload = StorageTestData.CreateNvmeSmartLog(percentageUsed: 22);
                }

                Buffer.BlockCopy(payload, 0, packet.DataBuffer, 0, payload.Length);

                StorageTestData.CopyStructure(packet, response);
                bytesReturned = 164 + payload.Length;

                return true;
            };

            var device = CreateIntelAdapterDevice();

            // Act
            var result = IntelNvmeProbe.TryPopulateIntelNvmeData(device, io);

            // Assert
            Assert.IsTrue(result);

            CollectionAssert.AreEqual(
                new[]
                {
                    new NvmeCommandCoordinates(6u, 0u, 1u),
                    new NvmeCommandCoordinates(6u, 1u, 0u),
                    new NvmeCommandCoordinates(2u, uint.MaxValue, 0x007F0002u)
                },
                commands);

            Assert.AreEqual("BlackSharp NVMe", device.ProductName       );
            Assert.AreEqual((ulong)1000      , device.Nvme.NamespaceSize);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual("NVMe PCI", device.Controller.Kind);
            Assert.AreEqual(@"\\.\SCSI4:", io.LastOpenedPath);
            Assert.AreEqual(3, io.ScsiMiniportCallCount);
            Assert.AreEqual(0, io.IntelNvmePassThroughCallCount);
        }

        /// <summary>
        /// Verifies that Intel NVMe SMART refresh updates both SMART buffers.
        /// </summary>
        /// <param name="returnCode">The simulated successful miniport status.</param>
        [TestMethod]
        [DataRow(0u)]
        [DataRow(1u)]
        [DataRow(0x41u)]
        public void IntelNvmeSmartRefreshUpdatesBothSmartBuffers(uint returnCode)
        {
            // Arrange
            var log = StorageTestData.CreateNvmeSmartLog(percentageUsed: 33);
            var io  = new StorageProbeTestIoControl();

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = AssertIntelMiniportRequest(request);

                Assert.AreEqual(2u, packet.Payload.Cmd.CDW0 & 0xFF);
                Assert.AreEqual(0x007F0002u, packet.Payload.Cmd.CDW10);

                packet.Srb.ReturnCode = returnCode;
                Buffer.BlockCopy(log, 0, packet.DataBuffer, 0, log.Length);

                StorageTestData.CopyStructure(packet, response);
                bytesReturned = 164 + log.Length;

                return true;
            };

            var device = CreateIntelAdapterDevice();

            // Act
            var result = IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, io);

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(@"\\.\SCSI4:", io.LastOpenedPath);

            CollectionAssert.AreEqual(log, device.Nvme.IntelSmartLogData);
            CollectionAssert.AreEqual(log, device.Nvme.SmartLogData     );

            Assert.AreEqual(67, device.Health);
        }

        /// <summary>
        /// Verifies that a truncated SMART reply or failed miniport status preserves the cached log.
        /// </summary>
        /// <param name="returnedLength">The simulated reply length in bytes.</param>
        /// <param name="returnCode">The simulated miniport status.</param>
        [TestMethod]
        [DataRow(163, 0u)]
        [DataRow(675, 0u)]
        [DataRow(4261, 0u)]
        [DataRow(676, 4u)]
        [DataRow(676, 0x10001u)]
        public void IntelNvmeSmartRefreshRejectsInvalidMiniportReplies(int returnedLength, uint returnCode)
        {
            // Arrange
            var device = CreateIntelAdapterDevice();

            var previousLog    = StorageTestData.CreateNvmeSmartLog(percentageUsed: 15);
            var replacementLog = StorageTestData.CreateNvmeSmartLog(percentageUsed: 70);

            device.Nvme.SmartLogData = previousLog;

            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
                {
                    var packet = AssertIntelMiniportRequest(request);
                    packet.Srb.ReturnCode = returnCode;

                    Buffer.BlockCopy(replacementLog, 0, packet.DataBuffer, 0, replacementLog.Length);
                    StorageTestData.CopyStructure(packet, response);

                    bytesReturned = returnedLength;
                    return true;
                }
            };

            // Act
            var result = IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, io);

            // Assert
            Assert.IsFalse(result);
            Assert.AreEqual(1, io.ScsiMiniportCallCount);
            Assert.AreSame(previousLog, device.Nvme.SmartLogData);
        }

        /// <summary>
        /// Verifies that the Intel probe requires a recognized controller.
        /// </summary>
        /// <param name="intelController">Whether the simulated controller reports the Intel NVMe service.</param>
        /// <param name="validAddress">Whether the simulated SCSI target is present.</param>
        [TestMethod]
        [DataRow(false, true)]
        [DataRow(true, false)]
        public void IntelNvmeProbeSkipsUnverifiedAdapterTargets(bool intelController, bool validAddress)
        {
            // Arrange
            var device = CreateIntelAdapterDevice();
            device.Controller.Service = intelController ? ControllerServiceNames.IaNvme : "stornvme";

            if (!validAddress)
            {
                device.Scsi.TargetID = null;
            }

            var io = new StorageProbeTestIoControl();

            // Act
            var populated = IntelNvmeProbe.TryPopulateIntelNvmeData(device, io);
            var refreshed = IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, io);

            // Assert
            Assert.IsFalse(populated);
            Assert.IsFalse(refreshed);

            Assert.AreEqual(0, io.OpenDeviceCallCount);
            Assert.AreEqual(0, io.IntelNvmePassThroughCallCount);
        }

        /// <summary>
        /// Verifies that Intel NVMe probe rejects zero payloads invalid input and open failures.
        /// </summary>
        [TestMethod]
        public void IntelNvmeProbeRejectsZeroPayloadsInvalidInputAndOpenFailures()
        {
            // Arrange
            var zeroIo = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = StorageProbeTestIoControl.CopyRequestAndSucceed,
            };

            // Act and assert
            Assert.IsFalse(IntelNvmeProbe.TryPopulateIntelNvmeData(CreateIntelAdapterDevice(), zeroIo));

            Assert.AreEqual(3, zeroIo.ScsiMiniportCallCount);

            Assert.IsFalse(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(CreateIntelAdapterDevice(), zeroIo));

            var device     = CreateIntelAdapterDevice();
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            Assert.IsFalse(IntelNvmeProbe.TryPopulateIntelNvmeData(null, failedOpen));
            Assert.IsFalse(IntelNvmeProbe.TryPopulateIntelNvmeData(device, null));
            Assert.IsFalse(IntelNvmeProbe.TryPopulateIntelNvmeData(new StorageDevice(), failedOpen));
            Assert.IsFalse(IntelNvmeProbe.TryPopulateIntelNvmeData(device, failedOpen));
            Assert.IsFalse(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(null, failedOpen));
            Assert.IsFalse(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, null));
            Assert.IsFalse(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(new StorageDevice(), failedOpen));
            Assert.IsFalse(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, failedOpen));
        }

        /// <summary>
        /// Verifies that NVMe miniport constants produce expected signatures and commands.
        /// </summary>
        [TestMethod]
        public void NvmeMiniportConstantsProduceExpectedSignaturesAndCommands()
        {
            // Act and assert
            CollectionAssert.AreEqual(Encoding.ASCII.GetBytes("IntelNvm"), IntelNvmeConstants.CreateIntelSignature());
            CollectionAssert.AreEqual(
                Encoding.ASCII.GetBytes("NvmeMini"),
                IntelRaidMiniportConstants.CreateNvmeMiniSignature());
            CollectionAssert.AreEqual(
                Encoding.ASCII.GetBytes("IntelNvm"),
                IntelRaidMiniportConstants.CreateIntelMiniSignature());
            CollectionAssert.AreEqual(
                Encoding.ASCII.GetBytes("NvmeRAID"),
                IntelRaidMiniportConstants.CreateNvmeRaidSignature());
            Assert.AreEqual(0x12340006u, IntelNvmeConstants.MakeCdw0(0x06, 0x1234)     );
            Assert.AreEqual(0x007F0002u, IntelNvmeConstants.MakeGetLogPageCdw10(2, 512));
            Assert.AreEqual(2u         , IntelNvmeConstants.MakeGetLogPageCdw10(2, 0)  );
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks the Intel miniport envelope and the SCSI target in a request.
        /// </summary>
        /// <param name="request">The serialized miniport request.</param>
        /// <returns>The decoded NVMe command packet.</returns>
        private static INTEL_NVME_PASS_THROUGH AssertIntelMiniportRequest(byte[] request)
        {
            var packet = MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(request);

            CollectionAssert.AreEqual(Encoding.ASCII.GetBytes("IntelNvm"), packet.Srb.Signature);

            Assert.AreEqual(28u, packet.Srb.HeaderLength);
            Assert.AreEqual(IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH, packet.Srb.ControlCode);
            Assert.AreEqual(4232u, packet.Srb.Length);
            Assert.AreEqual(164u, packet.Payload.ParameterBufferLength);
            Assert.AreEqual(4096u, packet.Payload.ReturnBufferLength);
            Assert.AreEqual((byte)1, packet.Payload.PathID);
            Assert.AreEqual((byte)2, packet.Payload.TargetID);
            Assert.AreEqual((byte)3, packet.Payload.Lun);

            return packet;
        }

        /// <summary>
        /// Creates an Intel NVMe disk with a SCSI adapter address.
        /// </summary>
        /// <returns>The simulated disk.</returns>
        private static StorageDevice CreateIntelAdapterDevice()
        {
            var device = CreateDevice();

            device.Controller.Service = ControllerServiceNames.IaNvme;
            device.Scsi.PortNumber    = 4;
            device.Scsi.PathID        = 1;
            device.Scsi.TargetID      = 2;
            device.Scsi.Lun           = 3;

            return device;
        }

        /// <summary>
        /// Verifies that create device.
        /// </summary>
        /// <returns>A new device instance.</returns>
        private static StorageDevice CreateDevice()
        {
            return new StorageDevice
            {
                DevicePath = @"\\.\PhysicalDrive8",
            };
        }

        /// <summary>
        /// Verifies that successful NVMe storage query.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SuccessfulNvmeStorageQuery(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            var protocol = ReadNvmeProtocol(request);
            byte[] payload;

            if (protocol.DataType == 1 && protocol.ProtocolDataRequestValue == 1)
            {
                payload = StorageTestData.CreateIdentifyController();
            }
            else if (protocol.DataType == 1)
            {
                payload = CreateIdentifyNamespace();
            }
            else
            {
                payload = StorageTestData.CreateNvmeSmartLog();
            }

            bytesReturned = WriteNvmeResponse(request, response, payload);

            return true;
        }

        /// <summary>
        /// Verifies that read NVMe query.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <returns>The NVMe query value read from the underlying device or platform.</returns>
        private static STORAGE_PROPERTY_QUERY_NVME ReadNvmeQuery(byte[] request)
        {
            var size  = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var bytes = new byte[size];

            Buffer.BlockCopy(request, 0, bytes, 0, size);

            return MarshalExtensions.FromBytes<STORAGE_PROPERTY_QUERY_NVME>(bytes);
        }

        /// <summary>
        /// Verifies that read NVMe protocol.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <returns>The NVMe protocol value read from the underlying device or platform.</returns>
        private static STORAGE_PROTOCOL_SPECIFIC_DATA ReadNvmeProtocol(byte[] request)
        {
            var querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();
            var bytes        = new byte[protocolSize];

            Buffer.BlockCopy(request, querySize, bytes, 0, protocolSize);

            return MarshalExtensions.FromBytes<STORAGE_PROTOCOL_SPECIFIC_DATA>(bytes);
        }

        /// <summary>
        /// Verifies that write NVMe protocol.
        /// </summary>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        private static void WriteNvmeProtocol(byte[] response, STORAGE_PROTOCOL_SPECIFIC_DATA protocol)
        {
            var querySize = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var bytes     = MarshalExtensions.GetBytes(protocol);

            Buffer.BlockCopy(bytes, 0, response, querySize, bytes.Length);
        }

        /// <summary>
        /// Verifies that write NVMe response.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="payload">The payload used by the operation.</param>
        /// <returns>The total response length in bytes.</returns>
        private static int WriteNvmeResponse(byte[] request, byte[] response, byte[] payload)
        {
            var querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();
            var protocol     = ReadNvmeProtocol(request);

            protocol.ProtocolDataOffset = (uint)protocolSize;
            protocol.ProtocolDataLength = (uint)payload.Length;

            WriteNvmeProtocol(response, protocol);

            Buffer.BlockCopy(payload, 0, response, querySize + protocolSize, payload.Length);

            return querySize + protocolSize + payload.Length;
        }

        /// <summary>
        /// Verifies that create identify namespace.
        /// </summary>
        /// <returns>The newly created identify namespace entries.</returns>
        private static byte[] CreateIdentifyNamespace()
        {
            var data = new byte[4096];

            data.WriteUInt64LittleEndian(0 , 1000);
            data.WriteUInt64LittleEndian(8 , 900 );
            data.WriteUInt64LittleEndian(16, 700 );

            data[ 25] =  1;
            data[ 26] =  1;
            data[134] = 12;

            return data;
        }

        /// <summary>
        /// Verifies that always fail.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool AlwaysFail(SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned)
        {
            bytesReturned = 0;

            return false;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the NVMe command fields checked by the Intel miniport test.
        /// </summary>
        private readonly struct NvmeCommandCoordinates
        {
            #region Constructor

            /// <summary>
            /// Initializes the captured NVMe command fields.
            /// </summary>
            /// <param name="opcode">The NVMe admin command opcode.</param>
            /// <param name="namespaceID">The NVMe namespace identifier.</param>
            /// <param name="cdw10">The value of command DWORD 10.</param>
            public NvmeCommandCoordinates(uint opcode, uint namespaceID, uint cdw10)
            {
                Opcode      = opcode;
                NamespaceID = namespaceID;
                CDW10       = cdw10;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the NVMe admin command opcode.
            /// </summary>
            public uint Opcode { get; }

            /// <summary>
            /// Gets the NVMe namespace identifier.
            /// </summary>
            public uint NamespaceID { get; }

            /// <summary>
            /// Gets the value of command DWORD 10.
            /// </summary>
            public uint CDW10 { get; }

            #endregion
        }

        #endregion
    }
}
