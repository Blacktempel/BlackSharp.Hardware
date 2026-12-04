// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage USB vendor probe I/O.
    /// </summary>
    [TestClass]
    public sealed class StorageUsbVendorProbeIoTests
    {
        #region Public

        /// <summary>
        /// Verifies that USB vendor SMART reads every flavor.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="opcode">The opcode used by the operation.</param>
        /// <param name="cdbLength">The cdb length used by the operation.</param>
        /// <param name="subcommandIndex">The subcommand index used by the operation.</param>
        /// <param name="targetIndex">The target index used by the operation.</param>
        [TestMethod]
        [DataRow(UsbBridgeFamilyNames.Sunplus, 0xF8, 12, 5, 10)]
        [DataRow(UsbBridgeFamilyNames.IoData, 0xE3, 12, 2, 7)]
        [DataRow(UsbBridgeFamilyNames.Logitec, 0xE0, 10, 2, 7)]
        [DataRow(UsbBridgeFamilyNames.Prolific, 0xD8, 16, 3, 14)]
        [DataRow(UsbBridgeFamilyNames.JMicron, 0xDF, 12, 5, 10)]
        [DataRow(UsbBridgeFamilyNames.Cypress, 0x24, 16, 6, 11)]
        [DataRow(UsbBridgeFamilyNames.Asmedia, 0xA1, 12, 3, 8)]
        public void UsbVendorSmartReadsEveryFlavor(
            string family,
            int opcode,
            int cdbLength,
            int subcommandIndex,
            int targetIndex)
        {
            // Arrange
            var observedSubcommands = new List<byte>();
            var observedTargets     = new List<byte>();

            // Act and assert
            var io = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    Assert.AreEqual((byte)opcode   , packet.Spt.Cdb[0]            );
                    Assert.AreEqual((byte)cdbLength, packet.Spt.CdbLength         );
                    Assert.AreEqual((uint)512      , packet.Spt.DataTransferLength);

                    byte subcommand = packet.Spt.Cdb[subcommandIndex];

                    observedSubcommands.Add(subcommand);
                    observedTargets.Add(packet.Spt.Cdb[targetIndex]);

                    var page = subcommand == 0xD0
                        ? StorageTestData.CreateSmartDataPage(0x05, 123)
                        : StorageTestData.CreateThresholdPage(0x05, 10);

                    Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            var device = CreateUsbDevice(family);

            Assert.IsTrue(UsbVendorScsiSmartProbe.TryPopulateData(device, io));
            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(1         , device.SmartAttributes.Count            );
            Assert.AreEqual((byte)0x05, device.SmartAttributes[0].ID            );
            Assert.AreEqual((byte)10  , device.SmartAttributes[0].ThresholdValue);
            CollectionAssert.AreEqual(new byte[] { 0xD0, 0xD1 }, observedSubcommands);
            CollectionAssert.AreEqual(new byte[] { 0xA0, 0xA0 }, observedTargets    );

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains(family, StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that USB vendor SMART falls back to second target and refresh uses cached threshold.
        /// </summary>
        [TestMethod]
        public void UsbVendorSmartFallsBackToSecondTargetAndRefreshUsesCachedThreshold()
        {
            // Arrange
            var targets = new List<byte>();

            var io = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet  = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                    byte target = packet.Spt.Cdb[10];

                    targets.Add(target);

                    if (target == 0xB0)
                    {
                        Buffer.BlockCopy(StorageTestData.CreateSmartDataPage(0xC2, 45), 0, packet.DataBuf, 0, 512);
                    }

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            // Act
            var device = CreateUsbDevice(UsbBridgeFamilyNames.JMicron);

            device.ProbePlan.CachedSmartThresholds[0xC2] = 33;

            // Assert
            Assert.IsTrue(UsbVendorScsiSmartProbe.TryRefreshSmartData(device, io));

            CollectionAssert.AreEqual(new byte[] { 0xA0, 0xB0 }, targets);
            Assert.AreEqual((byte)33, device.SmartAttributes[0].ThresholdValue);
            Assert.AreEqual(2       , io.ScsiPassThroughCallCount             );
        }

        /// <summary>
        /// Verifies that USB vendor SMART rejects invalid inputs unknown flavor and empty responses.
        /// </summary>
        [TestMethod]
        public void UsbVendorSmartRejectsInvalidInputsUnknownFlavorAndEmptyResponses()
        {
            // Act
            var device = CreateUsbDevice("Unknown");
            var io     = new StorageProbeTestIoControl();

            // Assert
            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(null, io));
            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(device, null));
            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(device, io));

            device.Usb.BridgeFamily = UsbBridgeFamilyNames.Sunplus;
            device.DevicePath       = string.Empty;

            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(device, io));

            device.DevicePath     = "disk";
            io.OpenDeviceSucceeds = false;

            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(device, io));

            io.OpenDeviceSucceeds     = true;
            io.ScsiPassThroughHandler = SucceedWithoutPayload;

            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(device, io));

            io.ScsiPassThroughHandler = FailIo;

            Assert.IsFalse(UsbVendorScsiSmartProbe.TryPopulateData(device, io));
        }

        /// <summary>
        /// Verifies that USB NVMe bridge reads identify and SMART for every pass through mode.
        /// </summary>
        /// <param name="setupMode">The setup mode used by the operation.</param>
        [TestMethod]
        [DataRow(UsbNvmeSetupModeNames.ASMediaPassThrough)]
        [DataRow(UsbNvmeSetupModeNames.RealtekPassThrough)]
        [DataRow(UsbNvmeSetupModeNames.JMicronPassThrough)]
        public void UsbNvmeBridgeReadsIdentifyAndSmartForEveryPassThroughMode(string setupMode)
        {
            // Arrange
            int call = 0;

            // Act and assert
            var io = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    call++;
                    if (setupMode == UsbNvmeSetupModeNames.JMicronPassThrough)
                    {
                        Assert.AreEqual((byte)0xA1, request[36]);

                        if (request[37] == 0x82)
                        {
                            var payload = call <= 2
                                ? CreateNvmeIdentify("USB-SERIAL", "USB NVME MODEL", "F1")
                                : CreateNvmeSmartLog();

                            Buffer.BlockCopy(payload, 0, response, 80, payload.Length);
                        }
                    }
                    else
                    {
                        int command = request[36];

                        Assert.AreEqual(setupMode == UsbNvmeSetupModeNames.ASMediaPassThrough ? 0xE6 : 0xE4, command);

                        bool identify = setupMode == UsbNvmeSetupModeNames.ASMediaPassThrough
                            ? request[37] != 0x02
                            : request[38] == 16;
                        var payload = identify
                            ? CreateNvmeIdentify("USB-SERIAL", "USB NVME MODEL", "F1")
                            : CreateNvmeSmartLog();

                        Buffer.BlockCopy(payload, 0, response, 92, payload.Length);
                    }

                    bytesReturned = response.Length;

                    return true;
                }
            };

            var device = new StorageDevice
            {
                DevicePath = "usb-nvme"
            };

            device.Controller.Service = ControllerServiceNames.SecNvme;
            device.Usb.NvmeSetupMode  = setupMode;

            Assert.IsTrue(UsbNvmeBridgeProbe.TryPopulateData(device, io));

            Assert.AreEqual("USB NVME MODEL"         , device.ProductName  );
            Assert.AreEqual("USB-SERIAL"             , device.SerialNumber );
            Assert.AreEqual(StorageTransportKind.Nvme, device.TransportKind);
            Assert.AreEqual(StorageBusType.Usb       , device.BusType      );

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(2UL                                                          , device.SmartAttributes.Single(attribute => attribute.ID == 0xE4).RawValue);
            Assert.AreEqual(setupMode == UsbNvmeSetupModeNames.JMicronPassThrough ? 4 : 2, call                                                                     );
        }

        /// <summary>
        /// Verifies that the NVMe bridge can be selected by family or vendor. Probing preserves the existing controller kind.
        /// </summary>
        [TestMethod]
        public void UsbNvmeBridgeRecognizesFamilyAndVendorSelectorsAndPreservesKind()
        {
            // Arrange
            var selectors = new[]
            {
                new { Family = UsbBridgeFamilyNames.Asmedia, Vendor = (ushort)0 },
                new { Family = string.Empty, Vendor = VendorIDConstants.Realtek },
                new { Family = UsbBridgeFamilyNames.JMicron, Vendor = (ushort)0 },
            };

            // Act and assert
            foreach (var selector in selectors)
            {
                int offset = selector.Family == UsbBridgeFamilyNames.JMicron ? 80 : 92;
                int call   = 0;

                var io = new StorageProbeTestIoControl
                {
                    ScsiPassThroughHandler = (
                        SafeFileHandle handle,
                        byte[] request,
                        byte[] response,
                        out int bytesReturned) =>
                    {
                        call++;
                        if (offset != 80 || request[37] == 0x82)
                        {
                            var identify = CreateNvmeIdentify("S", "M", "F");

                            Buffer.BlockCopy(identify, 0, response, offset, identify.Length);
                        }

                        bytesReturned = response.Length;

                        return true;
                    }
                };

                var device = new StorageDevice { DevicePath = "usb" };

                device.Controller.Service  = ControllerServiceNames.SecNvme;
                device.Controller.Kind     = "Preserved";
                device.Controller.VendorID = selector.Vendor;
                device.Usb.BridgeFamily    = selector.Family;

                Assert.IsTrue(UsbNvmeBridgeProbe.TryPopulateData(device, io));

                Assert.AreEqual("Preserved", device.Controller.Kind);

                Assert.IsTrue(call >= 2);
            }
        }

        /// <summary>
        /// Verifies that USB NVMe bridge rejects invalid open unknown bridge status and zero payload.
        /// </summary>
        [TestMethod]
        public void UsbNvmeBridgeRejectsInvalidOpenUnknownBridgeStatusAndZeroPayload()
        {
            // Arrange
            var io     = new StorageProbeTestIoControl();
            var device = new StorageDevice { DevicePath = "usb" };

            device.Controller.Service = ControllerServiceNames.SecNvme;

            // Act and assert
            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(null, io));
            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(device, null));
            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(new StorageDevice(), io));

            io.OpenDeviceSucceeds = false;

            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(device, io));

            io.OpenDeviceSucceeds = true;

            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(device, io));

            device.Usb.NvmeSetupMode  = UsbNvmeSetupModeNames.ASMediaPassThrough;
            io.ScsiPassThroughHandler = SucceedWithoutPayload;

            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(device, io));

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                response[2]   = 1;
                bytesReturned = response.Length;

                return true;
            };

            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(device, io));

            io.ScsiPassThroughHandler = FailIo;

            Assert.IsFalse(UsbNvmeBridgeProbe.TryPopulateData(device, io));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create USB device.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <returns>A new USB device instance.</returns>
        private static StorageDevice CreateUsbDevice(string family)
        {
            var device = new StorageDevice { DevicePath = "usb-disk" };

            device.Usb.BridgeFamily = family;

            return device;
        }

        /// <summary>
        /// Verifies that create NVMe identify.
        /// </summary>
        /// <param name="serial">The serial used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <returns>The newly created NVMe identify entries.</returns>
        private static byte[] CreateNvmeIdentify(string serial, string model, string firmware)
        {
            var data = new byte[512];

            WriteAscii(data, 4 , 20, serial  );
            WriteAscii(data, 24, 40, model   );
            WriteAscii(data, 64, 8 , firmware);

            return data;
        }

        /// <summary>
        /// Verifies that create NVMe SMART log.
        /// </summary>
        /// <returns>The newly created NVMe SMART log entries.</returns>
        private static byte[] CreateNvmeSmartLog()
        {
            var data = new byte[512];

            data[1]  = 0x2C;
            data[2]  = 0x01;
            data[3]  = 99;
            data[5]  = 2;
            data[32] = 7;
            data[48] = 8;

            return data;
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
            var bytes = Encoding.ASCII.GetBytes((value ?? string.Empty).PadRight(length));

            Buffer.BlockCopy(bytes, 0, data, offset, length);
        }

        /// <summary>
        /// Verifies a successful response with an empty payload.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SucceedWithoutPayload(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            bytesReturned = response.Length;

            return true;
        }

        /// <summary>
        /// Verifies that fail I/O.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool FailIo(SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned)
        {
            bytesReturned = 0;

            return false;
        }

        #endregion
    }
}
