// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage vendor NVMe probe.
    /// </summary>
    [TestClass]
    public sealed class StorageVendorNvmeProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that Samsung NVMe SCSI probe reads identify and SMART payloads.
        /// </summary>
        [TestMethod]
        public void SamsungNvmeScsiProbeReadsIdentifyAndSmartPayloads()
        {
            // Arrange
            int calls = 0;
            var io    = new StorageProbeTestIoControl();

            // Act and assert
            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                calls++;

                Assert.AreEqual((byte)0xA2, request[36]);

                var payload = request[39] == 0x06
                    ? StorageTestData.CreateIdentifyController()
                    : StorageTestData.CreateNvmeSmartLog(percentageUsed: 25);

                Buffer.BlockCopy(payload, 0, response, 80, payload.Length);

                bytesReturned = response.Length;

                return true;
            };

            var device = new StorageDevice
            {
                DevicePath  = @"\\.\PhysicalDrive5",
                DisplayName = "Samsung Portable NVMe",
            };

            Assert.IsTrue(SamsungNvmeScsiProbe.TryPopulateData(device, io));

            Assert.AreEqual(2                , calls              );
            Assert.AreEqual("BlackSharp NVMe", device.ProductName );
            Assert.AreEqual("NVME-SERIAL"    , device.SerialNumber);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(75                       , device.Health         );
            Assert.AreEqual(StorageTransportKind.Nvme, device.TransportKind  );
            Assert.AreEqual(StorageBusType.Nvme      , device.BusType        );
            Assert.AreEqual("NVMe PCI"               , device.Controller.Kind);
        }

        /// <summary>
        /// Verifies that Samsung NVMe SCSI probe rejects non Samsung open failure status and zero payload.
        /// </summary>
        [TestMethod]
        public void SamsungNvmeScsiProbeRejectsNonSamsungOpenFailureStatusAndZeroPayload()
        {
            // Arrange
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Act and assert
            Assert.IsFalse(SamsungNvmeScsiProbe.TryPopulateData(new StorageDevice(), failedOpen));

            var samsung = new StorageDevice
            {
                DevicePath = @"\\.\PhysicalDrive5",
                VendorName = "Samsung",
            };

            Assert.IsFalse(SamsungNvmeScsiProbe.TryPopulateData(samsung, null));
            Assert.IsFalse(SamsungNvmeScsiProbe.TryPopulateData(samsung, failedOpen));

            var statusError = new StorageProbeTestIoControl();

            statusError.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                response[2]   = 1;
                bytesReturned = response.Length;

                return true;
            };

            Assert.IsFalse(SamsungNvmeScsiProbe.TryPopulateData(samsung, statusError));

            var zero = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = CopyUnchangedAndSucceed,
            };

            Assert.IsFalse(SamsungNvmeScsiProbe.TryPopulateData(samsung, zero));
        }

        /// <summary>
        /// Verifies that vroc NVMe pass through populates namespace controller and SMART data.
        /// </summary>
        [TestMethod]
        public void VrocNvmePassThroughPopulatesNamespaceControllerAndSmartData()
        {
            // Arrange
            var returnCodes = new List<uint>();
            var io          = new StorageProbeTestIoControl();

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<NVME_PASS_THROUGH_IOCTL>(request);

                returnCodes.Add(packet.SrbIoCtrl.ReturnCode);

                var opcode = (byte)packet.NVMeCmd[0];
                byte[] payload;

                if (opcode == 0x06 && packet.NVMeCmd[10] == 0)
                {
                    payload = CreateIdentifyNamespace();
                }
                else if (opcode == 0x06)
                {
                    payload = StorageTestData.CreateIdentifyController();
                }
                else
                {
                    payload = StorageTestData.CreateNvmeSmartLog(percentageUsed: 12);
                }

                Buffer.BlockCopy(payload, 0, packet.DataBuffer, 0, payload.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateVrocDevice();

            device.Scsi.PathID   = 1;
            device.Scsi.TargetID = 2;
            device.Scsi.Lun      = 3;

            // Assert
            Assert.IsTrue(VrocNvmePassThroughProbe.TryPopulateData(device, io));

            CollectionAssert.AreEqual(
                new uint[] { 0x86010203, 0x86010203, 0x86010203 },
                returnCodes);
            Assert.AreEqual((ulong)1000      , device.Nvme.NamespaceSize);
            Assert.AreEqual("BlackSharp NVMe", device.ProductName       );

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual("NVMe RAID"  , device.Controller.Kind    );
            Assert.AreEqual(@"\\.\SCSI4:", device.AlternateDevicePath);

            Assert.IsTrue(device.ProbeTrace.Any(value => value.Contains("VROC path")));
        }

        /// <summary>
        /// Verifies that vroc SMART refresh updates both buffers.
        /// </summary>
        [TestMethod]
        public void VrocSmartRefreshUpdatesBothBuffers()
        {
            // Arrange
            var log = StorageTestData.CreateNvmeSmartLog(percentageUsed: 40);
            var io  = new StorageProbeTestIoControl();

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<NVME_PASS_THROUGH_IOCTL>(request);

                Buffer.BlockCopy(log, 0, packet.DataBuffer, 0, log.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateVrocDevice();

            // Assert
            Assert.IsTrue(VrocNvmePassThroughProbe.TryRefreshSmartLog(device, io));

            CollectionAssert.AreEqual(log, device.Nvme.SmartLogData     );
            CollectionAssert.AreEqual(log, device.Nvme.IntelSmartLogData);
            Assert.AreEqual(60, device.Health);
        }

        /// <summary>
        /// Verifies that a VROC refresh replaces the previous log for a complete SMART reply.
        /// </summary>
        /// <param name="reportedLengthAdjustment">The adjustment applied to the complete reply length.</param>
        /// <param name="expectSuccess">Whether the reply should replace the cached log.</param>
        [TestMethod]
        [DataRow(-400, false)]
        [DataRow(-1, false)]
        [DataRow(0, true)]
        [DataRow(4096, false)]
        public void VrocSmartRefreshChecksReturnedLength(int reportedLengthAdjustment, bool expectSuccess)
        {
            // Arrange
            var oldLog     = StorageTestData.CreateNvmeSmartLog(percentageUsed: 20);
            var newLog     = StorageTestData.CreateNvmeSmartLog(percentageUsed: 40);
            var dataOffset = Marshal.OffsetOf<NVME_PASS_THROUGH_IOCTL>(nameof(NVME_PASS_THROUGH_IOCTL.DataBuffer)).ToInt32();

            var device = CreateVrocDevice();
            var io     = new StorageProbeTestIoControl();

            device.Nvme.SmartLogData      = oldLog;
            device.Nvme.IntelSmartLogData = oldLog;

            io.ScsiMiniportHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                var payloadLength = Math.Min(newLog.Length, newLog.Length + reportedLengthAdjustment);
                Buffer.BlockCopy(newLog, 0, response, dataOffset, payloadLength);

                bytesReturned = dataOffset + newLog.Length + reportedLengthAdjustment;

                return true;
            };

            // Act
            var result = VrocNvmePassThroughProbe.TryRefreshSmartLog(device, io);

            // Assert
            Assert.AreEqual(expectSuccess, result);

            CollectionAssert.AreEqual(expectSuccess ? newLog : oldLog, device.Nvme.SmartLogData);
            CollectionAssert.AreEqual(expectSuccess ? newLog : oldLog, device.Nvme.IntelSmartLogData);
        }

        /// <summary>
        /// Verifies that vroc probe rejects wrong family missing port failures and zero payloads.
        /// </summary>
        [TestMethod]
        public void VrocProbeRejectsWrongFamilyMissingPortFailuresAndZeroPayloads()
        {
            // Arrange
            var io = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Act and assert
            Assert.IsFalse(VrocNvmePassThroughProbe.TryPopulateData(null, io));
            Assert.IsFalse(VrocNvmePassThroughProbe.TryPopulateData(new StorageDevice(), io));
            Assert.IsFalse(VrocNvmePassThroughProbe.TryRefreshSmartLog(null, io));
            Assert.IsFalse(VrocNvmePassThroughProbe.TryRefreshSmartLog(new StorageDevice(), io));

            var device = CreateVrocDevice();

            Assert.IsFalse(VrocNvmePassThroughProbe.TryPopulateData(device, null));
            Assert.IsFalse(VrocNvmePassThroughProbe.TryPopulateData(device, io));
            Assert.IsFalse(VrocNvmePassThroughProbe.TryRefreshSmartLog(device, io));

            var zero = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = ZeroVrocDataAndSucceed,
            };

            Assert.IsFalse(VrocNvmePassThroughProbe.TryPopulateData(device, zero));
            Assert.IsFalse(VrocNvmePassThroughProbe.TryRefreshSmartLog(device, zero));
        }

        /// <summary>
        /// Verifies that Intel raid miniport chooses primary signature by service.
        /// </summary>
        [TestMethod]
        public void IntelRaidMiniportChoosesPrimarySignatureByService()
        {
            // Arrange
            var expectations = new Dictionary<string, string>
            {
                ["iaVROC"]   = "NvmeRAID",
                ["iaStorAC"] = "IntelNvm",
                ["other"]    = "NvmeMini",
            };

            // Act and assert
            foreach (var expectation in expectations)
            {
                var signatures = new List<string>();

                var io     = CreateIntelRaidIo(signatures, null);
                var device = CreateRaidDevice(expectation.Key);

                Assert.IsTrue(IntelRaidMiniportProbe.TryPopulateData(device, io));

                Assert.AreEqual(3, signatures.Count);

                Assert.IsTrue(signatures.All(value => value == expectation.Value));

                Assert.AreEqual("BlackSharp NVMe", device.ProductName       );
                Assert.AreEqual((ulong)1000      , device.Nvme.NamespaceSize);

                Assert.IsTrue(device.SupportsSmart);

                Assert.AreEqual(@"\\.\SCSI6:", device.AlternateDevicePath);
            }
        }

        /// <summary>
        /// Verifies that Intel raid signature sweep tries unique signatures until complete success.
        /// </summary>
        [TestMethod]
        public void IntelRaidSignatureSweepTriesUniqueSignaturesUntilCompleteSuccess()
        {
            // Arrange
            var signatures = new List<string>();

            var io = CreateIntelRaidIo(signatures, "NvmeRAID");

            // Act
            var device = CreateRaidDevice("iaStorVD");

            using var handle = new SafeFileHandle(new IntPtr(1), false);

            // Assert
            Assert.IsTrue(IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweepFromHandle(device, io, handle, @"\\.\SCSI6:"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "IntelNvm", "IntelNvm", "IntelNvm",
                    "NvmeMini", "NvmeMini", "NvmeMini",
                    "NvmeRAID", "NvmeRAID", "NvmeRAID",
                },
                signatures);

            Assert.IsTrue(device.SupportsSmart);
        }

        /// <summary>
        /// Verifies that a partial reply preserves identity. The next signature can supply a fresh SMART log.
        /// </summary>
        /// <param name="cachedPages">Whether the disk starts with previously read namespace and SMART pages.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void IntelRaidSignatureSweepContinuesUntilItReadsNewSmartData(bool cachedPages)
        {
            // Arrange
            var device = CreateRaidDevice("iaStorVD");

            if (cachedPages)
            {
                device.Nvme.IdentifyNamespaceData = CreateIdentifyNamespace();
                device.Nvme.IntelSmartLogData     = StorageTestData.CreateNvmeSmartLog(percentageUsed: 99);
                device.Nvme.SmartLogData          = device.Nvme.IntelSmartLogData;
                device.SupportsSmart              = true;
            }

            var oldLog = device.Nvme.IntelSmartLogData;
            var io     = CreateIntelRaidIo(new List<string>(), null);
            var reply  = io.ScsiMiniportHandler;

            io.ScsiMiniportHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                var packet               = MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(request);
                var signature            = Encoding.ASCII.GetString(packet.Srb.Signature);
                var isIdentifyController = (packet.Payload.Cmd.CDW0 & 0xFF) == 6 && packet.Payload.Cmd.CDW10 == 1;

                if ((signature == "IntelNvm" && isIdentifyController) || (signature == "NvmeMini" && !isIdentifyController))
                {
                    return reply(handle, request, response, out bytesReturned);
                }

                bytesReturned = 0;

                return false;
            };

            // Act
            var read = IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep(device, io);

            // Assert
            Assert.IsTrue(read);
            Assert.AreEqual("BlackSharp NVMe", device.ProductName);
            Assert.AreEqual((ulong)1000, device.Nvme.NamespaceSize);

            Assert.IsTrue(device.SupportsSmart);
            Assert.AreNotSame(oldLog, device.Nvme.IntelSmartLogData);
            Assert.AreEqual(6, io.ScsiMiniportCallCount);
        }

        /// <summary>
        /// Verifies that both Intel signature sweeps stop on a device error.
        /// </summary>
        /// <param name="fromHandle">Whether to use an existing adapter handle.</param>
        /// <param name="failedCommand">The ordinal of the failed command.</param>
        [TestMethod]
        [DataRow(false, 1)]
        [DataRow(true, 1)]
        [DataRow(false, 2)]
        [DataRow(true, 2)]
        [DataRow(false, 3)]
        [DataRow(true, 3)]
        public void IntelRaidSignatureSweepsStopAfterDeviceError(bool fromHandle, int failedCommand)
        {
            // Arrange
            var device = CreateRaidDevice("iaStorVD");
            var io = CreateIntelRaidIo(new List<string>(), null);

            var reply = io.ScsiMiniportHandler;

            io.ScsiMiniportHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                if (io.ScsiMiniportCallCount == failedCommand)
                {
                    io.LastIoControlError = 1117;
                    bytesReturned = 0;
                    return false;
                }

                return reply(handle, request, response, out bytesReturned);
            };

            using var adapter = new SafeFileHandle(new IntPtr(1), false);

            // Act
            var read = fromHandle
                ? IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweepFromHandle(device, io, adapter, @"\\.\SCSI6:")
                : IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep(device, io);

            // Assert
            Assert.AreEqual(failedCommand, io.ScsiMiniportCallCount);
            Assert.AreEqual(failedCommand > 1, read);
            Assert.AreEqual(failedCommand > 1, device.Nvme.IdentifyControllerData?.Length > 0);
            Assert.AreEqual(failedCommand > 2, device.Nvme.IdentifyNamespaceData ?.Length > 0);

            Assert.IsFalse(device.SupportsSmart);
        }

        /// <summary>
        /// Verifies that the RAID composite retains identity and stops after a device error.
        /// </summary>
        [TestMethod]
        public void RaidMasterCompositeStopsAfterPartialIntelRead()
        {
            // Arrange
            var device = CreateRaidDevice("iaStorVD");
            var io = CreateIntelRaidIo(new List<string>(), null);

            var reply = io.ScsiMiniportHandler;

            io.ScsiMiniportHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                if (io.ScsiMiniportCallCount == 2)
                {
                    io.LastIoControlError = 1117;
                    bytesReturned = 0;
                    return false;
                }

                return reply(handle, request, response, out bytesReturned);
            };

            // Act
            var read = RaidMasterPortCompositeProbe.TryPopulateData(device, io);

            // Assert
            Assert.IsTrue(read);

            Assert.AreEqual("BlackSharp NVMe", device.ProductName);
            Assert.AreEqual(2, io.ScsiMiniportCallCount);
            Assert.AreEqual(0, io.ScsiPassThroughCallCount);

            Assert.IsFalse(device.SupportsSmart);
        }

        /// <summary>
        /// Verifies that raid master composite runs Intel signature sweep for rst controller.
        /// </summary>
        [TestMethod]
        public void RaidMasterCompositeRunsIntelSignatureSweepForRstController()
        {
            // Arrange
            var signatures = new List<string>();

            var io           = CreateIntelRaidIo(signatures, null);
            var intelHandler = io.ScsiMiniportHandler;

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var header    = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);
                var signature = Encoding.ASCII.GetString(header.Signature).TrimEnd('\0');

                if (signature == "IntelNvm" || signature == "NvmeMini" || signature == "NvmeRAID")
                {
                    return intelHandler(handle, request, response, out bytesReturned);
                }

                bytesReturned = 0;

                return false;
            };

            // Act
            var device = CreateRaidDevice("iaStorAC");

            // Assert
            Assert.IsTrue(RaidMasterPortCompositeProbe.TryPopulateData(device, io));

            Assert.AreEqual("BlackSharp NVMe", device.ProductName);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(@"\\.\SCSI6:", device.AlternateDevicePath);
            CollectionAssert.AreEqual(new[] { "IntelNvm", "IntelNvm", "IntelNvm" }, signatures);
        }

        /// <summary>
        /// Verifies that the RAID composite skips a deferred Intel request.
        /// </summary>
        /// <param name="deferred">The Intel probe operation deferred by the device plan.</param>
        [TestMethod]
        [DataRow(StorageProbeOperation.IntelRaidMiniport)]
        [DataRow(StorageProbeOperation.IntelRaidMiniportSignatureSweep)]
        public void RaidMasterCompositeSkipsDeferredIntelRequests(StorageProbeOperation deferred)
        {
            // Arrange
            var device = CreateRaidDevice("iaStorVD");
            device.ProbePlan = StorageProbePlan.CreateForFullProbe(device);
            device.ProbePlan.DeferredRefreshOperation = deferred;

            var signatures = new List<string>();
            var io         = CreateIntelRaidIo(signatures, null);
            var intel      = io.ScsiMiniportHandler;

            io.StorageAdapterDescriptorSucceeds = true;
            io.StorageAdapterDescriptor = new StorageAdapterDescriptorInfo { BusType = StorageBusType.Sas };

            io.ScsiMiniportHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                var header = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);
                if (header.ControlCode == IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH)
                {
                    return intel(handle, request, response, out bytesReturned);
                }

                bytesReturned = 0;

                return false;
            };

            // Act
            var read = RaidMasterPortCompositeProbe.TryPopulateData(device, io);

            // Assert
            Assert.IsTrue(read);
            Assert.IsEmpty(signatures);
            Assert.AreEqual(StorageBusType.Sas, device.BusType);
        }

        /// <summary>
        /// Verifies that Intel raid miniport rejects invalid inputs open failure and zero payloads.
        /// </summary>
        [TestMethod]
        public void IntelRaidMiniportRejectsInvalidInputsOpenFailureAndZeroPayloads()
        {
            // Arrange
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Act and assert
            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateData(new StorageDevice(), failedOpen));
            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep(null, failedOpen));
            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep(new StorageDevice(), failedOpen));

            var device = CreateRaidDevice("other");

            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateData(device, null));
            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateData(device, failedOpen));

            var zero = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = CopyUnchangedAndSucceed,
            };

            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateData(device, zero));

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateDataFromHandle(device, zero, invalid, "x"));
            Assert.IsFalse(IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweepFromHandle(device, zero, invalid, "x"));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create Intel raid I/O.
        /// </summary>
        /// <param name="signatures">The signatures used by the operation.</param>
        /// <param name="onlySuccessfulSignature">The only successful signature used by the operation.</param>
        /// <returns>A new Intel raid I/O instance.</returns>
        private static StorageProbeTestIoControl CreateIntelRaidIo(List<string> signatures, string onlySuccessfulSignature)
        {
            var io = new StorageProbeTestIoControl();

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(request);
                var signature = Encoding.ASCII.GetString(packet.Srb.Signature).TrimEnd('\0');

                signatures.Add(signature);

                if (onlySuccessfulSignature != null
                 && !string.Equals(signature, onlySuccessfulSignature, StringComparison.Ordinal))
                {
                    bytesReturned = 0;

                    return false;
                }

                var opcode = (byte)(packet.Payload.Cmd.CDW0 & 0xFF);
                byte[] payload;

                if (opcode == 0x02)
                {
                    payload = StorageTestData.CreateNvmeSmartLog(percentageUsed: 18);
                }
                else if (packet.Payload.Cmd.CDW10 == 1)
                {
                    payload = StorageTestData.CreateIdentifyController();
                }
                else
                {
                    payload = CreateIdentifyNamespace();
                }

                Buffer.BlockCopy(payload, 0, packet.DataBuffer, 0, payload.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            return io;
        }

        /// <summary>
        /// Verifies that create vroc device.
        /// </summary>
        /// <returns>A new vroc device instance.</returns>
        private static StorageDevice CreateVrocDevice()
        {
            var device = new StorageDevice();

            device.Controller.Family = StorageControllerFamily.IntelVroc;
            device.Scsi.PortNumber   = 4;

            return device;
        }

        /// <summary>
        /// Verifies that create raid device.
        /// </summary>
        /// <param name="service">The service used by the operation.</param>
        /// <returns>A new raid device instance.</returns>
        private static StorageDevice CreateRaidDevice(string service)
        {
            var device = new StorageDevice();

            device.Controller.Service = service;
            device.Controller.Family = service == "iaVROC"
                ? StorageControllerFamily.IntelVroc
                : StorageControllerFamily.IntelRst;
            device.Scsi.PortNumber = 6;

            return device;
        }

        /// <summary>
        /// Verifies that create identify namespace.
        /// </summary>
        /// <returns>The newly created identify namespace entries.</returns>
        private static byte[] CreateIdentifyNamespace()
        {
            var data = new byte[4096];

            data.WriteUInt64LittleEndian(0, 1000);
            data.WriteUInt64LittleEndian(8, 900 );

            data[ 25] =  1;
            data[ 26] =  1;
            data[134] = 12;

            return data;
        }

        /// <summary>
        /// Verifies that copy unchanged and succeed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool CopyUnchangedAndSucceed(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            bytesReturned = response.Length;

            return true;
        }

        /// <summary>
        /// Verifies that zero vroc data and succeed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ZeroVrocDataAndSucceed(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            var packet =
                MarshalExtensions.FromBytes<NVME_PASS_THROUGH_IOCTL>(request);

            Array.Clear(packet.DataBuffer, 0, packet.DataBuffer.Length);

            bytesReturned = StorageTestData.CopyStructure(packet, response);

            return true;
        }

        #endregion
    }
}
