// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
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
    /// Verifies the behavior of storage standard probe I/O.
    /// </summary>
    [TestClass]
    public sealed class StorageStandardProbeIoTests
    {
        #region Public

        /// <summary>
        /// Verifies that standard ATA probe uses ATA pass through response.
        /// </summary>
        [TestMethod]
        public void StandardAtaProbeUsesAtaPassThroughResponse()
        {
            // Act
            var identify = StorageTestData.CreateAtaIdentify("ATA-SN", "FW1", "ATA MODEL");
            var io       = new StorageProbeTestIoControl();

            // Assert
            io.AtaPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);

                Assert.AreEqual((byte)0xEC, packet.Apt.CurrentTaskFile.bCommandReg  );
                Assert.AreEqual((byte)0xA0, packet.Apt.CurrentTaskFile.bDriveHeadReg);

                Buffer.BlockCopy(identify, 0, packet.Buf, 0, identify.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice();

            var result = StandardAtaProbe.TryPopulateIdentifyData(device, io);

            Assert.IsTrue(result);

            Assert.AreEqual("ATA MODEL", device.ProductName        );
            Assert.AreEqual("ATA-SN"   , device.SerialNumber       );
            Assert.AreEqual("FW1"      , device.ProductRevision    );
            Assert.AreEqual(1          , io.AtaPassThroughCallCount);
            Assert.AreEqual(0          , io.IdePassThroughCallCount);
        }

        /// <summary>
        /// Verifies that standard ATA probe falls back from both ATA targets to ide.
        /// </summary>
        [TestMethod]
        public void StandardAtaProbeFallsBackFromBothAtaTargetsToIde()
        {
            // Arrange
            var identify        = StorageTestData.CreateAtaIdentify("IDE-SN", "I1", "IDE MODEL");
            var observedTargets = new List<byte>();
            var io              = new StorageProbeTestIoControl();

            io.AtaPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);

                observedTargets.Add(packet.Apt.CurrentTaskFile.bDriveHeadReg);

                bytesReturned = 0;

                return false;
            };
            io.IdePassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);

                Buffer.BlockCopy(identify, 0, packet.Buf, 0, identify.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice();

            // Act
            var result = StandardAtaProbe.TryPopulateIdentifyData(device, io);

            // Assert
            Assert.IsTrue(result);

            CollectionAssert.AreEqual(new byte[] { 0xA0, 0xB0 }, observedTargets);
            Assert.AreEqual(2          , io.AtaPassThroughCallCount);
            Assert.AreEqual(1          , io.IdePassThroughCallCount);
            Assert.AreEqual("IDE MODEL", device.ProductName        );
        }

        /// <summary>
        /// Verifies that standard ATA probe falls back to dfp receive data.
        /// </summary>
        [TestMethod]
        public void StandardAtaProbeFallsBackToDfpReceiveData()
        {
            // Act
            var identify = StorageTestData.CreateAtaIdentify("DFP-SN", "D1", "DFP MODEL");

            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = AlwaysFail,
                IdePassThroughHandler = AlwaysFail,
            };

            // Assert
            io.SmartReceiveDriveDataHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var input = MarshalExtensions.FromBytes<SENDCMDINPARAMS>(request);

                Assert.AreEqual((byte)0xEC, input.irDriveRegs.bCommandReg);

                int offset = Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                Buffer.BlockCopy(identify, 0, response, offset, identify.Length);

                bytesReturned = response.Length;

                return true;
            };

            var device = CreateDevice();

            var result = StandardAtaProbe.TryPopulateIdentifyData(device, io);

            Assert.IsTrue(result);

            Assert.AreEqual("DFP MODEL", device.ProductName               );
            Assert.AreEqual(1          , io.SmartReceiveDriveDataCallCount);
            Assert.AreEqual(0          , io.ScsiMiniportCallCount         );
        }

        /// <summary>
        /// Verifies that standard ATA probe falls back to SCSI miniport.
        /// </summary>
        [TestMethod]
        public void StandardAtaProbeFallsBackToScsiMiniport()
        {
            // Arrange
            var identify = StorageTestData.CreateAtaIdentify("SCSI-SN", "S1", "SCSI ATA MODEL");

            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler        = AlwaysFail,
                IdePassThroughHandler        = AlwaysFail,
                SmartReceiveDriveDataHandler = AlwaysFail,
                ScsiAddressSucceeds          = true,
                ScsiAddress                  = new ScsiAddressInfo { TargetID = 4 },
            };

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                int offset = Marshal.SizeOf<SRB_IO_CONTROL>()
                    + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                Buffer.BlockCopy(identify, 0, response, offset, identify.Length);

                bytesReturned = response.Length;

                return true;
            };

            var device = CreateDevice();

            // Act
            var result = StandardAtaProbe.TryPopulateIdentifyData(device, io);

            // Assert
            Assert.IsTrue(result);

            Assert.AreEqual("SCSI ATA MODEL", device.ProductName      );
            Assert.AreEqual(1               , io.ScsiMiniportCallCount);
        }

        /// <summary>
        /// Verifies that standard ATA probe rejects invalid inputs open failure and all read failures.
        /// </summary>
        [TestMethod]
        public void StandardAtaProbeRejectsInvalidInputsOpenFailureAndAllReadFailures()
        {
            // Act
            var device     = CreateDevice();
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Assert
            Assert.IsFalse(StandardAtaProbe.TryPopulateIdentifyData(null, failedOpen));
            Assert.IsFalse(StandardAtaProbe.TryPopulateIdentifyData(device, null));
            Assert.IsFalse(StandardAtaProbe.TryPopulateIdentifyData(new StorageDevice(), failedOpen));
            Assert.IsFalse(StandardAtaProbe.TryPopulateIdentifyData(device, failedOpen));

            var allFail = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler        = AlwaysFail,
                IdePassThroughHandler        = AlwaysFail,
                SmartReceiveDriveDataHandler = AlwaysFail,
                ScsiAddressSucceeds          = false,
            };

            Assert.IsFalse(StandardAtaProbe.TryPopulateIdentifyData(device, allFail));

            Assert.AreEqual(2, allFail.AtaPassThroughCallCount       );
            Assert.AreEqual(2, allFail.IdePassThroughCallCount       );
            Assert.AreEqual(2, allFail.SmartReceiveDriveDataCallCount);
        }

        /// <summary>
        /// Verifies that SCSI inquiry probe reads standard serial and identifier pages.
        /// </summary>
        [TestMethod]
        public void ScsiInquiryProbeReadsStandardSerialAndIdentifierPages()
        {
            // Arrange
            var io = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                byte page  = packet.Spt.Cdb[2];

                if (packet.Spt.Cdb[1] == 0)
                {
                    packet.DataBuf[0] = 0;

                    StorageTestData.WriteFixedAscii(packet.DataBuf, 8 , 8 , "VENDOR"      );
                    StorageTestData.WriteFixedAscii(packet.DataBuf, 16, 16, "SCSI PRODUCT");
                    StorageTestData.WriteFixedAscii(packet.DataBuf, 32, 4 , "R2"          );
                }
                else if (page == 0x80)
                {
                    packet.DataBuf[1] = 0x80;
                    packet.DataBuf[3] = 7;

                    Encoding.ASCII.GetBytes("SERIAL7").CopyTo(packet.DataBuf, 4);
                }
                else if (page == 0x83)
                {
                    packet.DataBuf[1] = 0x83;
                    packet.DataBuf[3] = 10;
                    packet.DataBuf[4] = 1;
                    packet.DataBuf[5] = 3;
                    packet.DataBuf[7] = 6;

                    Encoding.ASCII.GetBytes("ID-123").CopyTo(packet.DataBuf, 8);
                }

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice();

            // Act
            var result = ScsiInquiryProbe.TryPopulateData(device, io);

            // Assert
            Assert.IsTrue(result);

            Assert.AreEqual("VENDOR"      , device.VendorName           );
            Assert.AreEqual("SCSI PRODUCT", device.ProductName          );
            Assert.AreEqual("SERIAL7"     , device.SerialNumber         );
            Assert.AreEqual("ID-123"      , device.Scsi.DeviceIdentifier);
            Assert.AreEqual(3             , io.ScsiPassThroughCallCount );
        }

        /// <summary>
        /// Verifies that SCSI inquiry probe requires non empty standard inquiry but treats vpd as optional.
        /// </summary>
        [TestMethod]
        public void ScsiInquiryProbeRequiresNonEmptyStandardInquiryButTreatsVpdAsOptional()
        {
            // Arrange
            var io = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                if (packet.Spt.Cdb[1] == 0)
                {
                    StorageTestData.WriteFixedAscii(packet.DataBuf, 16, 16, "PRODUCT");

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }

                bytesReturned = 0;

                return false;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(ScsiInquiryProbe.TryPopulateData(device, io));

            Assert.AreEqual("PRODUCT", device.ProductName         );
            Assert.AreEqual(3        , io.ScsiPassThroughCallCount);

            var emptyIo = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = StorageProbeTestIoControl.CopyRequestAndSucceed,
            };

            Assert.IsFalse(ScsiInquiryProbe.TryPopulateData(CreateDevice(), emptyIo));

            Assert.AreEqual(1, emptyIo.ScsiPassThroughCallCount);
        }

        /// <summary>
        /// Verifies that SCSI capacity probe uses read capacity 16.
        /// </summary>
        [TestMethod]
        public void ScsiCapacityProbeUsesReadCapacity16()
        {
            // Arrange
            var io = new StorageProbeTestIoControl();

            // Act and assert
            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(request);

                Assert.AreEqual((byte)0x9E, packet.Spt.Cdb[0]);

                packet.DataBuf.WriteUInt64BigEndian(0, 999);

                packet.DataBuf.WriteUInt32BigEndian(8, 4096);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice();

            var result = ScsiCapacityProbe.TryPopulateData(device, io);

            Assert.IsTrue(result);

            Assert.AreEqual((ulong)999          , device.Scsi.LastLogicalBlockAddress);
            Assert.AreEqual((uint)4096          , device.Scsi.LogicalBlockLength     );
            Assert.AreEqual((ulong)4_096_000    , device.DiskSizeBytes               );
            Assert.AreEqual("SCSI Read Capacity", device.CapacitySource              );
            Assert.AreEqual(1                   , io.ScsiPassThroughCallCount        );
        }

        /// <summary>
        /// Verifies that SCSI capacity probe falls back to read capacity 10.
        /// </summary>
        [TestMethod]
        public void ScsiCapacityProbeFallsBackToReadCapacity10()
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
                if (calls == 1)
                {
                    bytesReturned = 0;

                    return false;
                }

                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                Assert.AreEqual((byte)0x25, packet.Spt.Cdb[0]);

                packet.DataBuf.WriteUInt32BigEndian(0, 15 );
                packet.DataBuf.WriteUInt32BigEndian(4, 512);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice();

            Assert.IsTrue(ScsiCapacityProbe.TryPopulateData(device, io));

            Assert.AreEqual((ulong)8192, device.DiskSizeBytes       );
            Assert.AreEqual(2          , io.ScsiPassThroughCallCount);
        }

        /// <summary>
        /// Verifies that SCSI capacity probe preserves existing size and handles overflow.
        /// </summary>
        [TestMethod]
        public void ScsiCapacityProbePreservesExistingSizeAndHandlesOverflow()
        {
            // Arrange
            var existing = CreateDevice();

            existing.DiskSizeBytes  = 123;
            existing.CapacitySource = "Existing";

            // Act
            var existingIo = CreateCapacity16Io(9, 512);

            // Assert
            Assert.IsTrue(ScsiCapacityProbe.TryPopulateData(existing, existingIo));

            Assert.AreEqual((ulong)123, existing.DiskSizeBytes );
            Assert.AreEqual("Existing", existing.CapacitySource);

            var overflow   = CreateDevice();
            var overflowIo = CreateCapacity16Io(ulong.MaxValue, 4096);

            Assert.IsTrue(ScsiCapacityProbe.TryPopulateData(overflow, overflowIo));

            Assert.IsNull(overflow.DiskSizeBytes);

            Assert.AreEqual((ulong)ulong.MaxValue, overflow.Scsi.LastLogicalBlockAddress);
        }

        /// <summary>
        /// Verifies that SCSI probes reject invalid input open failure and I/O failure.
        /// </summary>
        [TestMethod]
        public void ScsiProbesRejectInvalidInputOpenFailureAndIoFailure()
        {
            // Act
            var device     = CreateDevice();
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Assert
            Assert.IsFalse(ScsiInquiryProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(ScsiInquiryProbe.TryPopulateData(device, null));
            Assert.IsFalse(ScsiInquiryProbe.TryPopulateData(new StorageDevice(), failedOpen));
            Assert.IsFalse(ScsiInquiryProbe.TryPopulateData(device, failedOpen));
            Assert.IsFalse(ScsiCapacityProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(ScsiCapacityProbe.TryPopulateData(device, null));
            Assert.IsFalse(ScsiCapacityProbe.TryPopulateData(new StorageDevice(), failedOpen));
            Assert.IsFalse(ScsiCapacityProbe.TryPopulateData(device, failedOpen));

            var failedIo = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = AlwaysFail,
            };

            Assert.IsFalse(ScsiCapacityProbe.TryPopulateData(device, failedIo));

            Assert.AreEqual(2, failedIo.ScsiPassThroughCallCount);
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
                DevicePath = @"\\.\PhysicalDrive9",
            };
        }

        /// <summary>
        /// Creates a SCSI READ CAPACITY(16) I/O test double.
        /// </summary>
        /// <param name="lastLba">The last lba used by the operation.</param>
        /// <param name="blockLength">The block length used by the operation.</param>
        /// <returns>A new READ CAPACITY(16) I/O test double.</returns>
        private static StorageProbeTestIoControl CreateCapacity16Io(ulong lastLba, uint blockLength)
        {
            var io = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(request);

                packet.DataBuf.WriteUInt64BigEndian(0, lastLba);

                packet.DataBuf.WriteUInt32BigEndian(8, blockLength);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            return io;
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
