// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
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
        /// Verifies that Intel NVMe probe populates all three payloads and command coordinates.
        /// </summary>
        [TestMethod]
        public void IntelNvmeProbePopulatesAllThreePayloadsAndCommandCoordinates()
        {
            // Arrange
            var seenCoordinates = new List<string>();
            var io              = new StorageProbeTestIoControl();

            io.IntelNvmePassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(request);

                seenCoordinates.Add(packet.Payload.PathID + ":" + packet.Payload.TargetID + ":" + packet.Payload.Lun);

                var opcode = (byte)(packet.Payload.Cmd.CDW0 & 0xFF);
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

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice();

            device.Scsi.PathID   = 1;
            device.Scsi.TargetID = 2;
            device.Scsi.Lun      = 3;

            // Assert
            Assert.IsTrue(IntelNvmeProbe.TryPopulateIntelNvmeData(device, io));

            CollectionAssert.AreEqual(
                new[] { "1:2:3", "1:2:3", "1:2:3" },
                seenCoordinates);
            Assert.AreEqual("BlackSharp NVMe", device.ProductName       );
            Assert.AreEqual((ulong)1000      , device.Nvme.NamespaceSize);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual("NVMe PCI", device.Controller.Kind          );
            Assert.AreEqual(3         , io.IntelNvmePassThroughCallCount);
        }

        /// <summary>
        /// Verifies that Intel NVMe SMART refresh updates both SMART buffers.
        /// </summary>
        [TestMethod]
        public void IntelNvmeSmartRefreshUpdatesBothSmartBuffers()
        {
            // Arrange
            var log = StorageTestData.CreateNvmeSmartLog(percentageUsed: 33);
            var io  = new StorageProbeTestIoControl();

            io.IntelNvmePassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(request);

                Buffer.BlockCopy(log, 0, packet.DataBuffer, 0, log.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, io));

            CollectionAssert.AreEqual(log, device.Nvme.IntelSmartLogData.Take(log.Length).ToArray());
            CollectionAssert.AreEqual(log, device.Nvme.SmartLogData.Take(log.Length).ToArray()     );
            Assert.AreEqual(67, device.Health);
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
                IntelNvmePassThroughHandler = StorageProbeTestIoControl.CopyRequestAndSucceed,
            };

            // Act and assert
            Assert.IsFalse(IntelNvmeProbe.TryPopulateIntelNvmeData(CreateDevice(), zeroIo));

            Assert.AreEqual(3, zeroIo.IntelNvmePassThroughCallCount);

            Assert.IsFalse(IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(CreateDevice(), zeroIo));

            var device     = CreateDevice();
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
            CollectionAssert.AreEqual(Encoding.ASCII.GetBytes("IntelNVM"), IntelNvmeConstants.CreateIntelSignature());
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

            data[26]  = 1;
            data[132] = 12;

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
    }
}
