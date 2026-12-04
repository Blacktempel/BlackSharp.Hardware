// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies storage probe result normalization across transports and controller families.
    /// </summary>
    [TestClass]
    public sealed class ProbeGlueCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that every known bus and transport can be normalized independently.
        /// </summary>
        [TestMethod]
        public void FinalizeDevice_NormalizesEveryBusTransportAndControllerFamily()
        {
            // Arrange
            ProbeGlueLogic.FinalizeDevice(null);

            // Act and assert
            foreach (StorageBusType busType in Enum.GetValues(typeof(StorageBusType)))
            {
                var device = new StorageDevice { BusType = busType, ProductName = "Disk" };

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.IsNotNull(device.DisplayName, busType.ToString());
            }

            foreach (StorageTransportKind transport in Enum.GetValues(typeof(StorageTransportKind)))
            {
                var device = new StorageDevice { TransportKind = transport, ProductName = "Disk" };

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.IsNotNull(device.DisplayName, transport.ToString());
            }

            foreach (StorageControllerFamily family in Enum.GetValues(typeof(StorageControllerFamily)))
            {
                var device = new StorageDevice { ProductName = "Disk" };

                device.Controller.Family = family;

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.IsNotNull(device.Controller.Kind, family.ToString());
            }
        }

        /// <summary>
        /// Verifies service, inquiry, USB, identity, and address-derived normalization.
        /// </summary>
        [TestMethod]
        public void FinalizeDevice_UsesEveryAvailableIdentityAndTransportHint()
        {
            // Arrange
            string[] services =
            {
                ControllerServiceNames.MegaSas,
                ControllerServiceNames.LsiSas3,
                ControllerServiceNames.UaspStor,
                ControllerServiceNames.UsbStor,
                ControllerServiceNames.Storahci,
                ControllerServiceNames.AmdSata
            };

            // Act and assert
            foreach (var service in services)
            {
                var device = new StorageDevice { ProductName = "Disk" };

                device.Controller.Service = service;

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.AreNotEqual(StorageControllerFamily.Unknown, device.Controller.Family, service);
            }

            foreach (var controllerClass in new[] { ControllerClassNames.Raid, ControllerClassNames.Sas })
            {
                var device = new StorageDevice { ProductName = "Disk" };

                device.Controller.Class = controllerClass;

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.AreEqual(StorageControllerFamily.Generic, device.Controller.Family);
            }

            foreach (var busType in new[] { StorageBusType.Usb, StorageBusType.RAID, StorageBusType.Scsi })
            {
                var device = new StorageDevice { BusType = busType };

                device.Scsi.PeripheralDeviceType   = 0;
                device.Scsi.InquiryVendorID        = " Vendor ";
                device.Scsi.InquiryProductID       = " Product ";
                device.Scsi.InquiryProductRevision = " R1 ";
                device.Scsi.DeviceIdentifier       = " Serial ";
                device.Scsi.RemovableMedia         = true;

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.IsTrue(device.IsRemovable);

                Assert.AreEqual("Vendor" , device.VendorName  );
                Assert.AreEqual("Product", device.ProductName );
                Assert.AreEqual("Serial" , device.SerialNumber);
                Assert.AreNotEqual(StorageTransportKind.Unknown, device.TransportKind);
            }

            var usbNvme = new StorageDevice();

            usbNvme.Usb.IsMassStorageLike       = true;
            usbNvme.Usb.BridgeFamily            = "Bridge";
            usbNvme.Nvme.IdentifyControllerData = new byte[] { 1 };
            usbNvme.Nvme.NamespaceCapacity      = 4;
            usbNvme.Nvme.NamespaceLbaDataSize   = 512;

            ProbeGlueLogic.FinalizeDevice(usbNvme);

            Assert.AreEqual(StorageTransportKind.Nvme, usbNvme.TransportKind);
            Assert.AreEqual(StorageBusType.Nvme      , usbNvme.BusType      );
            Assert.AreEqual(2048UL                   , usbNvme.DiskSizeBytes);

            var addressed = new StorageDevice
            {
                AlternateDevicePath = PathConstants.ScsiDevicePathPrefix + "Port7",
                DisplayName         = " Product\tName ",
                PredictsFailure     = true,
                SmartVersionRaw     = 1
            };

            addressed.Controller.Revision = 0x2A;
            addressed.Scsi.PortNumber     = 7;
            addressed.Scsi.PathID         = 2;
            addressed.Scsi.TargetID       = 3;
            addressed.Scsi.Lun            = 4;

            ProbeGlueLogic.FinalizeDevice(addressed);

            Assert.AreEqual(addressed.AlternateDevicePath, addressed.DevicePath     );
            Assert.AreEqual("ProductName"                , addressed.ProductName    );
            Assert.AreEqual("2A"                         , addressed.ProductRevision);

            Assert.IsTrue(addressed.SupportsSmart);

            Assert.IsFalse(string.IsNullOrWhiteSpace(addressed.Controller.Identifier));
        }

        /// <summary>
        /// Verifies capacity fallbacks, overflow handling, and presentation fallbacks.
        /// </summary>
        [TestMethod]
        public void FinalizeDevice_CoversCapacityAndPresentationFallbacks()
        {
            // Arrange
            var namespaceSize = new StorageDevice();

            namespaceSize.Nvme.NamespaceSize        = 8;
            namespaceSize.Nvme.NamespaceLbaDataSize = 512;

            // Act and assert
            ProbeGlueLogic.FinalizeDevice(namespaceSize);

            Assert.AreEqual(4096UL, namespaceSize.DiskSizeBytes);

            var scsi = new StorageDevice { DeviceDescription = "Description", DeviceTypeLabel = string.Empty };

            scsi.Scsi.LastLogicalBlockAddress = 9;
            scsi.Scsi.LogicalBlockLength      = 512;
            scsi.Scsi.PeripheralDeviceType    = 5;

            ProbeGlueLogic.FinalizeDevice(scsi);

            Assert.AreEqual(5120UL                          , scsi.DiskSizeBytes  );
            Assert.AreEqual(StorageTextConstants.CdDvdDevice, scsi.DeviceTypeLabel);
            Assert.AreEqual("Description"                   , scsi.DisplayName    );

            var overflowCapacity = new StorageDevice();

            overflowCapacity.Nvme.NamespaceCapacity       = ulong.MaxValue;
            overflowCapacity.Nvme.NamespaceLbaDataSize    = uint.MaxValue;
            overflowCapacity.Nvme.NamespaceSize           = ulong.MaxValue;
            overflowCapacity.Scsi.LastLogicalBlockAddress = ulong.MaxValue;
            overflowCapacity.Scsi.LogicalBlockLength      = uint.MaxValue;

            ProbeGlueLogic.FinalizeDevice(overflowCapacity);

            Assert.IsFalse(overflowCapacity.DiskSizeBytes.HasValue);

            var smart = new StorageDevice();

            smart.SmartAttributes.Add(new SmartAttributeEntry { ID = 1 });

            ProbeGlueLogic.FinalizeDevice(smart);

            Assert.IsTrue(smart.SupportsSmart);
        }

        /// <summary>
        /// Verifies focused fallback branches for USB, SCSI controller identity, device type, revision, and display data.
        /// </summary>
        [TestMethod]
        public void FinalizeDevice_CoversFocusedFallbackBranches()
        {
            // Arrange
            var massStorage = new StorageDevice { DeviceTypeLabel = string.Empty };

            massStorage.Usb.IsMassStorageLike = true;

            // Act and assert
            ProbeGlueLogic.FinalizeDevice(massStorage);

            Assert.AreEqual(StorageBusType.Usb      , massStorage.BusType      );
            Assert.AreEqual(StorageTransportKind.Usb, massStorage.TransportKind);

            var inquiry = new StorageDevice { DeviceTypeLabel = string.Empty };

            inquiry.Scsi.PeripheralDeviceType = 0;

            ProbeGlueLogic.FinalizeDevice(inquiry);

            Assert.AreEqual(StorageTransportKind.Scsi, inquiry.TransportKind);

            var namedController = new StorageDevice();

            namedController.Controller.Kind = "Controller kind";
            namedController.Controller.Name = string.Empty;

            ProbeGlueLogic.FinalizeDevice(namedController);

            Assert.AreEqual("Controller kind", namedController.Controller.Name);

            var revisionFromScsi = new StorageDevice();

            revisionFromScsi.Scsi.InquiryProductRevision = "S2";

            ProbeGlueLogic.FinalizeDevice(revisionFromScsi);

            Assert.AreEqual("S2", revisionFromScsi.ProductRevision);

            var revisionFromController = new StorageDevice();

            revisionFromController.Controller.Revision = 0x3B;

            ProbeGlueLogic.FinalizeDevice(revisionFromController);

            Assert.AreEqual("3B", revisionFromController.ProductRevision);

            foreach (var expected in new[]
            {
                new { Transport = StorageTransportKind.Nvme, Label = StorageTextConstants.NvmeDrive },
                new { Transport = StorageTransportKind.Raid, Label = StorageTextConstants.RaidDisk },
                new { Transport = StorageTransportKind.Usb, Label = ControllerKindNames.UsbStorage },
                new { Transport = StorageTransportKind.Sd, Label = StorageTextConstants.SdCard },
                new { Transport = StorageTransportKind.Mmc, Label = StorageTextConstants.MmcCard }
            })
            {
                var device = new StorageDevice
                {
                    TransportKind   = expected.Transport,
                    DeviceTypeLabel = string.Empty
                };

                ProbeGlueLogic.FinalizeDevice(device);

                Assert.AreEqual(expected.Label, device.DeviceTypeLabel);
            }

            var addressed = new StorageDevice();

            addressed.Controller.Name = string.Empty;
            addressed.Scsi.PortNumber = 1;
            addressed.Scsi.PathID     = 2;
            addressed.Scsi.TargetID   = 3;
            addressed.Scsi.Lun        = 4;

            ProbeGlueLogic.FinalizeDevice(addressed);

            Assert.AreEqual("SCSI-PORT-1"                  , addressed.Controller.Identifier);
            Assert.AreEqual(addressed.Controller.Identifier, addressed.Controller.Name      );

            var productDisplay = new StorageDevice
            {
                DisplayName = StorageTextConstants.UnknownDisk,
                ProductName = "Product display"
            };

            ProbeGlueLogic.FinalizeDevice(productDisplay);

            Assert.AreEqual("Product display", productDisplay.DisplayName);

            var inquiryDisplay = new StorageDevice { DisplayName = StorageTextConstants.UnknownDisk };

            inquiryDisplay.Scsi.InquiryProductID = "Inquiry display";

            ProbeGlueLogic.FinalizeDevice(inquiryDisplay);

            Assert.AreEqual("Inquiry display", inquiryDisplay.DisplayName);

            var descriptionDisplay = new StorageDevice
            {
                DisplayName       = StorageTextConstants.UnknownDisk,
                DeviceDescription = "Description display"
            };

            ProbeGlueLogic.FinalizeDevice(descriptionDisplay);

            Assert.AreEqual("Description display", descriptionDisplay.DisplayName);
        }

        #endregion
    }
}
