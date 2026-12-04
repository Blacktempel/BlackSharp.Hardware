// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage SMART probe I/O.
    /// </summary>
    [TestClass]
    public sealed class StorageSmartProbeIoTests
    {
        #region Public

        /// <summary>
        /// Verifies that SMART probe caches ATA path and thresholds for refresh.
        /// </summary>
        [TestMethod]
        public void SmartProbeCachesAtaPathAndThresholdsForRefresh()
        {
            // Arrange
            ulong rawValue = 5;
            var io         = new StorageProbeTestIoControl();

            io.AtaPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);
                var feature = packet.Apt.CurrentTaskFile.bFeaturesReg;
                var page = feature == 0xD1
                    ? CreateThresholdPage(0x05, 10)
                    : CreateSmartDataPage(0x05, rawValue);

                Buffer.BlockCopy(page, 0, packet.Buf, 0, page.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(SmartProbe.TryPopulateSmartData(device, io));

            Assert.AreEqual(SmartProbeReadPath.AtaPassThrough, device.ProbePlan.AtaSmartReadPath             );
            Assert.AreEqual((byte)10                         , device.SmartAttributes.Single().ThresholdValue);
            Assert.AreEqual((byte)10                         , device.ProbePlan.CachedSmartThresholds[0x05]  );
            Assert.AreEqual(2                                , io.AtaPassThroughCallCount                    );

            rawValue = 9;

            Assert.IsTrue(SmartProbe.TryRefreshSmartData(device, io));

            Assert.AreEqual((ulong)9, device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)10, device.SmartAttributes.Single().ThresholdValue);
            Assert.AreEqual(3       , io.AtaPassThroughCallCount                    );
        }

        /// <summary>
        /// Verifies that SMART probe falls back to ide pass through.
        /// </summary>
        [TestMethod]
        public void SmartProbeFallsBackToIdePassThrough()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = AlwaysFail,
            };

            io.IdePassThroughHandler = CreateAtaStyleSmartHandler(0xC2, 35, 40);

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(SmartProbe.TryPopulateSmartData(device, io));

            Assert.AreEqual(SmartProbeReadPath.IdePassThrough, device.ProbePlan.AtaSmartReadPath       );
            Assert.AreEqual(1                                , io.AtaPassThroughCallCount              );
            Assert.AreEqual(2                                , io.IdePassThroughCallCount              );
            Assert.AreEqual((ulong)35                        , device.SmartAttributes.Single().RawValue);
        }

        /// <summary>
        /// Verifies that SMART probe falls back to dfp receive drive data.
        /// </summary>
        [TestMethod]
        public void SmartProbeFallsBackToDfpReceiveDriveData()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = AlwaysFail,
                IdePassThroughHandler = AlwaysFail,
            };

            io.SmartReceiveDriveDataHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var input = MarshalExtensions.FromBytes<SENDCMDINPARAMS>(request);
                var page = input.irDriveRegs.bFeaturesReg == 0xD1
                    ? CreateThresholdPage(0x09, 3)
                    : CreateSmartDataPage(0x09, 1234);
                int offset = Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                Buffer.BlockCopy(page, 0, response, offset, page.Length);

                bytesReturned = response.Length;

                return true;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(SmartProbe.TryPopulateSmartData(device, io));

            Assert.AreEqual(SmartProbeReadPath.Dfp, device.ProbePlan.AtaSmartReadPath             );
            Assert.AreEqual(2                     , io.SmartReceiveDriveDataCallCount             );
            Assert.AreEqual((ulong)1234           , device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)3               , device.SmartAttributes.Single().ThresholdValue);
        }

        /// <summary>
        /// Verifies that SMART probe falls back to SCSI miniport.
        /// </summary>
        [TestMethod]
        public void SmartProbeFallsBackToScsiMiniport()
        {
            // Arrange
            int miniportCall = 0;

            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler        = AlwaysFail,
                IdePassThroughHandler        = AlwaysFail,
                SmartReceiveDriveDataHandler = AlwaysFail,
                ScsiAddressSucceeds          = true,
                ScsiAddress                  = new ScsiAddressInfo { TargetID = 7 },
            };

            // Act and assert
            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                miniportCall++;
                var srb = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);

                Assert.AreEqual((uint)2, srb.Timeout);

                var page = miniportCall == 1
                    ? CreateSmartDataPage(0x0C, 77)
                    : CreateThresholdPage(0x0C, 2);
                int offset = Marshal.SizeOf<SRB_IO_CONTROL>()
                    + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                Buffer.BlockCopy(page, 0, response, offset, page.Length);

                bytesReturned = response.Length;

                return true;
            };

            var device = CreateDevice();

            Assert.IsTrue(SmartProbe.TryPopulateSmartData(device, io));

            Assert.AreEqual(SmartProbeReadPath.ScsiMiniport, device.ProbePlan.AtaSmartReadPath       );
            Assert.AreEqual(2                              , io.ScsiMiniportCallCount                );
            Assert.AreEqual((ulong)77                      , device.SmartAttributes.Single().RawValue);
        }

        /// <summary>
        /// Verifies that SMART probe enables SMART then retries read paths.
        /// </summary>
        [TestMethod]
        public void SmartProbeEnablesSmartThenRetriesReadPaths()
        {
            // Arrange
            bool enabled = false;
            var io       = new StorageProbeTestIoControl();

            io.AtaPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);
                var feature = packet.Apt.CurrentTaskFile.bFeaturesReg;

                if (feature == 0xD8)
                {
                    enabled       = true;
                    bytesReturned = response.Length;

                    return true;
                }

                if (!enabled)
                {
                    bytesReturned = 0;

                    return false;
                }

                var page = feature == 0xD1
                    ? CreateThresholdPage(0x05, 5)
                    : CreateSmartDataPage(0x05, 1);

                Buffer.BlockCopy(page, 0, packet.Buf, 0, page.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.IsTrue(SmartProbe.TryPopulateSmartData(device, io));
            Assert.IsTrue(enabled);

            Assert.AreEqual(4, io.AtaPassThroughCallCount       );
            Assert.AreEqual(2, io.IdePassThroughCallCount       );
            Assert.AreEqual(1, io.SmartReceiveDriveDataCallCount);
            Assert.AreEqual(1, io.SmartSendDriveCommandCallCount);
        }

        /// <summary>
        /// Verifies that SMART refresh discovers an unknown path before reading attributes.
        /// </summary>
        [TestMethod]
        public void SmartRefreshWithUnknownPathDiscoversPathWithoutThresholdRead()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = CreateAtaStyleSmartHandler(0xC2, 42, 0),
            };

            // Act
            var device = CreateDevice();

            // Assert
            Assert.AreEqual(SmartProbeReadPath.Unknown, device.ProbePlan.AtaSmartReadPath);

            Assert.IsTrue(SmartProbe.TryRefreshSmartData(device, io));

            Assert.AreEqual(SmartProbeReadPath.AtaPassThrough, device.ProbePlan.AtaSmartReadPath       );
            Assert.AreEqual(1                                , io.AtaPassThroughCallCount              );
            Assert.AreEqual((ulong)42                        , device.SmartAttributes.Single().RawValue);
        }

        /// <summary>
        /// Verifies cached-path preservation after a SMART refresh failure.
        /// </summary>
        [TestMethod]
        public void SmartRefreshDoesNotChangeCachedPathWhenThatPathFails()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = CreateAtaStyleSmartHandler(0x05, 1, 1),
                IdePassThroughHandler = AlwaysFail,
            };

            // Act
            var device = CreateDevice();

            device.ProbePlan.AtaSmartReadPath = SmartProbeReadPath.IdePassThrough;

            // Assert
            Assert.IsFalse(SmartProbe.TryRefreshSmartData(device, io));

            Assert.AreEqual(0                                , io.AtaPassThroughCallCount       );
            Assert.AreEqual(1                                , io.IdePassThroughCallCount       );
            Assert.AreEqual(SmartProbeReadPath.IdePassThrough, device.ProbePlan.AtaSmartReadPath);
        }

        /// <summary>
        /// Verifies that SMART probe rejects empty data invalid input open and read failures.
        /// </summary>
        [TestMethod]
        public void SmartProbeRejectsEmptyDataInvalidInputOpenAndReadFailures()
        {
            // Act
            var emptyIo = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = CreateAtaStyleSmartHandler(0, 0, 0),
            };

            // Assert
            Assert.IsFalse(SmartProbe.TryPopulateSmartData(CreateDevice(), emptyIo));

            var device     = CreateDevice();
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            Assert.IsFalse(SmartProbe.TryPopulateSmartData(null, failedOpen));
            Assert.IsFalse(SmartProbe.TryPopulateSmartData(device, null));
            Assert.IsFalse(SmartProbe.TryPopulateSmartData(new StorageDevice(), failedOpen));
            Assert.IsFalse(SmartProbe.TryPopulateSmartData(device, failedOpen));
            Assert.IsFalse(SmartProbe.TryRefreshSmartData(null, failedOpen));
            Assert.IsFalse(SmartProbe.TryRefreshSmartData(device, null));
            Assert.IsFalse(SmartProbe.TryRefreshSmartData(new StorageDevice(), failedOpen));
            Assert.IsFalse(SmartProbe.TryRefreshSmartData(device, failedOpen));

            var allFail = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler        = AlwaysFail,
                IdePassThroughHandler        = AlwaysFail,
                SmartReceiveDriveDataHandler = AlwaysFail,
                SmartSendDriveCommandHandler = AlwaysFail,
                ScsiAddressSucceeds          = false,
            };

            Assert.IsFalse(SmartProbe.TryPopulateSmartData(device, allFail));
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
                DevicePath = @"\\.\PhysicalDrive6",
            };
        }

        /// <summary>
        /// Verifies that create ATA style SMART handler.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="threshold">The threshold used by the operation.</param>
        /// <returns>A new ATA style SMART handler instance.</returns>
        private static StorageIoBufferHandler CreateAtaStyleSmartHandler(byte id, ulong rawValue, byte threshold)
        {
            return (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);
                var page = packet.Apt.CurrentTaskFile.bFeaturesReg == 0xD1
                    ? CreateThresholdPage(id, threshold)
                    : CreateSmartDataPage(id, rawValue);

                Buffer.BlockCopy(page, 0, packet.Buf, 0, page.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };
        }

        /// <summary>
        /// Verifies that create SMART data page.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The newly created SMART data page entries.</returns>
        private static byte[] CreateSmartDataPage(byte id, ulong rawValue)
        {
            var page = new byte[512];

            if (id == 0)
            {
                return page;
            }

            page[2] = id;
            page[3] = 1;
            page[4] = 0;
            page[5] = 100;
            page[6] = 90;

            ByteArrayExtensions.WriteUInt48LittleEndian(page, 7, rawValue);

            return page;
        }

        /// <summary>
        /// Verifies that create threshold page.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="threshold">The threshold used by the operation.</param>
        /// <returns>The newly created threshold page entries.</returns>
        private static byte[] CreateThresholdPage(byte id, byte threshold)
        {
            var page = new byte[512];

            if (id != 0)
            {
                page[2] = id;
                page[3] = threshold;
            }

            return page;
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
