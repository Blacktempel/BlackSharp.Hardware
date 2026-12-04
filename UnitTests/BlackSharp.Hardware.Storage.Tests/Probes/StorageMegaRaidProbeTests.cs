// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage mega raid probe.
    /// </summary>
    [TestClass]
    public sealed class StorageMegaRaidProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that mega raid populate reads identify and SMART pages.
        /// </summary>
        [TestMethod]
        public void MegaRaidPopulateReadsIdentifyAndSmartPages()
        {
            // Arrange
            var cdbCommands = new List<byte>();

            // Act and assert
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet = MarshalExtensions.FromBytes<MEGARAID_PASS_THROUGH_IOCTL>(request);

                    Assert.AreEqual((byte)7 , packet.Mpt.TargetID );
                    Assert.AreEqual((byte)12, packet.Mpt.CdbLength);

                    cdbCommands.Add(packet.Mpt.Cdb[9]);

                    packet.Mpt.CmdStatus          = 0;
                    packet.Mpt.DataTransferLength = 512;

                    byte[] data;

                    if (packet.Mpt.Cdb[9] == 0xEC)
                    {
                        data = StorageTestData.CreateAtaIdentify("MEGA-SERIAL", "MF1", "MEGARAID DISK");
                    }
                    else if (packet.Mpt.Cdb[3] == 0xD0)
                    {
                        data = StorageTestData.CreateSmartDataPage(0x09, 222);
                    }
                    else
                    {
                        data = StorageTestData.CreateThresholdPage(0x09, 4);
                    }

                    Buffer.BlockCopy(data, 0, packet.DataBuf, 0, data.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            var device = new StorageDevice();

            device.Scsi.PortNumber = 3;
            device.Scsi.TargetID   = 7;

            Assert.IsTrue(MegaRaidMiniportProbe.TryPopulate(device, io));

            Assert.AreEqual("MEGARAID DISK"                 , device.ProductName      );
            Assert.AreEqual("MEGA-SERIAL"                   , device.SerialNumber     );
            Assert.AreEqual(StorageTransportKind.Raid       , device.TransportKind    );
            Assert.AreEqual(StorageBusType.RAID             , device.BusType          );
            Assert.AreEqual(StorageControllerFamily.MegaRaid, device.Controller.Family);
            Assert.AreEqual(ControllerKindNames.MegaRaid    , device.Controller.Kind  );
            Assert.AreEqual(ControllerClassNames.ScsiAdapter, device.Controller.Class );

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual((byte)4, device.SmartAttributes.Single().ThresholdValue);
            CollectionAssert.AreEqual(new byte[] { 0xEC, 0xB0, 0xB0 }, cdbCommands);

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("target = 7", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that mega raid read identify falls back to second signature and normalizes transfer length.
        /// </summary>
        [TestMethod]
        public void MegaRaidReadIdentify_FallsBackAndNormalizesLength()
        {
            // Arrange
            var signatures = new List<string>();

            // Act
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet    = MarshalExtensions.FromBytes<MEGARAID_PASS_THROUGH_IOCTL>(request);
                    var signature = Encoding.ASCII.GetString(packet.SrbIoCtrl.Signature).TrimEnd('\0');

                    signatures.Add(signature);

                    if (signature == "LSILOGIC")
                    {
                        bytesReturned = 0;

                        return false;
                    }

                    packet.Mpt.CmdStatus          = 0;
                    packet.Mpt.DataTransferLength = uint.MaxValue;
                    packet.DataBuf[0]             = 0x5A;
                    bytesReturned                 = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            // Assert
            Assert.IsTrue(MegaRaidMiniportProbe.TryReadAtaIdentify(io, 5, 9, out var identify));

            Assert.AreEqual(512       , identify.Length);
            Assert.AreEqual((byte)0x5A, identify[0]    );
            CollectionAssert.AreEqual(new[] { "LSILOGIC", "MEGARAID" }, signatures);
        }

        /// <summary>
        /// Verifies that mega raid physical drive list resizes filters and maps addresses.
        /// </summary>
        [TestMethod]
        public void MegaRaidPhysicalDriveListResizesFiltersAndMapsAddresses()
        {
            // Arrange
            int call = 0;

            // Act and assert
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    call++;
                    var packet = MarshalExtensions.FromBytes<MEGARAID_DCOMD_IOCTL>(request);

                    Assert.AreEqual((byte)0x05 , packet.Mpt.Cmd   );
                    Assert.AreEqual(0x02010000U, packet.Mpt.Opcode);

                    packet.Mpt.CmdStatus = 0;

                    if (call == 1)
                    {
                        Assert.AreEqual(1024U, packet.Mpt.DataTransferLength);

                        WritePhysicalDriveHeader(packet.DataBuf, 2048, 0);
                    }
                    else
                    {
                        Assert.AreEqual(2048U, packet.Mpt.DataTransferLength);

                        WritePhysicalDriveHeader(packet.DataBuf, 56, 2);

                        WritePhysicalDriveAddress(packet.DataBuf, 8 , 11, 22, 3, 4, 0, 5 , 6 , 7 );
                        WritePhysicalDriveAddress(packet.DataBuf, 32, 12, 23, 8, 9, 1, 10, 11, 12);
                    }

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            Assert.IsTrue(MegaRaidMiniportProbe.TryGetPhysicalDriveList(io, 4, out var addresses));

            Assert.AreEqual(2         , call                          );
            Assert.AreEqual(1         , addresses.Count               );
            Assert.AreEqual((ushort)11, addresses[0].DeviceID         );
            Assert.AreEqual((ushort)22, addresses[0].EnclosureDeviceID);
            Assert.AreEqual((byte)3   , addresses[0].EnclosureIndex   );
            Assert.AreEqual((byte)4   , addresses[0].Slot             );
            Assert.AreEqual((byte)5   , addresses[0].ConnectPortBitmap);
            Assert.AreEqual(6UL       , addresses[0].SasAddress0      );
            Assert.AreEqual(7UL       , addresses[0].SasAddress1      );
        }

        /// <summary>
        /// Verifies that mega raid populate resolves SCSI address from device handle.
        /// </summary>
        [TestMethod]
        public void MegaRaidPopulateResolvesScsiAddressFromDeviceHandle()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                ScsiAddressSucceeds = true,
                ScsiAddress = new ScsiAddressInfo
                {
                    PortNumber = 8,
                    PathID     = 2,
                    TargetID   = 6,
                    Lun        = 1
                },
                ScsiMiniportHandler = PopulateIdentifyOnly
            };

            var device = new StorageDevice { DevicePath = "physical" };

            // Act and assert
            Assert.IsTrue(MegaRaidMiniportProbe.TryPopulate(device, io));

            Assert.AreEqual((byte)8, device.Scsi.PortNumber);
            Assert.AreEqual((byte)2, device.Scsi.PathID    );
            Assert.AreEqual((byte)6, device.Scsi.TargetID  );
            Assert.AreEqual((byte)1, device.Scsi.Lun       );

            Assert.IsFalse(device.SupportsSmart);
        }

        /// <summary>
        /// Verifies that mega raid populate resolves single physical drive from port.
        /// </summary>
        [TestMethod]
        public void MegaRaidPopulateResolvesSinglePhysicalDriveFromPort()
        {
            // Arrange
            int dcmdCalls = 0;

            // Act
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    byte command = request[28];

                    if (command == 0x05)
                    {
                        dcmdCalls++;
                        var packet = MarshalExtensions.FromBytes<MEGARAID_DCOMD_IOCTL>(request);

                        packet.Mpt.CmdStatus = 0;

                        WritePhysicalDriveHeader(packet.DataBuf, 32, 1);

                        WritePhysicalDriveAddress(packet.DataBuf, 8, 19, 0, 0, 0, 0, 0, 0, 0);

                        bytesReturned = StorageTestData.CopyStructure(packet, response);

                        return true;
                    }

                    return PopulateIdentifyOnly(handle, request, response, out bytesReturned);
                }
            };

            var device = new StorageDevice();

            device.Scsi.PortNumber = 1;

            // Assert
            Assert.IsTrue(MegaRaidMiniportProbe.TryPopulate(device, io));

            Assert.AreEqual((byte)19, device.Scsi.TargetID);
            Assert.AreEqual(1       , dcmdCalls           );
        }

        /// <summary>
        /// Verifies that mega raid rejects invalid inputs handles responses and ambiguous resolution.
        /// </summary>
        [TestMethod]
        public void MegaRaidRejectsInvalidInputsHandlesResponsesAndAmbiguousResolution()
        {
            // Arrange
            var io     = new StorageProbeTestIoControl();
            var device = new StorageDevice();

            // Act and assert
            Assert.IsFalse(MegaRaidMiniportProbe.TryPopulate(null, io));
            Assert.IsFalse(MegaRaidMiniportProbe.TryPopulate(device, null));
            Assert.IsFalse(MegaRaidMiniportProbe.TryPopulate(device, io));
            Assert.IsFalse(MegaRaidMiniportProbe.TryGetPhysicalDriveList(null, 0, out _));
            Assert.IsFalse(MegaRaidMiniportProbe.TryReadAtaIdentify(null, 0, 0, out _));

            io.OpenDeviceSucceeds = false;

            Assert.IsFalse(MegaRaidMiniportProbe.TryGetPhysicalDriveList(io, 0, out _));
            Assert.IsFalse(MegaRaidMiniportProbe.TryReadAtaIdentify(io, 0, 0, out _));

            io.OpenDeviceSucceeds  = true;
            io.ScsiMiniportHandler = FailIo;

            Assert.IsFalse(MegaRaidMiniportProbe.TryReadAtaIdentify(io, 0, 0, out _));

            io.ScsiMiniportHandler = SucceedWithShortResponse;

            Assert.IsFalse(MegaRaidMiniportProbe.TryReadAtaIdentify(io, 0, 0, out _));

            io.ScsiMiniportHandler = SucceedWithErrorStatus;

            Assert.IsFalse(MegaRaidMiniportProbe.TryReadAtaIdentify(io, 0, 0, out _));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that populate identify only.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool PopulateIdentifyOnly(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            var packet = MarshalExtensions.FromBytes<MEGARAID_PASS_THROUGH_IOCTL>(request);

            if (packet.Mpt.Cdb[9] != 0xEC)
            {
                bytesReturned = 0;

                return false;
            }

            packet.Mpt.CmdStatus          = 0;
            packet.Mpt.DataTransferLength = 512;

            var identify = StorageTestData.CreateAtaIdentify("SERIAL", "F1", "MEGA DISK");

            Buffer.BlockCopy(identify, 0, packet.DataBuf, 0, identify.Length);

            bytesReturned = StorageTestData.CopyStructure(packet, response);

            return true;
        }

        /// <summary>
        /// Verifies that succeed with short response.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SucceedWithShortResponse(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            bytesReturned = 1;

            return true;
        }

        /// <summary>
        /// Verifies that succeed with error status.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SucceedWithErrorStatus(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            var packet = MarshalExtensions.FromBytes<MEGARAID_PASS_THROUGH_IOCTL>(request);

            packet.Mpt.CmdStatus = 1;
            bytesReturned        = StorageTestData.CopyStructure(packet, response);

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

        /// <summary>
        /// Verifies that write physical drive header.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="size">The size used by the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        private static void WritePhysicalDriveHeader(byte[] data, uint size, uint count)
        {
            BitConverter.GetBytes(size).CopyTo(data, 0);
            BitConverter.GetBytes(count).CopyTo(data, 4);
        }

        /// <summary>
        /// Verifies that write physical drive address.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="deviceID">The device ID involved in the operation.</param>
        /// <param name="enclosureID">The enclosure ID used by the operation.</param>
        /// <param name="enclosureIndex">The enclosure index used by the operation.</param>
        /// <param name="slot">The slot used by the operation.</param>
        /// <param name="scsiType">The SCSI type used by the operation.</param>
        /// <param name="portBitmap">The port bitmap used by the operation.</param>
        /// <param name="sas0">The SAS 0 used by the operation.</param>
        /// <param name="sas1">The SAS 1 used by the operation.</param>
        private static void WritePhysicalDriveAddress(
            byte[] data,
            int offset,
            ushort deviceID,
            ushort enclosureID,
            byte enclosureIndex,
            byte slot,
            byte scsiType,
            byte portBitmap,
            ulong sas0,
            ulong sas1)
        {
            var address = new MEGARAID_PHYSICAL_DRIVE_ADDRESS
            {
                DeviceID          = deviceID,
                EnclDeviceID      = enclosureID,
                EnclIndex         = enclosureIndex,
                SlotNumber        = slot,
                ScsiDevType       = scsiType,
                ConnectPortBitmap = portBitmap,
                SasAddr           = new[] { sas0, sas1 }
            };

            var bytes = MarshalExtensions.GetBytes(address);

            Buffer.BlockCopy(bytes, 0, data, offset, bytes.Length);
        }

        #endregion
    }
}
