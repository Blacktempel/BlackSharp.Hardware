// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage USB composite probe.
    /// </summary>
    [TestClass]
    public sealed class StorageUsbCompositeProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that USB mass storage probe combines sat SMART inquiry and capacity.
        /// </summary>
        [TestMethod]
        public void UsbMassStorageProbeCombinesSatSmartInquiryAndCapacity()
        {
            // Arrange
            var io = CreateMassStorageIoControl();

            // Act
            var device = CreateMassStorageDevice();

            // Assert
            Assert.IsTrue(UsbMassStorageProbe.TryPopulateData(device, io));

            Assert.AreEqual("USB SAT DISK", device.ProductName );
            Assert.AreEqual("USB-SERIAL"  , device.SerialNumber);

            Assert.IsTrue(device.SupportsSmart);
            Assert.IsTrue(device.DiskSizeBytes > 0);
            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("SAT identify", StringComparison.Ordinal)));
            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("SAT SMART", StringComparison.Ordinal)));
            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("capacity", StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Verifies that USB mass storage probe falls back to standard ATA identify and SMART.
        /// </summary>
        [TestMethod]
        public void UsbMassStorageProbeFallsBackToStandardAtaIdentifyAndSmart()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet  = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);
                    var command = packet.Apt.CurrentTaskFile.bCommandReg;
                    var feature = packet.Apt.CurrentTaskFile.bFeaturesReg;
                    byte[] data;

                    if (command == 0xEC)
                    {
                        data = CreateAtaIdentify();
                    }
                    else if (feature == 0xD1)
                    {
                        data = CreateThresholdPage();
                    }
                    else
                    {
                        data = CreateSmartDataPage();
                    }

                    Buffer.BlockCopy(data, 0, packet.Buf, 0, data.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            // Act
            var device = CreateMassStorageDevice();

            // Assert
            Assert.IsTrue(UsbMassStorageProbe.TryPopulateData(device, io));

            Assert.AreEqual("USB SAT DISK", device.ProductName);

            Assert.IsTrue(device.SupportsSmart);
            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("ATA identify", StringComparison.Ordinal)));
            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("ATA SMART", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that USB mass storage probe falls back to SCSI inquiry.
        /// </summary>
        [TestMethod]
        public void UsbMassStorageProbeFallsBackToScsiInquiry()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet =
                        MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    if (packet.Spt.Cdb[0] != 0x12 || packet.Spt.Cdb[1] != 0)
                    {
                        bytesReturned = 0;

                        return false;
                    }

                    WriteAscii(packet.DataBuf, 8 , 8 , "INQVEND"     );
                    WriteAscii(packet.DataBuf, 16, 16, "INQUIRY DISK");

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            // Act
            var device = CreateMassStorageDevice();

            // Assert
            Assert.IsTrue(UsbMassStorageProbe.TryPopulateData(device, io));

            Assert.AreEqual("INQUIRY DISK", device.ProductName);
            Assert.AreEqual("INQVEND"     , device.VendorName );

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("SCSI inquiry", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that USB bridge probe runs mass storage composite and inquiry heuristics.
        /// </summary>
        [TestMethod]
        public void UsbBridgeProbeRunsMassStorageCompositeAndInquiryHeuristics()
        {
            // Arrange
            var io = CreateMassStorageIoControl();

            // Act
            var device = CreateMassStorageDevice();

            device.Controller.VendorID = VendorIDConstants.JMicron;

            // Assert
            Assert.IsTrue(UsbBridgeProbe.TryPopulateData(device, io));

            Assert.AreEqual(UsbBridgeFamilyNames.JMicron, device.Usb.BridgeFamily);
            Assert.AreEqual(StorageTransportKind.Usb    , device.TransportKind   );

            Assert.IsTrue(device.SupportsSmart);
            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("bridge family classified", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that USB bridge probe runs NVMe bridge for positive candidate.
        /// </summary>
        [TestMethod]
        public void UsbBridgeProbeRunsNvmeBridgeForPositiveCandidate()
        {
            // Arrange
            int call = 0;

            // Act
            var io = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    call++;
                    var payload = call == 1
                        ? CreateNvmeIdentify()
                        : CreateNvmeSmartLog();

                    Buffer.BlockCopy(payload, 0, response, 92, payload.Length);

                    bytesReturned = response.Length;

                    return true;
                }
            };

            var device = new StorageDevice { DevicePath = "usb-nvme" };

            device.Controller.Service  = ControllerServiceNames.UaspStor;
            device.Controller.VendorID = VendorIDConstants.Asmedia;
            device.Controller.DeviceID = UsbNvmeBridgeProductIDConstants.AsmediaAsm2364;

            // Assert
            Assert.IsTrue(UsbBridgeProbe.TryPopulateData(device, io));

            Assert.AreEqual(StorageTransportKind.Nvme               , device.TransportKind    );
            Assert.AreEqual(StorageBusType.Usb                      , device.BusType          );
            Assert.AreEqual(UsbNvmeSetupModeNames.ASMediaPassThrough, device.Usb.NvmeSetupMode);
            Assert.AreEqual(2                                       , call                    );
        }

        /// <summary>
        /// Verifies that USB bridge probe filters known no SMART profiles and preserves reason.
        /// </summary>
        [TestMethod]
        public void UsbBridgeProbeFiltersKnownNoSmartProfilesAndPreservesReason()
        {
            // Arrange
            var first = new StorageDevice { DisplayName = "Drobo5D array" };

            var second = new StorageDevice { DisplayName = "VirtualDisk device", FilterReason = "Existing" };

            var io = new StorageProbeTestIoControl();

            // Act and assert
            Assert.IsTrue(UsbBridgeProbe.TryPopulateData(first, io));

            Assert.AreEqual("No SMART support on this USB storage path.", first.FilterReason);

            Assert.IsTrue(UsbBridgeProbe.TryPopulateData(second, io));

            Assert.AreEqual("Existing", second.FilterReason);
        }

        /// <summary>
        /// Verifies that USB composite probes reject invalid and unresponsive inputs.
        /// </summary>
        [TestMethod]
        public void UsbCompositeProbesRejectInvalidAndUnresponsiveInputs()
        {
            // Arrange
            var io     = new StorageProbeTestIoControl();
            var device = new StorageDevice();

            // Act and assert
            Assert.IsFalse(UsbBridgeProbe.TryPopulateData(null, io));
            Assert.IsFalse(UsbBridgeProbe.TryPopulateData(device, null));
            Assert.IsFalse(UsbBridgeProbe.TryPopulateData(device, io));
            Assert.IsFalse(UsbMassStorageProbe.TryPopulateData(null, io));
            Assert.IsFalse(UsbMassStorageProbe.TryPopulateData(device, null));
            Assert.IsFalse(UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, io, "test"));
        }

        /// <summary>
        /// Verifies that high point probe rejects invalid inputs and unavailable ports.
        /// </summary>
        [TestMethod]
        public void HighPointProbeRejectsInvalidInputsAndUnavailablePorts()
        {
            // Arrange
            var io = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            var device = new StorageDevice();

            device.Scsi.PortNumber = 127;

            // Act and assert
            Assert.IsFalse(HighPointMiniportProbe.TryPopulate(null, io));
            Assert.IsFalse(HighPointMiniportProbe.TryPopulate(device, null));
            Assert.IsFalse(HighPointMiniportProbe.TryPopulate(device, io));

            if (!PlatformOperatingSystem.IsWindows())
            {
                using (var session = new HighPointMiniportProbe.HighPointMiniportSession(io))
                {
                    Assert.IsFalse(session.TryPopulate(device));
                }
            }

            Assert.AreEqual(128, io.OpenDeviceCallCount);

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("not available", StringComparison.Ordinal)));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create mass storage I/O control.
        /// </summary>
        /// <returns>A new mass storage I/O control instance.</returns>
        private static StorageProbeTestIoControl CreateMassStorageIoControl()
        {
            return new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet  = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                    byte opcode = packet.Spt.Cdb[0];

                    if (opcode == 0x12)
                    {
                        WriteAscii(packet.DataBuf, 8 , 8 , "USBVEND"     );
                        WriteAscii(packet.DataBuf, 16, 16, "USB SAT DISK");
                    }
                    else if (opcode == 0x9E)
                    {
                        packet.DataBuf.WriteUInt64BigEndian(0, 1023);

                        packet.DataBuf.WriteUInt32BigEndian(8, 512);
                    }
                    else if (opcode == 0x25)
                    {
                        packet.DataBuf.WriteUInt32BigEndian(0, 1023);
                        packet.DataBuf.WriteUInt32BigEndian(4, 512 );
                    }
                    else if (packet.Spt.Cdb.Contains((byte)0xEC))
                    {
                        var identify = CreateAtaIdentify();

                        Buffer.BlockCopy(identify, 0, packet.DataBuf, 0, identify.Length);
                    }
                    else
                    {
                        var thresholds = packet.Spt.Cdb.Contains((byte)0xD1);
                        var smart = thresholds
                            ? CreateThresholdPage()
                            : CreateSmartDataPage();

                        Buffer.BlockCopy(smart, 0, packet.DataBuf, 0, smart.Length);
                    }

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };
        }

        /// <summary>
        /// Verifies that create mass storage device.
        /// </summary>
        /// <returns>A new mass storage device instance.</returns>
        private static StorageDevice CreateMassStorageDevice()
        {
            var device = new StorageDevice { DevicePath = "usb-mass" };

            device.TransportKind         = StorageTransportKind.Usb;
            device.BusType               = StorageBusType.Usb;
            device.Usb.IsMassStorageLike = true;
            device.Usb.BridgeFamily      = UsbBridgeFamilyNames.JMicron;
            device.Controller.Service    = ControllerServiceNames.UaspStor;

            return device;
        }

        /// <summary>
        /// Verifies that create ATA identify.
        /// </summary>
        /// <returns>The newly created ATA identify entries.</returns>
        private static byte[] CreateAtaIdentify()
        {
            var data = new byte[512];

            WriteAtaString(data, 10, 10, "USB-SERIAL"  );
            WriteAtaString(data, 23, 4 , "F1"          );
            WriteAtaString(data, 27, 20, "USB SAT DISK");

            return data;
        }

        /// <summary>
        /// Verifies that create SMART data page.
        /// </summary>
        /// <returns>The newly created SMART data page entries.</returns>
        private static byte[] CreateSmartDataPage()
        {
            var data = new byte[512];

            data[2] = 0x09;
            data[5] = 100;
            data[6] = 90;
            data[7] = 5;

            return data;
        }

        /// <summary>
        /// Verifies that create threshold page.
        /// </summary>
        /// <returns>The newly created threshold page entries.</returns>
        private static byte[] CreateThresholdPage()
        {
            var data = new byte[512];

            data[2] = 0x09;
            data[3] = 2;

            return data;
        }

        /// <summary>
        /// Verifies that create NVMe identify.
        /// </summary>
        /// <returns>The newly created NVMe identify entries.</returns>
        private static byte[] CreateNvmeIdentify()
        {
            var data = new byte[512];

            WriteAscii(data, 4 , 20, "NVME-SERIAL");
            WriteAscii(data, 24, 40, "USB NVME"   );
            WriteAscii(data, 64, 8 , "N1"         );

            return data;
        }

        /// <summary>
        /// Verifies that create NVMe SMART log.
        /// </summary>
        /// <returns>The newly created NVMe SMART log entries.</returns>
        private static byte[] CreateNvmeSmartLog()
        {
            var data = new byte[512];

            data[1] = 0x2C;
            data[2] = 0x01;
            data[3] = 100;

            return data;
        }

        /// <summary>
        /// Verifies that write ATA string.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="wordOffset">The word offset used by the operation.</param>
        /// <param name="wordCount">The word count used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteAtaString(byte[] data, int wordOffset, int wordCount, string value)
        {
            var bytes  = Encoding.ASCII.GetBytes(value.PadRight(wordCount * 2));
            int offset = wordOffset * 2;

            for (int index = 0; index < wordCount * 2; index += 2)
            {
                data[offset + index]     = bytes[index + 1];
                data[offset + index + 1] = bytes[index];
            }
        }

        /// <summary>
        /// Verifies that write ascii.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteAscii(byte[] data, int offset, int length, string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value.PadRight(length));

            Buffer.BlockCopy(bytes, 0, data, offset, length);
        }

        #endregion
    }
}
