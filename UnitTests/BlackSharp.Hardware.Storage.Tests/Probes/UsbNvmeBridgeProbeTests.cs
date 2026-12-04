// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of USB NVMe bridge probe.
    /// </summary>
    [TestClass]
    public class UsbNvmeBridgeProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that OWC Express 1M2 is classified as an ASMedia NVMe bridge.
        /// </summary>
        [TestMethod]
        public void OwcExpress1M2IsClassifiedAsAsmediaNvmeBridge()
        {
            // Arrange
            var device = CreateOwcExpress1M2();

            UsbBridgeClassifier.Apply(device);

            // Act
            UsbNvmeSetupModeDetector.Apply(device);

            // Assert
            Assert.AreEqual(UsbBridgeFamilyNames.Asmedia            , device.Usb.BridgeFamily           );
            Assert.AreEqual(UsbMassStorageProtocolNames.Uasp        , device.Usb.MassStorageProtocolName);
            Assert.AreEqual(UsbNvmeSetupModeNames.ASMediaPassThrough, device.Usb.NvmeSetupMode          );

            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(device));
        }

        /// <summary>
        /// Verifies that OWC Express 1M2 uses ASMedia pass-through for NVMe SMART.
        /// </summary>
        [TestMethod]
        public void TryPopulateData_OwcExpress1M2UsesAsmediaPassThroughForNvmeSmart()
        {
            // Arrange
            var device    = CreateOwcExpress1M2();
            var ioControl = new AsmediaNvmeIoControl();

            UsbBridgeClassifier.Apply(device);
            UsbNvmeSetupModeDetector.Apply(device);

            // Act
            var success = UsbNvmeBridgeProbe.TryPopulateData(device, ioControl);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(2, ioControl.ScsiPassThroughCount);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(StorageTransportKind.Nvme, device.TransportKind              );
            Assert.AreEqual(StorageBusType.Usb       , device.BusType                    );
            Assert.AreEqual("Samsung SSD 990 PRO 2TB", device.ProductName                );
            Assert.AreEqual("Samsung SSD 990 PRO 2TB", device.DisplayName                );
            Assert.AreEqual("S7DNNABCDEZYX"          , device.SerialNumber               );
            Assert.AreEqual("4B2QJXD7"               , device.ProductRevision            );
            Assert.AreEqual(29                       , device.SmartAttributes.Count      );
            Assert.AreEqual((ulong)309               , device.SmartAttributes[1].RawValue);

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("ASMediaPassThrough SMART succeeded", StringComparison.Ordinal)));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates an OWC Express 1M2 test device.
        /// </summary>
        /// <returns>A new OWC Express 1M2 test device.</returns>
        private static StorageDevice CreateOwcExpress1M2()
        {
            var device = new StorageDevice();

            device.DevicePath            = @"\\?\scsi#disk&ven_owc&prod_express_1m2#test";
            device.DisplayName           = "OWC Express 1M2 SCSI Disk Device";
            device.VendorName            = "OWC";
            device.ProductName           = "Express 1M2";
            device.Controller.Service    = ControllerServiceNames.UaspStor;
            device.Controller.Class      = ControllerClassNames.ScsiAdapter;
            device.Controller.VendorID   = VendorIDConstants.OtherWorldComputing;
            device.Controller.DeviceID   = UsbNvmeBridgeProductIDConstants.OtherWorldComputingExpress1M2;
            device.Controller.HardwareID = @"USB\VID_1E91&PID_DE79&REV_0100";

            return device;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the asmedia NVMe I/O control implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class AsmediaNvmeIoControl : IStorageIoControl
        {
            #region Properties

            /// <summary>
            /// Gets or sets the SCSI pass through count.
            /// </summary>
            public int ScsiPassThroughCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public SafeFileHandle OpenDevice(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes)
            {
                return new SafeFileHandle(new IntPtr(1), false);
            }

            /// <inheritdoc/>
            public bool SendRawIoControl(SafeFileHandle handle, uint ioControlCode, byte[] inBuffer, byte[] outBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetStorageDeviceDescriptor(SafeFileHandle handle, out StorageDeviceDescriptorInfo descriptor)
            {
                descriptor = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetStorageAdapterDescriptor(SafeFileHandle handle, out StorageAdapterDescriptorInfo descriptor)
            {
                descriptor = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetDriveLayout(SafeFileHandle handle, out byte[] rawLayout)
            {
                rawLayout = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetScsiAddress(SafeFileHandle handle, out ScsiAddressInfo scsiAddress)
            {
                scsiAddress = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetStorageDeviceNumber(SafeFileHandle handle, out StorageDeviceNumberInfo info)
            {
                info = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetDriveGeometryEx(SafeFileHandle handle, out DiskGeometryInfo info)
            {
                info = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetPredictFailure(SafeFileHandle handle, out PredictFailureInfo info)
            {
                info = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetSffDiskDeviceProtocol(SafeFileHandle handle, out StorageProtocolType protocolType)
            {
                protocolType = default;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetSmartVersion(SafeFileHandle handle, out SmartVersionInfo info)
            {
                info = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryScsiPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++ScsiPassThroughCount;
                bytesReturned = responseBuffer.Length;

                Assert.AreEqual((byte)0xE6, requestBuffer[36]);

                if (requestBuffer[37] == 0x06 && requestBuffer[39] == 0x01)
                {
                    WriteAscii(responseBuffer, 92 + 4 , 20, "S7DNNABCDEZYX"          );
                    WriteAscii(responseBuffer, 92 + 24, 40, "Samsung SSD 990 PRO 2TB");
                    WriteAscii(responseBuffer, 92 + 64, 8 , "4B2QJXD7"               );

                    return true;
                }

                if (requestBuffer[37] == 0x02 && requestBuffer[39] == 0x02)
                {
                    Assert.AreEqual((uint)512, BitConverter.ToUInt32(requestBuffer, 12));

                    int dataOffset = 92;

                    responseBuffer.WriteUInt16LittleEndian(dataOffset + 1, 309);

                    responseBuffer[dataOffset + 3] = 100;
                    responseBuffer[dataOffset + 4] = 10;

                    responseBuffer.WriteUInt64LittleEndian(dataOffset + 32 , 1000);
                    responseBuffer.WriteUInt64LittleEndian(dataOffset + 48 , 2000);
                    responseBuffer.WriteUInt64LittleEndian(dataOffset + 112, 482 );
                    responseBuffer.WriteUInt64LittleEndian(dataOffset + 128, 1195);

                    return true;
                }

                return false;
            }

            /// <inheritdoc/>
            public bool TryScsiMiniport(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryAtaPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryIdePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TrySmartReceiveDriveData(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TrySmartSendDriveCommand(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryIntelNvmePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                bytesReturned = 0;

                return false;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that write ascii.
            /// </summary>
            /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <param name="length">The number of bytes or entries to process.</param>
            /// <param name="value">The value to write to the target device or register.</param>
            private static void WriteAscii(byte[] buffer, int offset, int length, string value)
            {
                var encoded = Encoding.ASCII.GetBytes(value.PadRight(length));

                Buffer.BlockCopy(encoded, 0, buffer, offset, length);
            }

            #endregion
        }

        #endregion
    }
}
