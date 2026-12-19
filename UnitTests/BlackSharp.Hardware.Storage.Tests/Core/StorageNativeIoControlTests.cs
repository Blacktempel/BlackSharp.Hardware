// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Linux;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies the behavior of storage native I/O control.
    /// </summary>
    [TestClass]
    public sealed class StorageNativeIoControlTests
    {
        #region Public

        /// <summary>
        /// Verifies that a native kernel SMART error can stop the device probe.
        /// </summary>
        /// <param name="error">The native error reported by the driver backend.</param>
        /// <param name="invalidResponse">Whether the driver rejected the response format.</param>
        /// <param name="expectedStop">Whether the probe should stop.</param>
        [TestMethod]
        [DataRow(1117, false, true)]
        [DataRow(1117, true, false)]
        [DataRow(5, false, false)]
        public void KernelSmartFailureUsesTheActiveProbePolicy(int error, bool invalidResponse, bool expectedStop)
        {
            // Arrange
            if (!PlatformOperatingSystem.IsWindows())
            {
                return;
            }

            var io = new WindowsStorageIoControl();
            using var scope = StorageProbeIoScope.Begin(new StorageDevice(), io);

            var failure = new DriverIoctlFailure(1, error, 0, 0, 0, invalidResponse);

            // Act
            io.RecordKernelSmartFailure(failure);

            // Assert
            Assert.AreEqual(expectedStop, StorageProbeIoScope.ShouldStop(io));
        }

        /// <summary>
        /// Verifies that Windows I/O control returns defaults for invalid handle across all operations.
        /// </summary>
        [TestMethod]
        public void WindowsIoControlReturnsDefaultsForInvalidHandleAcrossAllOperations()
        {
            if (!PlatformOperatingSystem.IsWindows())
            {
                return;
            }

            // Arrange
            var io = new WindowsStorageIoControl();

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            // Act and assert
            Assert.IsFalse(io.TryGetStorageDeviceDescriptor(invalid, out var deviceDescriptor));

            Assert.IsNotNull(deviceDescriptor);

            Assert.IsFalse(io.TryGetStorageAdapterDescriptor(invalid, out var adapterDescriptor));

            Assert.IsNotNull(adapterDescriptor);

            Assert.IsFalse(io.TryGetDriveLayout(invalid, out var layout));

            Assert.IsNull(layout);

            Assert.IsFalse(io.TryGetScsiAddress(invalid, out var address));

            Assert.IsNotNull(address);

            Assert.IsFalse(io.TryGetStorageDeviceNumber(invalid, out var number));

            Assert.IsNotNull(number);

            Assert.IsFalse(io.TryGetDriveGeometryEx(invalid, out var geometry));

            Assert.IsNotNull(geometry);

            Assert.IsFalse(io.TryGetPredictFailure(invalid, out var predict));

            Assert.IsNotNull(predict);

            Assert.IsFalse(io.TryGetSffDiskDeviceProtocol(invalid, out var protocol));

            Assert.AreEqual(StorageProtocolType.Unknown, protocol);

            Assert.IsFalse(io.TryGetSmartVersion(invalid, out var smartVersion));

            Assert.IsNotNull(smartVersion);

            var request  = new byte[16];
            var response = new byte[32];

            Assert.IsFalse(io.TryScsiPassThrough(invalid, request, response, out _));
            Assert.IsFalse(io.TryScsiMiniport(invalid, request, response, out _));
            Assert.IsFalse(io.TryAtaPassThrough(invalid, request, response, out _));
            Assert.IsFalse(io.TryIdePassThrough(invalid, request, response, out _));
            Assert.IsFalse(io.TrySmartReceiveDriveData(invalid, request, response, out _));
            Assert.IsFalse(io.TrySmartSendDriveCommand(invalid, request, response, out _));
            Assert.IsFalse(io.TryIntelNvmePassThrough(invalid, request, response, out _));

            Assert.IsFalse(io.LastIoControlSucceeded);

            Assert.AreEqual(IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH, io.LastIoControlCode);

            Assert.IsFalse(io.LastIoControlWasSevereDeviceError);
        }

        /// <summary>
        /// Verifies that Windows I/O control open severe errors and ansi decoder cover boundary rules.
        /// </summary>
        [TestMethod]
        public void WindowsIoControlOpenSevereErrorsAndAnsiDecoderCoverBoundaryRules()
        {
            if (!PlatformOperatingSystem.IsWindows())
            {
                return;
            }

            // Act and assert
            Assert.IsTrue(WindowsStorageIoControl.IsSevereDeviceIoError(55));
            Assert.IsTrue(WindowsStorageIoControl.IsSevereDeviceIoError(1117));
            Assert.IsTrue(WindowsStorageIoControl.IsSevereDeviceIoError(1167));
            Assert.IsTrue(WindowsStorageIoControl.IsSevereDeviceIoError(1460));

            Assert.IsFalse(WindowsStorageIoControl.IsSevereDeviceIoError(6));

            Assert.AreEqual(string.Empty, WindowsStorageIoControl.ReadAnsiString(new byte[4], 0));
            Assert.AreEqual(string.Empty, WindowsStorageIoControl.ReadAnsiString(new byte[4], 4));
            Assert.AreEqual(
                "ABC",
                WindowsStorageIoControl.ReadAnsiString(
                    new byte[] { 0, (byte)' ', (byte)'A', (byte)'B', (byte)'C', 0, (byte)'X' },
                    1));

            var oldTimeout = WindowsStorageIoControl.OpenDeviceTimeoutMilliseconds;

            try
            {
                WindowsStorageIoControl.OpenDeviceTimeoutMilliseconds = 0;

                var io = new WindowsStorageIoControl();

                using SafeFileHandle handle = io.OpenDevice(
                    @"\\.\BlackSharpStorageMissingDevice",
                    DesiredAccess.None,
                    FileShareMode.All,
                    FileCreationDisposition.OpenExisting,
                    FileFlagsAndAttributes.Normal);

                Assert.IsTrue(handle.IsInvalid);
            }
            finally
            {
                WindowsStorageIoControl.OpenDeviceTimeoutMilliseconds = oldTimeout;
            }
        }

        /// <summary>
        /// Verifies that Linux I/O control invalid handle and unsupported operations return defaults.
        /// </summary>
        [TestMethod]
        public void LinuxIoControlInvalidHandleAndUnsupportedOperationsReturnDefaults()
        {
            // Arrange
            var io = new LinuxStorageIoControl();

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            // Act and assert
            Assert.IsFalse(io.SendRawIoControl(invalid, 0, null, null, out _));
            Assert.IsFalse(io.TryGetStorageDeviceDescriptor(invalid, out _));
            Assert.IsFalse(io.TryGetStorageAdapterDescriptor(invalid, out _));
            Assert.IsFalse(io.TryGetDriveLayout(invalid, out _));
            Assert.IsFalse(io.TryGetScsiAddress(invalid, out _));
            Assert.IsFalse(io.TryGetStorageDeviceNumber(invalid, out _));
            Assert.IsFalse(io.TryGetPredictFailure(invalid, out _));
            Assert.IsFalse(io.TryGetSffDiskDeviceProtocol(invalid, out _));
            Assert.IsFalse(io.TryScsiMiniport(invalid, null, null, out _));
            Assert.IsFalse(io.TryIntelNvmePassThrough(invalid, null, null, out _));
        }

        /// <summary>
        /// Verifies that Linux I/O control pure builders normalize ATA NVMe and block names.
        /// </summary>
        [TestMethod]
        public void LinuxIoControlPureBuildersNormalizeAtaNvmeAndBlockNames()
        {
            // Arrange
            var registers = new IDEREGS
            {
                bFeaturesReg     = 0xD0,
                bSectorCountReg  = 1,
                bSectorNumberReg = 2,
                bCylLowReg       = 0x4F,
                bCylHighReg      = 0xC2,
                bDriveHeadReg    = 0xA0,
                bCommandReg      = 0xB0
            };

            var dataIn  = LinuxStorageIoControl.BuildAtaPassThrough16Cdb(registers, true , false, 512);
            var dataOut = LinuxStorageIoControl.BuildAtaPassThrough16Cdb(registers, false, true , 512);

            // Act
            var noData = LinuxStorageIoControl.BuildAtaPassThrough16Cdb(registers, false, false, 0  );

            // Assert
            Assert.AreEqual((byte)0x85, dataIn[0] );
            Assert.AreEqual((byte)0x0E, dataIn[2] );
            Assert.AreEqual((byte)10  , dataOut[1]);
            Assert.AreEqual((byte)6   , noData[1] );
            Assert.AreEqual((byte)0xB0, dataIn[14]);

            Assert.AreEqual(1U, LinuxStorageIoControl.NormalizeNvmeNamespaceID(0U)           );
            Assert.AreEqual(1U, LinuxStorageIoControl.NormalizeNvmeNamespaceID(uint.MaxValue));
            Assert.AreEqual(7U, LinuxStorageIoControl.NormalizeNvmeNamespaceID(7U)           );

            Assert.AreEqual("nvme0n1"   , LinuxStorageIoControl.TrimPartitionSuffix("nvme0n1p2")  );
            Assert.AreEqual("sda"       , LinuxStorageIoControl.TrimPartitionSuffix("sda12")      );
            Assert.AreEqual("disk"      , LinuxStorageIoControl.TrimPartitionSuffix("disk")       );
            Assert.AreEqual(string.Empty, LinuxStorageIoControl.TrimPartitionSuffix(string.Empty) );
            Assert.AreEqual("sda"       , LinuxStorageIoControl.GetBlockNameFromPath("/dev/sda")  );
            Assert.AreEqual(string.Empty, LinuxStorageIoControl.GetBlockNameFromPath(string.Empty));
            Assert.AreEqual(string.Empty, LinuxStorageIoControl.GetSysBlockDirectory(string.Empty));

            Assert.IsTrue(LinuxStorageIoControl.GetSysBlockDirectory("sda") .EndsWith("sda", StringComparison.Ordinal));
            Assert.IsTrue(LinuxStorageIoControl.GetSysBlockDeviceDirectory("sda")
                .EndsWith("device", StringComparison.Ordinal));

            Assert.AreEqual(StorageBusType.Nvme   , LinuxStorageIoControl.DetectBusType("nvme0n1", "missing")   );
            Assert.AreEqual(StorageBusType.Mmc    , LinuxStorageIoControl.DetectBusType("mmcblk0", "missing")   );
            Assert.AreEqual(StorageBusType.Scsi   , LinuxStorageIoControl.DetectBusType("sda", "missing")       );
            Assert.AreEqual(StorageBusType.Unknown, LinuxStorageIoControl.DetectBusType("vda", "missing")       );
            Assert.AreEqual(string.Empty          , LinuxStorageIoControl.ReadSysfsString(string.Empty, "model"));
            Assert.AreEqual(string.Empty          , LinuxPathUtilities.ResolveRealPath(string.Empty)            );
            Assert.AreEqual(string.Empty          , LinuxPathUtilities.ResolveLink(string.Empty)                );
        }

        #endregion
    }
}
