// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Monitoring;
using Microsoft.Win32.SafeHandles;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Monitoring
{
    /// <summary>
    /// Verifies the Windows disk performance reader with simulated I/O control responses.
    /// </summary>
    [TestClass]
    public sealed class WindowsStorageTransferCounterReaderTests
    {
        #region Fields

        /// <summary>
        /// Defines the native response size, including trailing padding.
        /// </summary>
        private const int ResponseSize = 88;

        /// <summary>
        /// Defines the offset of the written-byte counter in the native response.
        /// </summary>
        private const int BytesWrittenOffset = 8;

        /// <summary>
        /// Defines the offset of the disk number in the native response.
        /// </summary>
        private const int DeviceNumberOffset = 64;

        /// <summary>
        /// Identifies a simulated physical disk.
        /// </summary>
        private const string PhysicalDrivePath = @"\\.\PhysicalDrive3";

        /// <summary>
        /// Identifies a simulated plug-and-play disk interface.
        /// </summary>
        private const string DiskInterfacePath = @"\\?\scsi#disk&ven_example&prod_drive#instance#{53f56307-b6bf-11d0-94f2-00a0c91efb8b}";

        /// <summary>
        /// Identifies a simulated SCSI controller port.
        /// </summary>
        private const string ScsiPortPath = @"\\.\SCSI1:";

        #endregion

        #region Public

        /// <summary>
        /// Verifies the Windows response structure's size and the fields used for transfer telemetry.
        /// </summary>
        [TestMethod]
        public void DiskPerformanceLayoutMatchesTheNativeResponse()
        {
            // Arrange
            var responseType = typeof(DISK_PERFORMANCE);

            // Act
            var size               = Marshal.SizeOf(responseType);
            var bytesReadOffset    = Marshal.OffsetOf(responseType, nameof(DISK_PERFORMANCE.BytesRead)).ToInt32();
            var bytesWrittenOffset = Marshal.OffsetOf(responseType, nameof(DISK_PERFORMANCE.BytesWritten)).ToInt32();
            var deviceNumberOffset = Marshal.OffsetOf(responseType, nameof(DISK_PERFORMANCE.StorageDeviceNumber)).ToInt32();

            // Assert
            Assert.AreEqual(ResponseSize, size);
            Assert.AreEqual(0, bytesReadOffset);
            Assert.AreEqual(BytesWrittenOffset, bytesWrittenOffset);
            Assert.AreEqual(DeviceNumberOffset, deviceNumberOffset);
        }

        /// <summary>
        /// Verifies that the reader queries a whole-disk path, decodes 64-bit counters and disposes the handle.
        /// </summary>
        /// <param name="devicePath">The device's primary path.</param>
        /// <param name="alternatePath">The device's alternate path.</param>
        /// <param name="expectedPath">The disk path that the reader opens.</param>
        [TestMethod]
        [DataRow(PhysicalDrivePath, null, PhysicalDrivePath)]
        [DataRow(ScsiPortPath, DiskInterfacePath, DiskInterfacePath)]
        [DataRow(DiskInterfacePath, ScsiPortPath, DiskInterfacePath)]
        public void TryReadReturnsCountersFromTheDiscoveredDisk(string devicePath, string alternatePath, string expectedPath)
        {
            // Arrange
            const long readBytes    = 9_000_000_001;
            const long writtenBytes = 8_000_000_002;

            using var handle = new SafeFileHandle(new IntPtr(1), false);
            var device       = new StorageDevice { DevicePath = devicePath, AlternateDevicePath = alternatePath, StorageDeviceNumber = 3 };

            var ioControl = new StorageProbeTestIoControl
            {
                OpenDeviceHandler   = _ => handle,
                RawIoControlHandler = (SafeFileHandle _, byte[] input, byte[] output, out int returned) =>
                {
                    Assert.IsNull(input);
                    WritePerformanceResponse(output, readBytes, writtenBytes, 3);
                    returned = ResponseSize;

                    return true;
                },
            };

            var reader = new WindowsStorageTransferCounterReader(ioControl);

            // Act
            var success = reader.TryRead(device, out var counters);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(expectedPath, ioControl.LastOpenedPath);
            Assert.AreEqual(IoControlCodes.IOCTL_DISK_PERFORMANCE, ioControl.LastRawIoControlCode);
            Assert.AreEqual((ulong)readBytes, counters.BytesRead);
            Assert.AreEqual((ulong)writtenBytes, counters.BytesWritten);

            Assert.IsTrue(handle.IsClosed);
        }

        /// <summary>
        /// Verifies that paths that do not identify the matching disk are skipped.
        /// </summary>
        /// <param name="devicePath">The path to reject.</param>
        [TestMethod]
        [DataRow(null)]
        [DataRow(ScsiPortPath)]
        [DataRow(@"\\?\storage#volume#instance#{53f5630d-b6bf-11d0-94f2-00a0c91efb8b}")]
        [DataRow(@"\\.\C:")]
        [DataRow(@"\\.\PhysicalDrive4")]
        [DataRow(@"\\.\PhysicalDrive3\partition")]
        public void TryReadDoesNotOpenUnmatchedDisksAndNonDiskPaths(string devicePath)
        {
            // Arrange
            var device    = new StorageDevice { DevicePath = devicePath, AlternateDevicePath = ScsiPortPath, StorageDeviceNumber = 3 };
            var ioControl = new StorageProbeTestIoControl();
            var reader    = new WindowsStorageTransferCounterReader(ioControl);

            // Act
            var success = reader.TryRead(device, out _);

            // Assert
            Assert.IsFalse(success);
            Assert.AreEqual(0, ioControl.OpenDeviceCallCount);
        }

        /// <summary>
        /// Verifies that the reader skips the query when the disk cannot be opened.
        /// </summary>
        [TestMethod]
        public void TryReadSkipsTheQueryAfterAnOpenFailure()
        {
            // Arrange
            var device    = new StorageDevice { DevicePath = PhysicalDrivePath };
            var ioControl = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var reader    = new WindowsStorageTransferCounterReader(ioControl);

            // Act
            var success = reader.TryRead(device, out _);

            // Assert
            Assert.IsFalse(success);
            Assert.AreEqual(1, ioControl.OpenDeviceCallCount);
            Assert.AreEqual(0u, ioControl.LastRawIoControlCode);
        }

        /// <summary>
        /// Verifies that failed queries and invalid disk performance responses yield no sample.
        /// </summary>
        /// <param name="querySucceeds">Whether the simulated query succeeds.</param>
        /// <param name="responseLength">The simulated number of bytes returned by the query.</param>
        /// <param name="readBytes">The reported number of bytes read.</param>
        /// <param name="writtenBytes">The reported number of bytes written.</param>
        /// <param name="diskNumber">The reported disk number.</param>
        [TestMethod]
        [DataRow(false, ResponseSize, 1L, 2L, 3u)]
        [DataRow(true, ResponseSize - 1, 1L, 2L, 3u)]
        [DataRow(true, ResponseSize, -1L, 2L, 3u)]
        [DataRow(true, ResponseSize, 1L, -2L, 3u)]
        [DataRow(true, ResponseSize, 1L, 2L, 4u)]
        public void TryReadRejectsUnavailableOrInvalidCounters(bool querySucceeds, int responseLength, long readBytes, long writtenBytes, uint diskNumber)
        {
            // Arrange
            var device = new StorageDevice { DevicePath = PhysicalDrivePath };

            var ioControl = new StorageProbeTestIoControl
            {
                RawIoControlHandler = (SafeFileHandle _, byte[] _, byte[] output, out int returned) =>
                {
                    WritePerformanceResponse(output, readBytes, writtenBytes, diskNumber);
                    returned = responseLength;

                    return querySucceeds;
                },
            };

            var reader = new WindowsStorageTransferCounterReader(ioControl);

            // Act
            var success = reader.TryRead(device, out var counters);

            // Assert
            Assert.IsFalse(success);
            Assert.AreEqual(0UL, counters.BytesRead);
            Assert.AreEqual(0UL, counters.BytesWritten);
        }

        #endregion

        #region Private

        /// <summary>
        /// Writes the transfer counters and device number into a simulated native response.
        /// </summary>
        /// <param name="output">The response buffer.</param>
        /// <param name="readBytes">The byte count to write in the read counter field.</param>
        /// <param name="writtenBytes">The byte count to write in the write counter field.</param>
        /// <param name="diskNumber">The device number to write.</param>
        private static void WritePerformanceResponse(byte[] output, long readBytes, long writtenBytes, uint diskNumber)
        {
            BinaryPrimitives.WriteInt64LittleEndian(output, readBytes);
            BinaryPrimitives.WriteInt64LittleEndian(output.AsSpan(BytesWrittenOffset), writtenBytes);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(DeviceNumberOffset), diskNumber);
        }

        #endregion
    }
}
