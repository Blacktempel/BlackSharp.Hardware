// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Checks storage-controller classification, identity normalization and NVMe identification fields.
    /// </summary>
    [TestClass]
    public sealed class StorageCoreRuleTests
    {
        #region Public

        /// <summary>
        /// Verifies that controller service rules are trimmed and case insensitive.
        /// </summary>
        /// <param name="service">The controller service name to classify.</param>
        /// <param name="expectedUsb">Whether the service identifies USB mass storage.</param>
        /// <param name="expectedMegaRaid">Whether the service identifies a MegaRAID controller.</param>
        /// <param name="expectedRocketRaid">Whether the service identifies a HighPoint RocketRAID controller.</param>
        [TestMethod]
        [DataRow(" UASPStor ", true, false, false)]
        [DataRow("usbstor", true, false, false)]
        [DataRow("ASUSstpt", true, false, false)]
        [DataRow("megasas", false, true, false)]
        [DataRow("PERCsas3", false, true, false)]
        [DataRow("rr64x", false, false, true)]
        [DataRow("HPT-custom", false, false, true)]
        [DataRow("ordinary", false, false, false)]
        public void ControllerServiceRulesAreTrimmedAndCaseInsensitive(
            string service,
            bool expectedUsb,
            bool expectedMegaRaid,
            bool expectedRocketRaid)
        {
            // Act and assert
            Assert.AreEqual(expectedUsb       , ControllerServiceProbeRules.IsUsbMassStorageService(service)     );
            Assert.AreEqual(expectedMegaRaid  , ControllerServiceProbeRules.IsMegaRaidService(service)           );
            Assert.AreEqual(expectedRocketRaid, ControllerServiceProbeRules.IsHighPointRocketRaidService(service));
        }

        /// <summary>
        /// Verifies that controller service rules reject missing values.
        /// </summary>
        [TestMethod]
        public void ControllerServiceRulesRejectMissingValues()
        {
            // Act and assert
            Assert.IsFalse(ControllerServiceProbeRules.IsUsbMassStorageService(null));
            Assert.IsFalse(ControllerServiceProbeRules.IsMegaRaidService(string.Empty));
            Assert.IsFalse(ControllerServiceProbeRules.IsHighPointRocketRaidService("   "));
            Assert.IsFalse(ControllerServiceProbeRules.IsMegaRaidController(null));
            Assert.IsFalse(ControllerServiceProbeRules.IsHighPointRocketRaidController(null));
            Assert.IsFalse(ControllerServiceProbeRules.IsAtaLikeScsiController(null));
            Assert.IsFalse(ControllerServiceProbeRules.IsScsiRaidController(null));
            Assert.IsFalse(ControllerServiceProbeRules.ShouldFilterNoSmartSupport(null));
        }

        /// <summary>
        /// Checks RAID-controller recognition from family, service or identifying text.
        /// </summary>
        [TestMethod]
        public void ControllerFamiliesServicesAndMarkersIdentifyRaidControllers()
        {
            // Arrange
            var megaRaidFamily = new StorageDevice();

            megaRaidFamily.Controller.Family = StorageControllerFamily.MegaRaid;

            var megaRaidMarker = new StorageDevice();

            megaRaidMarker.Controller.HardwareID = "PCI\\VEN_1000&DEV_005D";

            var rocketRaidService = new StorageDevice();

            rocketRaidService.Controller.Service = "hptiop";

            var rocketRaidMarker = new StorageDevice();

            rocketRaidMarker.Controller.Name = "HighPoint RocketRAID 840A";

            // Act and assert
            Assert.IsTrue(ControllerServiceProbeRules.IsMegaRaidController(megaRaidFamily));
            Assert.IsTrue(ControllerServiceProbeRules.IsMegaRaidController(megaRaidMarker));
            Assert.IsTrue(ControllerServiceProbeRules.IsHighPointRocketRaidController(rocketRaidService));
            Assert.IsTrue(ControllerServiceProbeRules.IsHighPointRocketRaidController(rocketRaidMarker));

            Assert.IsFalse(ControllerServiceProbeRules.IsMegaRaidController(new StorageDevice()));
            Assert.IsFalse(ControllerServiceProbeRules.IsHighPointRocketRaidController(new StorageDevice()));
        }

        /// <summary>
        /// Checks ATA-like classification for USB, AHCI, LSI ATA/SCSI labels and IT SAS controllers.
        /// </summary>
        [TestMethod]
        public void AtaLikeScsiControllerRulesCoverUsbAhciLsiAndItSas()
        {
            // Arrange
            var usb = new StorageDevice();

            usb.Controller.Class = "USB";

            var ahci = new StorageDevice();

            ahci.Controller.Service = "storahci";

            var lsiAta = new StorageDevice();

            lsiAta.Controller.Service = "LSI_SAS3";
            lsiAta.DeviceTypeLabel    = "ATA Samsung SSD";

            var lsiScsi = new StorageDevice();

            lsiScsi.Controller.Service = "LSI_SAS3";
            lsiScsi.DeviceTypeLabel    = "SCSI disk";

            var itSas = new StorageDevice();

            itSas.Controller.Service = "ItSas35";
            itSas.Controller.Class   = "SAS";

            // Act and assert
            Assert.IsTrue(ControllerServiceProbeRules.IsAtaLikeScsiController(usb));
            Assert.IsTrue(ControllerServiceProbeRules.IsAtaLikeScsiController(ahci));
            Assert.IsTrue(ControllerServiceProbeRules.IsAtaLikeScsiController(lsiAta));

            Assert.IsFalse(ControllerServiceProbeRules.IsAtaLikeScsiController(lsiScsi));

            Assert.IsTrue(ControllerServiceProbeRules.IsAtaLikeScsiController(itSas));
        }

        /// <summary>
        /// Checks SCSI RAID classification from the service, controller class or PERC display name.
        /// </summary>
        [TestMethod]
        public void ScsiRaidControllerRulesCoverServiceClassAndMarkers()
        {
            // Arrange
            var service = new StorageDevice();

            service.Controller.Service = "LSI_SAS2i";

            var sasClass = new StorageDevice();

            sasClass.Controller.Class = "SAS";

            var raidClass = new StorageDevice();

            raidClass.Controller.Class = "RAID";

            var marker = new StorageDevice();

            marker.DisplayName = "Dell PERC H755";

            // Act and assert
            Assert.IsTrue(ControllerServiceProbeRules.IsScsiRaidController(service));
            Assert.IsTrue(ControllerServiceProbeRules.IsScsiRaidController(sasClass));
            Assert.IsTrue(ControllerServiceProbeRules.IsScsiRaidController(raidClass));
            Assert.IsTrue(ControllerServiceProbeRules.IsScsiRaidController(marker));

            Assert.IsFalse(ControllerServiceProbeRules.IsScsiRaidController(new StorageDevice()));
        }

        /// <summary>
        /// Checks Drobo/virtualdisk filtering against an ordinary physical-disk name.
        /// </summary>
        [TestMethod]
        public void NoSmartFilterOnlyMatchesKnownDisplayNamePrefixes()
        {
            // Act and assert
            Assert.IsTrue(ControllerServiceProbeRules.ShouldFilterNoSmartSupport(
                new StorageDevice { DisplayName = "Drobo5D Array" }));
            Assert.IsTrue(ControllerServiceProbeRules.ShouldFilterNoSmartSupport(
                new StorageDevice { DisplayName = "virtualdisk synthetic" }));

            Assert.IsFalse(ControllerServiceProbeRules.ShouldFilterNoSmartSupport(
                new StorageDevice { DisplayName = "Physical Disk" }));
        }

        /// <summary>
        /// Checks SCSI identity normalization, capacity calculation and AHCI controller classification.
        /// </summary>
        [TestMethod]
        public void GlueLogicPromotesAndNormalizesScsiIdentityCapacityAndTransport()
        {
            // Arrange
            var device = new StorageDevice
            {
                AlternateDevicePath = @"\\.\SCSI3:",
                BusType             = StorageBusType.Sata,
                DeviceTypeLabel     = string.Empty,
            };

            device.Controller.Service           = "storahci";
            device.Scsi.InquiryVendorID         = "  Vendor\tName  ";
            device.Scsi.InquiryProductID        = "  Model X  ";
            device.Scsi.InquiryProductRevision  = "  1.0  ";
            device.Scsi.DeviceIdentifier        = "  Serial\t1  ";
            device.Scsi.LastLogicalBlockAddress = 9;
            device.Scsi.LogicalBlockLength      = 512;
            device.Scsi.RemovableMedia          = true;

            // Act
            ProbeGlueLogic.FinalizeDevice(device);

            // Assert
            Assert.AreEqual(@"\\.\SCSI3:"               , device.DevicePath       );
            Assert.AreEqual("VendorName"                , device.VendorName       );
            Assert.AreEqual("Model X"                   , device.ProductName      );
            Assert.AreEqual("Model X"                   , device.DisplayName      );
            Assert.AreEqual("1.0"                       , device.ProductRevision  );
            Assert.AreEqual("Serial1"                   , device.SerialNumber     );
            Assert.AreEqual((ulong)5120                 , device.DiskSizeBytes    );
            Assert.AreEqual("SCSI Capacity"             , device.CapacitySource   );
            Assert.AreEqual(StorageTransportKind.Ata    , device.TransportKind    );
            Assert.AreEqual(StorageControllerFamily.Ahci, device.Controller.Family);
            Assert.AreEqual("storahci"                  , device.Controller.Kind  );

            Assert.IsTrue(device.IsRemovable);
            Assert.IsTrue(device.ProbeTrace.Count > 0);
        }

        /// <summary>
        /// Checks NVMe transport, namespace-derived capacity and the fallback device label.
        /// </summary>
        [TestMethod]
        public void GlueLogicDerivesNvmeTransportCapacityAndDeviceType()
        {
            // Arrange
            var device = new StorageDevice
            {
                DeviceTypeLabel = string.Empty,
            };

            device.Nvme.IdentifyControllerData = new byte[] { 1 };

            device.Nvme.NamespaceCapacity    = 100;
            device.Nvme.NamespaceLbaDataSize = 4096;

            // Act
            ProbeGlueLogic.FinalizeDevice(device);

            // Assert
            Assert.AreEqual(StorageTransportKind.Nvme, device.TransportKind  );
            Assert.AreEqual(StorageBusType.Nvme      , device.BusType        );
            Assert.AreEqual((ulong)409600            , device.DiskSizeBytes  );
            Assert.AreEqual("NVMe Namespace Capacity", device.CapacitySource );
            Assert.AreEqual("NVMe Drive"             , device.DeviceTypeLabel);
        }

        /// <summary>
        /// Checks MegaRAID transport defaults plus preference for the SCSI path.
        /// </summary>
        [TestMethod]
        public void GlueLogicAppliesRaidDefaultsAndPrefersScsiPath()
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath          = @"\\.\PhysicalDrive2",
                AlternateDevicePath = @"\\.\SCSI2:",
            };

            device.Controller.Family = StorageControllerFamily.MegaRaid;

            // Act
            ProbeGlueLogic.FinalizeDevice(device);

            // Assert
            Assert.AreEqual(StorageTransportKind.Raid, device.TransportKind  );
            Assert.AreEqual(StorageBusType.RAID      , device.BusType        );
            Assert.AreEqual("MegaRAID"               , device.Controller.Kind);
            Assert.AreEqual(@"\\.\SCSI2:"            , device.DevicePath     );
        }

        /// <summary>
        /// Checks USB bridge naming, SMART support and NVMe transport inferred from the SMART log.
        /// </summary>
        [TestMethod]
        public void GlueLogicInfersUsbBridgeAndSmartStateWithoutDiscardingNvmeTransport()
        {
            // Arrange
            var device = new StorageDevice();

            device.Usb.IsMassStorageLike = true;
            device.Usb.BridgeFamily      = "JMicron";
            device.Nvme.SmartLogData     = new byte[] { 1 };

            // Act
            ProbeGlueLogic.FinalizeDevice(device);

            // Assert
            Assert.AreEqual(StorageTransportKind.Nvme, device.TransportKind  );
            Assert.AreEqual(StorageBusType.Nvme      , device.BusType        );
            Assert.AreEqual("JMicron USB Bridge"     , device.Controller.Kind);

            Assert.IsTrue(device.SupportsSmart);
        }

        /// <summary>
        /// Checks ignored null/blank trace input plus append order with repeated messages.
        /// </summary>
        [TestMethod]
        public void ProbeTraceRecorderIgnoresInvalidInputAndPreservesAppendOrder()
        {
            // Arrange
            var device = new StorageDevice
            {
                ProbeTrace = null,
            };

            ProbeTraceRecorder.Add(null  , "ignored");
            ProbeTraceRecorder.Add(device, null     );
            ProbeTraceRecorder.Add(device, "   "    );
            ProbeTraceRecorder.Add(device, "first"  );
            ProbeTraceRecorder.Add(device, "second" );

            // Act
            ProbeTraceRecorder.Add(device, "first"  );

            // Assert
            CollectionAssert.AreEqual(
                new[] { "first", "second", "first" },
                device.ProbeTrace);
        }

        /// <summary>
        /// Verifies ASCII slice validation and detection of nonzero NVMe response bytes.
        /// </summary>
        [TestMethod]
        public void NvmeProbeUtilitiesHandleAsciiBoundsAndZeroBuffers()
        {
            // Arrange
            var data = Encoding.ASCII.GetBytes("  NVMe Model  ");

            // Act and assert
            Assert.AreEqual("NVMe Model", NvmeProbeUtil.ReadAscii(data, 0, data.Length));
            Assert.AreEqual(string.Empty, NvmeProbeUtil.ReadAscii(null, 0, 1)          );
            Assert.AreEqual(string.Empty, NvmeProbeUtil.ReadAscii(data, -1, 1)         );
            Assert.AreEqual(string.Empty, NvmeProbeUtil.ReadAscii(data, data.Length, 1));

            Assert.IsFalse(NvmeProbeUtil.HasAnyNonZeroByte(null));
            Assert.IsFalse(NvmeProbeUtil.HasAnyNonZeroByte(new byte[4]));

            Assert.IsTrue(NvmeProbeUtil.HasAnyNonZeroByte(new byte[] { 0, 0, 1, 0 }));
        }

        /// <summary>
        /// Checks the serial number, product/display names and firmware revision read from an NVMe buffer.
        /// </summary>
        [TestMethod]
        public void NvmeIdentifyStringsPopulateValidatedIdentityFields()
        {
            // Arrange
            var identify = CreateIdentifyControllerData("SN-123", "BlackSharp NVMe", "FW-9");
            var device   = new StorageDevice();

            // Act
            NvmeProbeUtil.ApplyIdentifyControllerStrings(device, identify);

            // Assert
            Assert.AreEqual("SN-123"         , device.SerialNumber   );
            Assert.AreEqual("BlackSharp NVMe", device.ProductName    );
            Assert.AreEqual("BlackSharp NVMe", device.DisplayName    );
            Assert.AreEqual("FW-9"           , device.ProductRevision);
        }

        /// <summary>
        /// Checks retained product/display names with replaced serial/firmware fields.
        /// Also checks that nonprintable or incomplete identification data leaves empty fields.
        /// </summary>
        [TestMethod]
        public void NvmeIdentifyStringsPreserveConcreteModelAndRejectUnprintableFields()
        {
            // Arrange
            var device = new StorageDevice
            {
                ProductName = "Existing Product",
                DisplayName = "Existing Display",
            };

            var identify = CreateIdentifyControllerData("SN-NEW", "New Product", "FW-NEW");

            // Act
            NvmeProbeUtil.ApplyIdentifyControllerStrings(device, identify);

            // Assert
            Assert.AreEqual("SN-NEW"          , device.SerialNumber   );
            Assert.AreEqual("Existing Product", device.ProductName    );
            Assert.AreEqual("Existing Display", device.DisplayName    );
            Assert.AreEqual("FW-NEW"          , device.ProductRevision);

            // Arrange a second device with identification bytes that contain no printable characters.
            var untouched = new StorageDevice();
            var invalid   = new byte[72];

            // Fill every identification byte with the same nonprintable control character.
            for (int index = 0; index < invalid.Length; index++)
            {
                invalid[index] = 1;
            }

            // Act
            IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(untouched, invalid     );
            IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(untouched, new byte[71]);
            IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(null     , identify    );

            // Assert
            Assert.AreEqual(string.Empty, untouched.SerialNumber   );
            Assert.AreEqual(string.Empty, untouched.ProductName    );
            Assert.AreEqual(string.Empty, untouched.ProductRevision);
        }

        #endregion

        #region Private

        /// <summary>
        /// Builds a space-padded 72-byte NVMe identification buffer.
        /// </summary>
        /// <param name="serial">The serial number written at byte offset four.</param>
        /// <param name="model">The product name written at byte offset 24.</param>
        /// <param name="firmware">The firmware revision written at byte offset 64.</param>
        /// <returns>The buffer containing the supplied ASCII fields, truncated to their field widths.</returns>
        private static byte[] CreateIdentifyControllerData(string serial, string model, string firmware)
        {
            var data = new byte[72];

            // Pad every byte with a space before writing the fixed-width identification fields.
            for (int index = 0; index < data.Length; index++)
            {
                data[index] = (byte)' ';
            }

            WriteAscii(data, 4 , 20, serial  );
            WriteAscii(data, 24, 40, model   );
            WriteAscii(data, 64, 8 , firmware);

            return data;
        }

        /// <summary>
        /// Copies ASCII bytes into a fixed-width identification field.
        /// </summary>
        /// <param name="destination">The identification buffer receiving the bytes.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The maximum field width in bytes.</param>
        /// <param name="value">The text converted to ASCII, truncated when it exceeds the field width.</param>
        private static void WriteAscii(byte[] destination, int offset, int count, string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);

            Array.Copy(bytes, 0, destination, offset, Math.Min(count, bytes.Length));
        }

        #endregion
    }
}
