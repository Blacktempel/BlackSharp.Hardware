// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage SCSI sat probe.
    /// </summary>
    [TestClass]
    public sealed class StorageScsiSatProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that sat identify builds and executes every vendor flavor.
        /// </summary>
        [TestMethod]
        public void SatIdentifyBuildsAndExecutesEveryVendorFlavor()
        {
            // Act and assert
            foreach (var mapping in GetVendorOpcodes())
            {
                byte observedOpcode = 0;
                byte observedTarget = 0;
                var io              = new StorageProbeTestIoControl();

                io.ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet =
                        MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    observedOpcode = packet.Spt.Cdb[0];
                    observedTarget = FindAtaTarget(packet.Spt.Cdb);

                    var identify = StorageTestData.CreateAtaIdentify("SAT-SN", "S1", "SAT MODEL " + mapping.Key.ToString("X4"));

                    Buffer.BlockCopy(identify, 0, packet.DataBuf, 0, identify.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                };

                var device = CreateDevice(mapping.Key);

                using var handle = new SafeFileHandle(new IntPtr(1), false);

                Assert.IsTrue(
                    ScsiSatProbe.TryPopulateIdentifyDataFromHandle(device, io, handle),
                    mapping.Key.ToString("X4"));

                Assert.AreEqual(mapping.Value, observedOpcode, mapping.Key.ToString("X4"));
                Assert.AreEqual((byte)0xA0   , observedTarget, mapping.Key.ToString("X4"));

                StringAssert.StartsWith(device.ProductName, "SAT MODEL");

                Assert.AreEqual("SAT-SN", device.SerialNumber);
            }
        }

        /// <summary>
        /// Verifies that sat SMART read builds every flavor and caches successful coordinates.
        /// </summary>
        [TestMethod]
        public void SatSmartReadBuildsEveryFlavorAndCachesSuccessfulCoordinates()
        {
            // Act and assert
            foreach (var mapping in GetVendorOpcodes())
            {
                int call            = 0;
                var observedOpcodes = new List<byte>();
                var io              = new StorageProbeTestIoControl();

                io.ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    call++;
                    var packet =
                        MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    observedOpcodes.Add(packet.Spt.Cdb[0]);

                    var page = call == 1
                        ? StorageTestData.CreateSmartDataPage(0xC2, 41)
                        : StorageTestData.CreateThresholdPage(0xC2, 50);

                    Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                };

                var device = CreateDevice(mapping.Key);

                using var handle = new SafeFileHandle(new IntPtr(1), false);

                Assert.IsTrue(ScsiSatProbe.TryPopulateSmartDataFromHandle(device, io, handle), mapping.Key.ToString("X4"));

                Assert.AreEqual(2, call);

                Assert.IsTrue(observedOpcodes.All(value => value == mapping.Value));

                Assert.AreEqual((byte)0xA0, device.ProbePlan.SatSmartTarget);

                Assert.IsTrue(device.ProbePlan.SatSmartFlavor.HasValue);

                Assert.AreEqual((ulong)41, device.SmartAttributes.Single().RawValue      );
                Assert.AreEqual((byte)50 , device.SmartAttributes.Single().ThresholdValue);
            }
        }

        /// <summary>
        /// Verifies the complete SMART ENABLE CDB and its declared length for both ATA targets.
        /// Checks that the subsequent read supplies the attribute data and threshold.
        /// </summary>
        /// <param name="vendorID">The bridge vendor ID used to select the SAT flavor.</param>
        /// <param name="cdbLength">The expected command length in bytes.</param>
        /// <param name="targetIndex">The byte offset of the ATA device register in the CDB.</param>
        /// <param name="expectedCdb">The expected 16-byte command buffer, including padding.</param>
        [TestMethod]
        [DataRow((ushort)0                 , (byte)12,  8, new byte[] { 0xA1, 0x08, 0x0E, 0xD8,    0,    1, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.Asmedia , (byte)12,  8, new byte[] { 0xA1, 0x1C, 0x0E, 0xD8,    0,    1, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.Realtek , (byte)12,  8, new byte[] { 0xA1, 0x06, 0x0E, 0xD8,    0,    1, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.Sunplus , (byte)12, 10, new byte[] { 0xF8,    0, 0x22, 0x10,    1, 0xD8,    1,    0, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.IoData  , (byte)12,  7, new byte[] { 0xE3,    0, 0xD8,    0,    0, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.Logitec , (byte)10,  7, new byte[] { 0xE0,    0, 0xD8,    0,    0, 0x4F, 0xC2, 0xA0, 0xB0, 0x4C,    0,    0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.Prolific, (byte)16, 14, new byte[] { 0xD8, 0x15,    0, 0xD8, 0x06, 0x7B,    0,    0, 0x02,    0,    1,    0, 0x4F, 0xC2, 0xA0, 0xB0 })]
        [DataRow(VendorIDConstants.JMicron , (byte)12, 10, new byte[] { 0xDF, 0x10,    0, 0x02,    0, 0xD8,    1,    1, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0,    0 })]
        [DataRow(VendorIDConstants.Cypress , (byte)16, 11, new byte[] { 0x24, 0x24,    0, 0xBE,    0,    0, 0xD8,    0,    0, 0x4F, 0xC2, 0xA0, 0xB0,    0,    0,    0 })]
        public void SatSmartEnableBuildsEveryFlavorBeforeRetryingReads(ushort vendorID, byte cdbLength, int targetIndex, byte[] expectedCdb)
        {
            // Arrange
            int failedReads          = 0;
            int successfulReads      = 0;
            var enableRequests       = new List<SCSI_PASS_THROUGH>();
            var expectedAlternateCdb = (byte[])expectedCdb.Clone();
            var io                   = new StorageProbeTestIoControl();

            expectedAlternateCdb[targetIndex] = 0xB0;

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                if (packet.Spt.DataTransferLength == 0)
                {
                    enableRequests.Add(packet.Spt);
                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }

                // Supply SMART pages only after the second ATA target has been enabled.
                if (enableRequests.Count < 2)
                {
                    failedReads++;
                    bytesReturned = 0;

                    return false;
                }

                var page = ++successfulReads == 1
                    ? StorageTestData.CreateSmartDataPage(0x05, 4)
                    : StorageTestData.CreateThresholdPage(0x05, 10);

                Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);
                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice(vendorID);

            using var handle = new SafeFileHandle(new IntPtr(1), false);

            // Act
            bool success = ScsiSatProbe.TryPopulateSmartDataFromHandle(device, io, handle);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(5, failedReads);
            Assert.AreEqual(2, enableRequests.Count);
            Assert.AreEqual(2, successfulReads);
            Assert.AreEqual(cdbLength, enableRequests[0].CdbLength);
            Assert.AreEqual(cdbLength, enableRequests[1].CdbLength);
            Assert.AreEqual((byte)2  , enableRequests[0].DataIn);
            Assert.AreEqual((byte)2  , enableRequests[1].DataIn);

            CollectionAssert.AreEqual(expectedCdb         , enableRequests[0].Cdb);
            CollectionAssert.AreEqual(expectedAlternateCdb, enableRequests[1].Cdb);

            Assert.AreEqual((byte)0xB0, device.ProbePlan.SatSmartTarget);
            Assert.AreEqual(4ul     , device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)10, device.SmartAttributes.Single().ThresholdValue);
        }

        /// <summary>
        /// Verifies that a failed ENABLE response skips the SMART read on that target.
        /// Checks that a valid response on the alternate target is accepted.
        /// </summary>
        /// <param name="firstIoctlSucceeded">Whether the first ENABLE transport call reports success.</param>
        /// <param name="firstScsiStatus">The SCSI status of the first ENABLE response.</param>
        /// <param name="firstResponseTruncated">Whether the first response omits part of its header.</param>
        [TestMethod]
        [DataRow(false, (byte)0, false)]
        [DataRow(true , (byte)2, false)]
        [DataRow(true , (byte)0, true )]
        public void SatSmartEnableRetriesTheOtherTargetAfterAnInvalidResponse(
            bool firstIoctlSucceeded, byte firstScsiStatus, bool firstResponseTruncated)
        {
            // Arrange
            var enableTargets = new List<byte>();
            var readTargets   = new List<byte>();
            var io            = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                var target = packet.Spt.Cdb[8];

                if (packet.Spt.DataTransferLength == 0)
                {
                    enableTargets.Add(target);

                    if (enableTargets.Count == 1)
                    {
                        packet.Spt.ScsiStatus = firstScsiStatus;
                        bytesReturned        = StorageTestData.CopyStructure(packet, response);

                        if (firstResponseTruncated)
                        {
                            bytesReturned = packet.Spt.Length - 1;
                        }

                        return firstIoctlSucceeded;
                    }

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }

                if (enableTargets.Count == 0)
                {
                    bytesReturned = 0;

                    return false;
                }

                readTargets.Add(target);

                var page = readTargets.Count == 1
                    ? StorageTestData.CreateSmartDataPage(0x05, 4)
                    : StorageTestData.CreateThresholdPage(0x05, 10);

                Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);
                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            var device = CreateDevice(VendorIDConstants.Asmedia);

            using var handle = new SafeFileHandle(new IntPtr(1), false);

            // Act
            bool success = ScsiSatProbe.TryPopulateSmartDataFromHandle(device, io, handle);

            // Assert
            Assert.IsTrue(success);

            CollectionAssert.AreEqual(new byte[] { 0xA0, 0xB0 }, enableTargets);
            CollectionAssert.AreEqual(new byte[] { 0xB0, 0xB0 }, readTargets);

            Assert.AreEqual((byte)0xB0, device.ProbePlan.SatSmartTarget);
        }

        /// <summary>
        /// Verifies that SAT SMART refresh reuses the cached protocol flavor and target.
        /// </summary>
        [TestMethod]
        public void SatSmartRefreshReusesCachedFlavorAndTargetWithoutThresholdRead()
        {
            // Arrange
            int call = 0;
            var io   = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                call++;
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                byte[] page;

                if (call == 1)
                {
                    page = StorageTestData.CreateSmartDataPage(0x09, 1);
                }
                else if (call == 2)
                {
                    page = StorageTestData.CreateThresholdPage(0x09, 2);
                }
                else
                {
                    page = StorageTestData.CreateSmartDataPage(0x09, 999);
                }

                Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice(VendorIDConstants.JMicron);

            // Assert
            Assert.IsTrue(ScsiSatProbe.TryPopulateSmartData(device, io));
            Assert.IsTrue(ScsiSatProbe.TryRefreshSmartData(device, io));

            Assert.AreEqual(3         , call                                          );
            Assert.AreEqual((ulong)999, device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)2   , device.SmartAttributes.Single().ThresholdValue);
        }

        /// <summary>
        /// Verifies that sat identify falls back across target and generic flavor.
        /// </summary>
        [TestMethod]
        public void SatIdentifyFallsBackAcrossTargetAndGenericFlavor()
        {
            // Arrange
            int call = 0;
            var io   = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                call++;
                if (call < 4)
                {
                    bytesReturned = 0;

                    return false;
                }

                var packet =
                    MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                var identify = StorageTestData.CreateAtaIdentify("FALLBACK", "F1", "FALLBACK MODEL");

                Buffer.BlockCopy(identify, 0, packet.DataBuf, 0, identify.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice(VendorIDConstants.Cypress);

            // Assert
            Assert.IsTrue(ScsiSatProbe.TryPopulateIdentifyData(device, io));

            Assert.AreEqual(4               , call                  );
            Assert.AreEqual(4               , io.OpenDeviceCallCount);
            Assert.AreEqual("FALLBACK MODEL", device.ProductName    );
        }

        /// <summary>
        /// Verifies that sat probe rejects invalid input open failures zero data and invalid handles.
        /// </summary>
        [TestMethod]
        public void SatProbeRejectsInvalidInputOpenFailuresZeroDataAndInvalidHandles()
        {
            // Act
            var device     = CreateDevice(0);
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Assert
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(null, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(device, null));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(new StorageDevice(), failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(device, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(null, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(device, null));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(new StorageDevice(), failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(device, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryRefreshSmartData(device, failedOpen));

            var zeroIo = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = CopyUnchangedAndSucceed,
            };

            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(device, zeroIo));

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyDataFromHandle(device, zeroIo, invalid));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartDataFromHandle(device, zeroIo, invalid));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyDataFromHandle(null, zeroIo, invalid));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartDataFromHandle(null, zeroIo, invalid));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that get vendor opcodes.
        /// </summary>
        /// <returns>The requested vendor opcodes.</returns>
        private static Dictionary<ushort, byte> GetVendorOpcodes()
        {
            return new Dictionary<ushort, byte>
            {
                [0]                          = 0xA1,
                [VendorIDConstants.Asmedia]  = 0xA1,
                [VendorIDConstants.Realtek]  = 0xA1,
                [VendorIDConstants.Sunplus]  = 0xF8,
                [VendorIDConstants.IoData]   = 0xE3,
                [VendorIDConstants.Logitec]  = 0xE0,
                [VendorIDConstants.Prolific] = 0xD8,
                [VendorIDConstants.JMicron]  = 0xDF,
                [VendorIDConstants.Cypress]  = 0x24,
            };
        }

        /// <summary>
        /// Verifies that create device.
        /// </summary>
        /// <param name="vendorID">The vendor ID used by the operation.</param>
        /// <returns>A new device instance.</returns>
        private static StorageDevice CreateDevice(ushort vendorID)
        {
            var device = new StorageDevice
            {
                DevicePath = @"\\.\PhysicalDrive3",
            };

            device.Controller.VendorID = vendorID;

            return device;
        }

        /// <summary>
        /// Verifies that find ATA target.
        /// </summary>
        /// <param name="cdb">The cdb used by the operation.</param>
        /// <returns>The first ATA target byte found, or zero if neither target appears.</returns>
        private static byte FindAtaTarget(byte[] cdb)
        {
            for (int index = 0; index < cdb.Length; index++)
            {
                if (cdb[index] == 0xA0 || cdb[index] == 0xB0)
                {
                    return cdb[index];
                }
            }

            return 0;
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

        #endregion
    }
}
