// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage raid port probe.
    /// </summary>
    [TestClass]
    public sealed class StorageRaidPortProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that raid controller port applies descriptors address and SMART capabilities.
        /// </summary>
        [TestMethod]
        public void RaidControllerPortAppliesDescriptorsAddressAndSmartCapabilities()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                StorageAdapterDescriptorSucceeds = true,
                StorageAdapterDescriptor = new StorageAdapterDescriptorInfo
                {
                    BusType = StorageBusType.RAID,
                },
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceDescriptor = new StorageDeviceDescriptorInfo
                {
                    VendorID        = "RAID-VENDOR",
                    ProductID       = "RAID-DISK",
                    ProductRevision = "1.2",
                    SerialNumber    = "RAID-SERIAL",
                },
                ScsiAddressSucceeds = true,
                ScsiAddress = new ScsiAddressInfo
                {
                    PathID   = 1,
                    TargetID = 2,
                    Lun      = 3,
                },
                SmartVersionSucceeds = true,
                SmartVersion = new SmartVersionInfo
                {
                    Capabilities = 0x1234,
                },
            };

            // Act
            var device = CreatePortDevice(6);

            // Assert
            Assert.IsTrue(RaidControllerPortProbe.TryPopulateData(device, io));

            Assert.AreEqual(@"\\.\SCSI6:"      , io.LastOpenedPath     );
            Assert.AreEqual(StorageBusType.RAID, device.BusType        );
            Assert.AreEqual("RAID Port"        , device.Controller.Kind);
            Assert.AreEqual("RAID-VENDOR"      , device.VendorName     );
            Assert.AreEqual("RAID-DISK"        , device.ProductName    );
            Assert.AreEqual("1.2"              , device.ProductRevision);
            Assert.AreEqual("RAID-SERIAL"      , device.SerialNumber   );
            Assert.AreEqual((byte)1            , device.Scsi.PathID    );
            Assert.AreEqual((byte)2            , device.Scsi.TargetID  );
            Assert.AreEqual((byte)3            , device.Scsi.Lun       );

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(0x1234u      , device.SmartVersionRaw    );
            Assert.AreEqual(@"\\.\SCSI6:", device.AlternateDevicePath);
        }

        /// <summary>
        /// Verifies that a RAID controller port reports an unchanged identity.
        /// </summary>
        [TestMethod]
        public void RaidControllerPort_NoChangesPreserveIdentity()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceDescriptor = new StorageDeviceDescriptorInfo
                {
                    VendorID        = "NEW",
                    ProductID       = "NEW",
                    ProductRevision = "NEW",
                    SerialNumber    = "NEW",
                },
            };

            // Act
            var device = CreatePortDevice(1);

            device.VendorName      = "OLD-VENDOR";
            device.ProductName     = "OLD-PRODUCT";
            device.ProductRevision = "OLD-REV";
            device.SerialNumber    = "OLD-SERIAL";

            using var handle = new SafeFileHandle(new IntPtr(1), false);

            // Assert
            Assert.IsFalse(RaidControllerPortProbe.TryPopulateDataFromHandle(device, io, handle, @"\\.\SCSI1:"));

            Assert.AreEqual("OLD-VENDOR", device.VendorName         );
            Assert.AreEqual(string.Empty, device.AlternateDevicePath);
        }

        /// <summary>
        /// Verifies that raid SCSI port combines inquiry and capacity.
        /// </summary>
        [TestMethod]
        public void RaidScsiPortCombinesInquiryAndCapacity()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = HandleInquiryAndCapacity,
            };

            // Act
            var device = CreatePortDevice(7);

            // Assert
            Assert.IsTrue(RaidScsiPortProbe.TryPopulateData(device, io));

            Assert.AreEqual("RAID SCSI DISK", device.ProductName        );
            Assert.AreEqual((ulong)8192     , device.DiskSizeBytes      );
            Assert.AreEqual(@"\\.\SCSI7:"   , device.AlternateDevicePath);
            Assert.AreEqual("USB"           , device.Controller.Kind    );
        }

        /// <summary>
        /// Verifies that raid SCSI port uses raid kind when only capacity succeeds.
        /// </summary>
        [TestMethod]
        public void RaidScsiPortUsesRaidKindWhenOnlyCapacitySucceeds()
        {
            // Arrange
            var io = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var packet =
                    MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                if (packet.Spt.Cdb[0] != 0x9E)
                {
                    bytesReturned = 0;

                    return false;
                }

                var capacity =
                    MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(request);

                capacity.DataBuf.WriteUInt64BigEndian(0, 7);

                capacity.DataBuf.WriteUInt32BigEndian(8, 512);

                bytesReturned = StorageTestData.CopyStructure(capacity, response);

                return true;
            };

            // Act
            var device = CreatePortDevice(7);

            // Assert
            Assert.IsTrue(RaidScsiPortProbe.TryPopulateData(device, io));

            Assert.AreEqual("RAID SCSI", device.Controller.Kind);
        }

        /// <summary>
        /// Verifies that raid sat port combines identify and SMART.
        /// </summary>
        [TestMethod]
        public void RaidSatPortCombinesIdentifyAndSmart()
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
                byte[] data;

                if (call == 1)
                {
                    data = StorageTestData.CreateAtaIdentify("PORT-SN", "P1", "PORT SATA DISK");
                }
                else if (call == 2)
                {
                    data = StorageTestData.CreateSmartDataPage(0x09, 456);
                }
                else
                {
                    data = StorageTestData.CreateThresholdPage(0x09, 3);
                }

                Buffer.BlockCopy(data, 0, packet.DataBuf, 0, data.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreatePortDevice(4);

            // Assert
            Assert.IsTrue(RaidSatPortProbe.TryPopulateData(device, io));

            Assert.AreEqual("PORT SATA DISK", device.ProductName                      );
            Assert.AreEqual((ulong)456      , device.SmartAttributes.Single().RawValue);
            Assert.AreEqual(@"\\.\SCSI4:"   , device.AlternateDevicePath              );
            Assert.AreEqual("SAT Port"      , device.Controller.Kind                  );
        }

        /// <summary>
        /// Verifies that SCSI miniport port reads identify and SMART pages.
        /// </summary>
        [TestMethod]
        public void ScsiMiniportPortReadsIdentifyAndSmartPages()
        {
            // Arrange
            int call = 0;
            var io   = new StorageProbeTestIoControl();

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                call++;
                byte[] data;

                if (call == 1)
                {
                    data = StorageTestData.CreateAtaIdentify("MINI-SN", "M1", "MINIPORT DISK");
                }
                else if (call == 2)
                {
                    data = StorageTestData.CreateSmartDataPage(0x0C, 88);
                }
                else
                {
                    data = StorageTestData.CreateThresholdPage(0x0C, 1);
                }

                var offset = Marshal.SizeOf<SRB_IO_CONTROL>()
                    + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                Buffer.BlockCopy(data, 0, response, offset, data.Length);

                bytesReturned = response.Length;

                return true;
            };

            // Act
            var device = CreatePortDevice(8);

            device.Scsi.TargetID = 9;

            // Assert
            Assert.IsTrue(ScsiMiniportPortProbe.TryPopulateData(device, io));

            Assert.AreEqual("MINIPORT DISK", device.ProductName                            );
            Assert.AreEqual((ulong)88      , device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)1        , device.SmartAttributes.Single().ThresholdValue);
            Assert.AreEqual("SCSI Miniport", device.Controller.Kind                        );
            Assert.AreEqual(@"\\.\SCSI8:"  , device.AlternateDevicePath                    );
        }

        /// <summary>
        /// Verifies that SCSI miniport port enables SMART after initial read failure.
        /// </summary>
        [TestMethod]
        public void ScsiMiniportPortEnablesSmartAfterInitialReadFailure()
        {
            // Arrange
            int call = 0;
            var io   = new StorageProbeTestIoControl();

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                call++;
                if (call <= 2)
                {
                    bytesReturned = 0;

                    return false;
                }

                if (call == 3)
                {
                    bytesReturned = response.Length;

                    return true;
                }

                var data = call == 4
                    ? StorageTestData.CreateSmartDataPage(0x05, 2)
                    : StorageTestData.CreateThresholdPage(0x05, 10);
                int offset = Marshal.SizeOf<SRB_IO_CONTROL>()
                    + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                Buffer.BlockCopy(data, 0, response, offset, data.Length);

                bytesReturned = response.Length;

                return true;
            };

            // Act
            var device = CreatePortDevice(9);

            // Assert
            Assert.IsTrue(ScsiMiniportPortProbe.TryPopulateData(device, io));

            Assert.AreEqual(5, call);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual((ulong)2, device.SmartAttributes.Single().RawValue);
        }

        /// <summary>
        /// Verifies that composite port probes propagate successful controller metadata.
        /// </summary>
        [TestMethod]
        public void CompositePortProbesPropagateSuccessfulControllerMetadata()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                StorageAdapterDescriptorSucceeds = true,
                StorageAdapterDescriptor = new StorageAdapterDescriptorInfo
                {
                    BusType = StorageBusType.Sas,
                },
            };

            // Act
            var device = CreatePortDevice(3);

            // Assert
            Assert.IsTrue(RaidPortCompositeProbe.TryPopulateData(device, io));

            Assert.AreEqual(StorageBusType.Sas, device.BusType            );
            Assert.AreEqual(@"\\.\SCSI3:"     , device.AlternateDevicePath);

            var master = CreatePortDevice(2);

            Assert.IsTrue(RaidMasterPortCompositeProbe.TryPopulateData(master, io));

            Assert.AreEqual(StorageBusType.Sas, master.BusType);
        }

        /// <summary>
        /// Verifies that raid port composite combines all successful port probe families.
        /// </summary>
        [TestMethod]
        public void RaidPortCompositeCombinesAllSuccessfulPortProbeFamilies()
        {
            // Arrange
            int miniportCall = 0;

            var io = new StorageProbeTestIoControl
            {
                StorageAdapterDescriptorSucceeds = true,
                StorageAdapterDescriptor = new StorageAdapterDescriptorInfo
                {
                    BusType = StorageBusType.RAID,
                },
                ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                    var opcode = packet.Spt.Cdb[0];

                    if (opcode == 0x12 || opcode == 0x9E)
                    {
                        return HandleInquiryAndCapacity(handle, request, response, out bytesReturned);
                    }

                    byte[] data;

                    if (packet.Spt.Cdb.Contains((byte)0xEC))
                    {
                        data = StorageTestData.CreateAtaIdentify("SAT-SN", "S1", "SAT COMPOSITE");
                    }
                    else if (packet.Spt.Cdb.Contains((byte)0xD1))
                    {
                        data = StorageTestData.CreateThresholdPage(0x09, 2);
                    }
                    else
                    {
                        data = StorageTestData.CreateSmartDataPage(0x09, 77);
                    }

                    Buffer.BlockCopy(data, 0, packet.DataBuf, 0, data.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                },
                ScsiMiniportHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    miniportCall++;
                    byte[] data;

                    if (miniportCall == 1)
                    {
                        data = StorageTestData.CreateAtaIdentify("MINI-SN", "M1", "MINIPORT COMPOSITE");
                    }
                    else if (miniportCall == 2)
                    {
                        data = StorageTestData.CreateSmartDataPage(0x0C, 88);
                    }
                    else
                    {
                        data = StorageTestData.CreateThresholdPage(0x0C, 3);
                    }

                    var offset = Marshal.SizeOf<SRB_IO_CONTROL>()
                        + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

                    Buffer.BlockCopy(data, 0, response, offset, data.Length);

                    bytesReturned = response.Length;

                    return true;
                }
            };

            // Act
            var device = CreatePortDevice(10);

            // Assert
            Assert.IsTrue(RaidPortCompositeProbe.TryPopulateData(device, io));

            Assert.AreEqual(StorageBusType.RAID, device.BusType            );
            Assert.AreEqual(@"\\.\SCSI10:"     , device.AlternateDevicePath);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(3, miniportCall);

            Assert.IsTrue(io.ScsiPassThroughCallCount > 3);
        }

        /// <summary>
        /// Verifies that port probes reject missing ports dependencies and invalid handles.
        /// </summary>
        [TestMethod]
        public void PortProbesRejectMissingPortsDependenciesAndInvalidHandles()
        {
            // Arrange
            var noPort     = new StorageDevice();
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Act and assert
            Assert.IsFalse(RaidControllerPortProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(RaidControllerPortProbe.TryPopulateData(noPort, failedOpen));
            Assert.IsFalse(RaidScsiPortProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(RaidScsiPortProbe.TryPopulateData(noPort, failedOpen));
            Assert.IsFalse(RaidSatPortProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(RaidSatPortProbe.TryPopulateData(noPort, failedOpen));
            Assert.IsFalse(RaidPortCompositeProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(RaidPortCompositeProbe.TryPopulateData(noPort, failedOpen));
            Assert.IsFalse(RaidMasterPortCompositeProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(RaidMasterPortCompositeProbe.TryPopulateData(noPort, failedOpen));
            Assert.IsFalse(CsmiPortCompositeProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(CsmiPortCompositeProbe.TryPopulateData(noPort, failedOpen));
            Assert.IsFalse(ScsiMiniportPortProbe.TryPopulateData(null, failedOpen));
            Assert.IsFalse(ScsiMiniportPortProbe.TryPopulateData(noPort, failedOpen));

            var portDevice = CreatePortDevice(1);

            Assert.IsFalse(RaidControllerPortProbe.TryPopulateData(portDevice, failedOpen));
            Assert.IsFalse(RaidScsiPortProbe.TryPopulateData(portDevice, failedOpen));
            Assert.IsFalse(RaidSatPortProbe.TryPopulateData(portDevice, failedOpen));
            Assert.IsFalse(RaidPortCompositeProbe.TryPopulateData(portDevice, failedOpen));
            Assert.IsFalse(RaidMasterPortCompositeProbe.TryPopulateData(portDevice, failedOpen));
            Assert.IsFalse(CsmiPortCompositeProbe.TryPopulateData(portDevice, failedOpen));
            Assert.IsFalse(ScsiMiniportPortProbe.TryPopulateData(portDevice, failedOpen));

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            Assert.IsFalse(RaidControllerPortProbe.TryPopulateDataFromHandle(portDevice, failedOpen, invalid, "x"));
            Assert.IsFalse(RaidScsiPortProbe.TryPopulateDataFromHandle(portDevice, failedOpen, invalid, "x"));
            Assert.IsFalse(RaidSatPortProbe.TryPopulateDataFromHandle(portDevice, failedOpen, invalid, "x"));
            Assert.IsFalse(RaidPortCompositeProbe.TryPopulateDataFromHandle(portDevice, failedOpen, invalid, "x"));
            Assert.IsFalse(CsmiPortCompositeProbe.TryPopulateDataFromHandle(portDevice, failedOpen, invalid, "x"));
            Assert.IsFalse(ScsiMiniportPortProbe.TryPopulateDataFromHandle(portDevice, failedOpen, invalid, "x"));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create port device.
        /// </summary>
        /// <param name="port">The port used by the operation.</param>
        /// <returns>A new port device instance.</returns>
        private static StorageDevice CreatePortDevice(byte port)
        {
            var device = new StorageDevice();

            device.Scsi.PortNumber = port;

            return device;
        }

        /// <summary>
        /// Verifies that handle inquiry and capacity.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HandleInquiryAndCapacity(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            // Validate the request before mutating shared state or invoking device access.
            var packet =
                MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

            if (packet.Spt.Cdb[0] == 0x12)
            {
                if (packet.Spt.Cdb[1] != 0)
                {
                    bytesReturned = 0;

                    return false;
                }

                StorageTestData.WriteFixedAscii(packet.DataBuf, 16, 16, "RAID SCSI DISK");

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            }

            if (packet.Spt.Cdb[0] == 0x9E)
            {
                var capacity =
                    MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(request);

                capacity.DataBuf.WriteUInt64BigEndian(0, 15);

                capacity.DataBuf.WriteUInt32BigEndian(8, 512);

                bytesReturned = StorageTestData.CopyStructure(capacity, response);

                return true;
            }

            bytesReturned = 0;

            return false;
        }

        #endregion
    }
}
