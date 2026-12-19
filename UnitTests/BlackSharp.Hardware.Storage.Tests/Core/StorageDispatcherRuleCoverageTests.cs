// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies the deterministic dispatch rules independently of physical storage devices.
    /// </summary>
    [TestClass]
    public sealed class StorageDispatcherRuleCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies cached refresh operation classification for every operation value.
        /// </summary>
        [TestMethod]
        public void CachedRefreshClassificationCoversEveryOperation()
        {
            // Act and assert
            // Check which operations can run again as part of a cached refresh.
            foreach (StorageProbeOperation operation in Enum.GetValues(typeof(StorageProbeOperation)))
            {
                var expected = !StorageProbePlan.IsStandardPropertyOperation(operation)
                            && operation != StorageProbeOperation.StandardAtaIdentify
                            && operation != StorageProbeOperation.ScsiSatIdentify
                            && operation != StorageProbeOperation.ScsiInquiry
                            && operation != StorageProbeOperation.ScsiCapacity
                            && operation != StorageProbeOperation.UsbBridge
                            && operation != StorageProbeOperation.UsbMassStorage
                            && operation != StorageProbeOperation.CsmiDriverInfo
                            && operation != StorageProbeOperation.CsmiTopology;

                Assert.AreEqual(expected, StorageProbeDispatcher.IsCachedRefreshOperation(operation), operation.ToString());
            }
        }

        /// <summary>
        /// Verifies generic, USB, and RAID sufficiency rules for each useful data category.
        /// </summary>
        [TestMethod]
        public void DataSufficiencyRulesRecognizeEveryUsefulCategory()
        {
            // Arrange
            var empty = new StorageDevice();

            // Act and assert
            Assert.IsFalse(StorageProbeDispatcher.HasSufficientGenericData(empty));
            Assert.IsFalse(StorageProbeDispatcher.HasSufficientUsbData(empty));
            Assert.IsFalse(StorageProbeDispatcher.HasSufficientRaidData(empty));

            foreach (var device in new[]
            {
                new StorageDevice { ProductName = "Product" },
                new StorageDevice { SupportsSmart = true },
                new StorageDevice { DiskSizeBytes = 1 }
            })
            {
                Assert.IsTrue(StorageProbeDispatcher.HasSufficientGenericData(device));
                Assert.IsTrue(StorageProbeDispatcher.HasSufficientUsbData(device));
                Assert.IsTrue(StorageProbeDispatcher.HasSufficientRaidData(device));
            }

            var scsiCapacity = new StorageDevice();

            scsiCapacity.Scsi.LastLogicalBlockAddress = 1;

            Assert.IsTrue(StorageProbeDispatcher.HasSufficientGenericData(scsiCapacity));
            Assert.IsTrue(StorageProbeDispatcher.HasSufficientRaidData(scsiCapacity));

            var scsiIdentifier = new StorageDevice();

            scsiIdentifier.Scsi.DeviceIdentifier = "identifier";

            Assert.IsTrue(StorageProbeDispatcher.HasSufficientUsbData(scsiIdentifier));

            var bridge = new StorageDevice();

            bridge.Usb.BridgeFamily = "bridge";

            Assert.IsTrue(StorageProbeDispatcher.HasSufficientUsbData(bridge));
        }

        /// <summary>
        /// Verifies ATA-behind-SCSI evidence and direct SAT fallback rules.
        /// </summary>
        [TestMethod]
        public void AtaScsiDetectionCoversEveryIdentitySource()
        {
            // Act and assert
            Assert.IsFalse(StorageProbeDispatcher.ShouldTryDirectSatRaidFallback(null));
            Assert.IsFalse(StorageProbeDispatcher.ShouldTryDirectSatRaidFallback(new StorageDevice()));
            Assert.IsFalse(StorageProbeDispatcher.IsAtaPresentedThroughScsi(null));
            Assert.IsFalse(StorageProbeDispatcher.StartsWithAtaMarker(null));
            Assert.IsFalse(StorageProbeDispatcher.ContainsAtaVendorMarker(null));

            foreach (var device in new[]
            {
                new StorageDevice { VendorName = "ATA", BusType = StorageBusType.Scsi },
                new StorageDevice { DisplayName = " ATA Disk", BusType = StorageBusType.Sas },
                new StorageDevice { DeviceTypeLabel = "ATA Device", BusType = StorageBusType.RAID },
                new StorageDevice { DevicePath = @"SCSI\VEN_ATA&PROD_DISK", TransportKind = StorageTransportKind.Scsi },
                new StorageDevice { AlternateDevicePath = @"SCSI\VEN&ATA_DEVICE", TransportKind = StorageTransportKind.Sas },
                new StorageDevice { DeviceInstanceID = @"SCSI\VEN_ATA&PROD_DISK", TransportKind = StorageTransportKind.Raid }
            })
            {
                Assert.IsTrue(StorageProbeDispatcher.IsAtaPresentedThroughScsi(device));
                Assert.IsTrue(StorageProbeDispatcher.ShouldTryDirectSatRaidFallback(device));
            }

            Assert.IsFalse(StorageProbeDispatcher.StartsWithAtaMarker("Disk ATA"));
            Assert.IsFalse(StorageProbeDispatcher.ContainsAtaVendorMarker("SCSI disk"));
        }

        /// <summary>
        /// Verifies Intel CSMI member targeting requires concrete member identity and ATA protocol evidence.
        /// </summary>
        [TestMethod]
        public void CsmiAtaPreferenceRequiresControllerMemberAndProtocolEvidence()
        {
            // Act and assert
            Assert.IsFalse(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(null));
            Assert.IsFalse(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(new StorageDevice()));

            var device = new StorageDevice();

            device.Controller.Family = StorageControllerFamily.IntelRst;

            Assert.IsFalse(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(device));

            device.Csmi.PortIdentifier        = 1;
            device.Csmi.AttachedPhyIdentifier = 2;

            Assert.IsFalse(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(device));

            device.Csmi.TargetProtocol = CsmiProbe.CsmiProtocolSata;

            Assert.IsTrue(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(device));

            device.Csmi.TargetProtocol = 0;
            device.BusType             = StorageBusType.Ata;

            Assert.IsTrue(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(device));

            device.BusType           = StorageBusType.Unknown;
            device.TransportKind     = StorageTransportKind.Ata;
            device.Controller.Family = StorageControllerFamily.IntelVroc;

            Assert.IsTrue(StorageProbeDispatcher.ShouldPreferCsmiAtaRaidPath(device));
        }

        /// <summary>
        /// Verifies all identity categories recognized by the dispatcher.
        /// </summary>
        [TestMethod]
        public void UsefulIdentityRecognizesEverySupportedIdentityCategory()
        {
            // Act and assert
            foreach (var device in new[]
            {
                new StorageDevice { ProductName = "Product" },
                new StorageDevice { SerialNumber = "Serial" },
                new StorageDevice { VendorName = "Vendor" }
            })
            {
                Assert.IsTrue(StorageProbeDispatcher.HasUsefulIdentity(device));
            }

            var nvme = new StorageDevice();

            nvme.Nvme.IdentifyControllerData = new byte[] { 1 };

            Assert.IsTrue(StorageProbeDispatcher.HasUsefulIdentity(nvme));

            var smart = new StorageDevice();

            smart.SmartAttributes.Add(new SmartAttributeEntry { ID = 1 });

            Assert.IsTrue(StorageProbeDispatcher.HasUsefulIdentity(smart));

            Assert.IsFalse(StorageProbeDispatcher.HasUsefulIdentity(new StorageDevice()));
        }

        #endregion
    }
}
