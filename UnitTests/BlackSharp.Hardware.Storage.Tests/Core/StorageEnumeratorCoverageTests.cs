// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies the behavior of storage enumerator coverage.
    /// </summary>
    [TestClass]
    public sealed class StorageEnumeratorCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that Intel rst enumerator synthesizes ATA members and associates aggregate.
        /// </summary>
        [TestMethod]
        public void IntelRstEnumeratorSynthesizesAtaMembersAndAssociatesAggregate()
        {
            // Arrange
            var aggregate = CreateIntelAggregate("Intel RAID Volume");

            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = HandleTwoCsmiMembers
            };

            // Act
            IntelRstSataMemberEnumerator.Enumerate(
                new List<StorageDevice> { aggregate },
                io,
                out var detected);

            // Assert
            Assert.AreEqual(1, detected.Count);

            Assert.AreSame(aggregate, detected[0].AggregateVolume);

            Assert.AreEqual(2, detected[0].Volumes.Count);

            CollectionAssert.AreEquivalent(
                new byte?[] { 3, 4 },
                detected[0].Volumes.Select(device => device.Scsi.TargetID).ToArray());

            Assert.IsTrue(detected[0].Volumes.All(device => device.ProductName == "SYNTHETIC SATA"));
            Assert.IsTrue(detected[0].Volumes.All(device => device.TransportKind == StorageTransportKind.Raid));
            Assert.IsTrue(aggregate.ProbeTrace.Any(entry => entry.Contains("associated 2", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that Intel rst enumerator skips existing visible member and failed controller open.
        /// </summary>
        [TestMethod]
        public void IntelRstEnumeratorSkipsExistingVisibleMemberAndFailedControllerOpen()
        {
            // Arrange
            var aggregate = CreateIntelAggregate("Intel RAID Array");

            var existing = new StorageDevice
            {
                SerialNumber  = "SYNTH-SERIAL",
                ProbeStrategy = ProbeStrategy.GenericStorageProbe
            };

            existing.Scsi.PortNumber = 2;
            existing.Scsi.TargetID   = 3;

            // Act
            IntelRstSataMemberEnumerator.Enumerate(
                new List<StorageDevice> { aggregate, existing },
                new StorageProbeTestIoControl { ScsiMiniportHandler = HandleTwoCsmiMembers },
                out var detected);

            // Assert
            Assert.AreEqual(1, detected.Count           );
            Assert.AreEqual(1, detected[0].Volumes.Count);

            IntelRstSataMemberEnumerator.Enumerate(
                new List<StorageDevice> { aggregate },
                new StorageProbeTestIoControl { OpenDeviceSucceeds = false },
                out detected);

            Assert.AreEqual(0, detected.Count);
        }

        /// <summary>
        /// Verifies that Intel rst enumerator preserves metadata and rejects ambiguous aggregates.
        /// </summary>
        [TestMethod]
        public void IntelRstEnumeratorPreservesMetadataAndRejectsAmbiguousAggregates()
        {
            // Arrange
            var representative = CreateIntelAggregate("Intel RAID Volume");

            representative.Controller.Name       = "Intel Controller";
            representative.Controller.HardwareID = "PCI-ID";
            representative.Controller.Identifier = "INT-1";
            representative.ParentInstanceID      = "parent";

            var tied = CreateIntelAggregate("Second RAID Volume");

            // Act
            IntelRstSataMemberEnumerator.Enumerate(
                new List<StorageDevice> { representative, tied },
                new StorageProbeTestIoControl { ScsiMiniportHandler = HandleTwoCsmiMembers },
                out var ambiguous);

            // Assert
            Assert.AreEqual(1, ambiguous.Count);

            Assert.IsNull(ambiguous[0].AggregateVolume);

            Assert.AreEqual(2, ambiguous[0].Volumes.Count);

            Assert.IsTrue(ambiguous[0].Volumes.All(member => member.BusType == StorageBusType.Sata));
            Assert.IsTrue(ambiguous[0].Volumes.All(member => member.Controller.Name == "Intel Controller"));
            Assert.IsTrue(ambiguous[0].Volumes.All(member => member.ParentInstanceID == "parent"));
            Assert.IsTrue(representative.ProbeTrace.Any(entry =>
                entry.Contains("no unique aggregate", StringComparison.Ordinal)));

            var visibleMember = new StorageDevice
            {
                DisplayName   = "Visible physical member",
                BusType       = StorageBusType.Sata,
                ProbeStrategy = ProbeStrategy.RaidProbe,
            };

            visibleMember.Controller.Family  = StorageControllerFamily.IntelRst;
            visibleMember.Controller.Service = ControllerServiceNames.IaStorAC;
            visibleMember.SerialNumber       = " SYNTH - SERIAL ";
            visibleMember.Scsi.PortNumber    = 2;
            visibleMember.Scsi.TargetID      = 9;

            IntelRstSataMemberEnumerator.Enumerate(
                new List<StorageDevice> { representative, visibleMember },
                new StorageProbeTestIoControl { ScsiMiniportHandler = HandleTwoCsmiMembers },
                out var duplicates);

            Assert.AreEqual(0, duplicates.Count);
        }

        /// <summary>
        /// Verifies that storage spaces fallback builder and pure filters cover physical candidates.
        /// </summary>
        [TestMethod]
        public void StorageSpacesFallbackBuilderAndPureFiltersCoverPhysicalCandidates()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                StorageDeviceDescriptorSucceeds = true,
                StorageDeviceDescriptor = new StorageDeviceDescriptorInfo
                {
                    VendorID        = string.Empty,
                    ProductID       = "NVME MEMBER",
                    ProductRevision = "1",
                    SerialNumber    = "MEMBER-SERIAL",
                    BusType         = StorageBusType.Nvme
                },
                StorageDeviceNumberSucceeds = true,
                StorageDeviceNumber         = new StorageDeviceNumberInfo { DeviceNumber = 15 },
                DriveGeometrySucceeds       = true,
                DriveGeometry               = new DiskGeometryInfo { DiskSize = 123456 }
            };

            var aggregate = new StorageDevice
            {
                DisplayName = "Microsoft Storage Space",
                BusType     = StorageBusType.Spaces,
            };

            var knownDevice = new StorageDevice { StorageDeviceNumber = 9 };

            // Act
            MicrosoftStorageSpacesEnumerator.Enumerate(
                new List<StorageDevice> { aggregate, knownDevice },
                io,
                new uint[] { 9, 15, 15 },
                out var detected);

            // Assert
            Assert.AreEqual(1, detected.Count);

            var fallback = detected[0];

            Assert.IsNotNull(fallback);

            Assert.AreEqual(@"\\.\PhysicalDrive15"    , fallback.DevicePath   );
            Assert.AreEqual("NVME MEMBER"             , fallback.DisplayName  );
            Assert.AreEqual("NVMe"                    , fallback.VendorName   );
            Assert.AreEqual(ProbeStrategy.PciNvmeProbe, fallback.ProbeStrategy);

            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            MicrosoftStorageSpacesEnumerator.Enumerate(
                new List<StorageDevice> { aggregate },
                failedOpen,
                new uint[] { 1 },
                out detected);

            Assert.AreEqual(0, detected.Count);

            var nullOpen = new StorageProbeTestIoControl { OpenDeviceHandler = _ => null };

            MicrosoftStorageSpacesEnumerator.Enumerate(
                new List<StorageDevice> { aggregate },
                nullOpen,
                new uint[] { 1 },
                out detected);

            Assert.AreEqual(0, detected.Count);

            Assert.IsTrue(MicrosoftStorageSpacesEnumerator.TryParsePhysicalDriveNumber(
                "PhysicalDrive255",
                out var physicalDriveNumber));

            Assert.AreEqual(255U, physicalDriveNumber);

            foreach (var value in new[] { null, "Disk1", "PhysicalDrive", "PhysicalDrive256", "PhysicalDrive-1" })
            {
                Assert.IsFalse(MicrosoftStorageSpacesEnumerator.TryParsePhysicalDriveNumber(value, out _), value);
            }

            foreach (var busType in new[] { StorageBusType.Virtual, StorageBusType.FileBackedVirtual, StorageBusType.Spaces })
            {
                var virtualIo = new StorageProbeTestIoControl
                {
                    StorageDeviceDescriptorSucceeds = true,
                    StorageDeviceDescriptor = new StorageDeviceDescriptorInfo
                    {
                        ProductID = "Physical member",
                        BusType   = busType,
                    },
                    StorageDeviceNumberSucceeds = true,
                    StorageDeviceNumber         = new StorageDeviceNumberInfo { DeviceNumber = 20 },
                    DriveGeometrySucceeds       = true,
                    DriveGeometry               = new DiskGeometryInfo { DiskSize = 1 },
                };

                MicrosoftStorageSpacesEnumerator.Enumerate(
                    new List<StorageDevice> { aggregate },
                    virtualIo,
                    new uint[] { 20 },
                    out detected);

                Assert.AreEqual(0, detected.Count, busType.ToString());
            }

            MicrosoftStorageSpacesEnumerator.Enumerate(
                new List<StorageDevice> { aggregate },
                new StorageProbeTestIoControl
                {
                    StorageDeviceDescriptorSucceeds = true,
                    StorageDeviceDescriptor         = new StorageDeviceDescriptorInfo(),
                    StorageDeviceNumberSucceeds     = true,
                    StorageDeviceNumber             = new StorageDeviceNumberInfo { DeviceNumber = 21 },
                    DriveGeometrySucceeds           = true,
                    DriveGeometry                   = new DiskGeometryInfo { DiskSize = 0 },
                },
                new uint[] { 21 },
                out detected);

            Assert.AreEqual(0, detected.Count);

            MicrosoftStorageSpacesEnumerator.Enumerate(
                null,
                io,
                new uint[] { 15 },
                out detected);

            Assert.AreEqual(0, detected.Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create Intel aggregate.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>A new Intel aggregate instance.</returns>
        private static StorageDevice CreateIntelAggregate(string name)
        {
            var device = new StorageDevice
            {
                DisplayName   = name,
                ProductName   = name,
                ProbeStrategy = ProbeStrategy.RaidProbe,
                TransportKind = StorageTransportKind.Raid,
                BusType       = StorageBusType.RAID
            };

            device.Controller.Family  = StorageControllerFamily.IntelRst;
            device.Controller.Service = ControllerServiceNames.IaStorAC;
            device.Scsi.PortNumber    = 2;

            return device;
        }

        /// <summary>
        /// Verifies that handle two csmi members.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HandleTwoCsmiMembers(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            // Validate the request before mutating shared state or invoking device access.
            var header = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);

            if (header.ControlCode == 20)
            {
                var packet = CSMI_SAS_PHY_INFO_BUFFER.CreateDefault();

                packet.Information.bNumberOfPhys = 2;
                packet.Information.Phy[0]        = CreatePhy(3, 4);
                packet.Information.Phy[1]        = CreatePhy(4, 5);
                bytesReturned                    = StorageTestData.CopyStructure(packet, response);

                return true;
            }

            if (header.ControlCode == 25)
            {
                var packet =
                    MarshalExtensions.FromBytes<CSMI_SAS_STP_PASSTHRU_BUFFER>(request);
                var identify = StorageTestData.CreateAtaIdentify("SYNTH-SERIAL", "F1", "SYNTHETIC SATA");
                var offset   = Marshal.OffsetOf<CSMI_SAS_STP_PASSTHRU_BUFFER>(nameof(CSMI_SAS_STP_PASSTHRU_BUFFER.bDataBuffer)).ToInt32();

                Buffer.BlockCopy(identify, 0, response, offset, identify.Length);

                bytesReturned = response.Length;

                return true;
            }

            bytesReturned = 0;

            return false;
        }

        /// <summary>
        /// Verifies that create phy.
        /// </summary>
        /// <param name="port">The port used by the operation.</param>
        /// <param name="attachedPhy">The attached phy used by the operation.</param>
        /// <returns>A new phy instance.</returns>
        private static CSMI_SAS_PHY_ENTITY CreatePhy(byte port, byte attachedPhy)
        {
            var phy = CSMI_SAS_PHY_ENTITY.CreateDefault();

            phy.bPortIdentifier              = port;
            phy.Attached.bPhyIdentifier      = attachedPhy;
            phy.Attached.bTargetPortProtocol = CsmiProbe.CsmiProtocolSata;

            return phy;
        }

        #endregion
    }
}
