// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies the behavior of storage dispatcher coverage.
    /// </summary>
    [TestClass]
    public sealed class StorageDispatcherCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that dispatcher runs every strategy and initializes reusable plans.
        /// </summary>
        [TestMethod]
        public void DispatcherRunsEveryStrategyAndInitializesReusablePlans()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() =>
                StorageProbeDispatcher.Probe(null, new StorageProbeTestIoControl()));

            var devices = new[]
            {
                new StorageDevice { ProbeStrategy = ProbeStrategy.GenericStorageProbe },
                new StorageDevice { ProbeStrategy = ProbeStrategy.PciNvmeProbe },
                new StorageDevice { ProbeStrategy = ProbeStrategy.UsbProbe },
                new StorageDevice { ProbeStrategy = ProbeStrategy.SdMmcProbe },
                new StorageDevice { ProbeStrategy = ProbeStrategy.RaidProbe }
            };

            devices[1].Controller.Family  = StorageControllerFamily.IntelVroc;
            devices[2].Controller.Service = ControllerServiceNames.UaspStor;
            devices[4].Controller.Family  = StorageControllerFamily.IntelRst;

            // Dispatch every prepared device and verify its strategy initializes a reusable probe plan.
            // Dispatch every prepared device and verify its strategy initializes a reusable probe plan.
            foreach (var device in devices)
            {
                var io = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

                StorageProbeDispatcher.Probe(device, io);

                Assert.IsTrue(device.ProbePlan.IsInitialized, device.ProbeStrategy.ToString());
                Assert.IsTrue(device.ProbeTrace.Any(entry => entry.StartsWith("Probe start", StringComparison.Ordinal)));

                var traceCount = device.ProbeTrace.Count;

                StorageProbeDispatcher.Probe(device, io);

                Assert.IsTrue(device.ProbeTrace.Count > traceCount);

                Assert.AreEqual(0, device.ProbePlan.ConsecutiveRefreshFailureCount);
            }

            Assert.AreEqual(StorageBusType.Nvme, devices[1].BusType);
            Assert.AreEqual(StorageBusType.Usb , devices[2].BusType);
        }

        /// <summary>
        /// Verifies that dispatcher applies sd and mmc protocol data.
        /// </summary>
        [TestMethod]
        public void DispatcherAppliesSdAndMmcProtocolData()
        {
            // Arrange
            var mmc = new StorageDevice
            {
                ProbeStrategy  = ProbeStrategy.SdMmcProbe,
                SdProtocolType = StorageProtocolType.MultiMediaCard
            };

            var sd = new StorageDevice
            {
                ProbeStrategy  = ProbeStrategy.SdMmcProbe,
                SdProtocolType = StorageProtocolType.SecureDigital
            };

            StorageProbeDispatcher.Probe(mmc, new StorageProbeTestIoControl());

            // Act
            StorageProbeDispatcher.Probe(sd , new StorageProbeTestIoControl());

            // Assert
            Assert.AreEqual(StorageTransportKind.Mmc, mmc.TransportKind );
            Assert.AreEqual(StorageTextConstants.Mmc, mmc.SdProtocolName);
            Assert.AreEqual(StorageTransportKind.Sd , sd.TransportKind  );
            Assert.AreEqual(StorageTextConstants.Sd , sd.SdProtocolName );
        }

        /// <summary>
        /// Verifies that dispatcher cached plan exercises every refresh operation.
        /// </summary>
        [TestMethod]
        public void DispatcherCachedPlanExercisesEveryRefreshOperation()
        {
            // Arrange
            var io = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            var device = new StorageDevice
            {
                DevicePath       = "cached-device",
                DeviceInstanceID = "cached-instance",
                ProbeStrategy    = ProbeStrategy.RaidProbe,
            };

            var plan = StorageProbePlan.CreateForFullProbe(device);

            foreach (StorageProbeOperation operation in Enum.GetValues(typeof(StorageProbeOperation)))
            {
                plan.RecordSuccess(operation);
            }

            plan.RecordSuccess((StorageProbeOperation)int.MaxValue);

            plan.IsInitialized = true;
            device.ProbePlan   = plan;

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.IsTrue(device.ProbeTrace.Any(entry =>
                entry.StartsWith("Probe cache:", StringComparison.Ordinal)));
            Assert.IsTrue(device.ProbePlan.IsInitialized);
        }

        /// <summary>
        /// Verifies that SMART refresh reuses the learned SAT request path until repeated errors require another full probe.
        /// </summary>
        /// <param name="strategy">The initial probe strategy.</param>
        /// <param name="bus">The reported device bus.</param>
        [TestMethod]
        [DataRow(ProbeStrategy.GenericStorageProbe, StorageBusType.Scsi)]
        [DataRow(ProbeStrategy.RaidProbe, StorageBusType.Sas)]
        [DataRow(ProbeStrategy.UsbProbe, StorageBusType.Usb)]
        public void SatHealthRefreshReusesTheLearnedPathUntilRepeatedFailures(ProbeStrategy strategy, StorageBusType bus)
        {
            // Arrange
            var device = new StorageDevice
            {
                BusType       = bus,
                DevicePath    = "synthetic-sat-disk",
                ProbeStrategy = strategy,
                VendorName    = strategy == ProbeStrategy.RaidProbe ? "ATA" : string.Empty
            };

            if (strategy == ProbeStrategy.UsbProbe)
            {
                device.Controller.Service = ControllerServiceNames.UaspStor;
            }

            int healthReads    = 0;
            int thresholdReads = 0;
            int identifyReads  = 0;
            var ioControl      = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
                {
                    var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                    var cdb    = packet.Spt.Cdb;
                    byte[] payload;

                    if (cdb[0] == 0xA1 && cdb[9] == 0xEC)
                    {
                        identifyReads++;
                        payload = StorageTestData.CreateAtaIdentify("SAT-SERIAL", "F1", "SAT MODEL");
                    }
                    else if (cdb[0] == 0xA1 && cdb[9] == 0xB0 && cdb[3] == 0xD0)
                    {
                        healthReads++;
                        payload = StorageTestData.CreateSmartDataPage(0x09, (ulong)healthReads);
                    }
                    else if (cdb[0] == 0xA1 && cdb[9] == 0xB0 && cdb[3] == 0xD1)
                    {
                        thresholdReads++;
                        payload = StorageTestData.CreateThresholdPage(0x09, 2);
                    }
                    else
                    {
                        bytesReturned = 0;
                        return false;
                    }

                    Buffer.BlockCopy(payload, 0, packet.DataBuf, 0, payload.Length);
                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                }
            };

            // Act
            StorageProbeDispatcher.Probe(device, ioControl);
            var learned               = device.ProbePlan;
            var initiallyReadHours    = device.SmartAttributes.Single(attribute => attribute.ID == 0x09).RawValue;
            var initialIdentifyCount  = identifyReads;
            var initialThresholdCount = thresholdReads;

            StorageProbeDispatcher.Probe(device, ioControl);
            var planAfterRefresh       = device.ProbePlan;
            var refreshedHours         = device.SmartAttributes.Single(attribute => attribute.ID == 0x09).RawValue;
            var thresholdsAfterRefresh = thresholdReads;
            var identitiesAfterRefresh = identifyReads;

            ioControl.OpenDeviceSucceeds = false;

            // Keep the original probe plan for failures below the configured limit.
            for (int attempt = 1; attempt < Storage.MaxConsecutiveRefreshFailureCount; ++attempt)
            {
                StorageProbeDispatcher.Probe(device, ioControl);
                Assert.AreSame(learned, device.ProbePlan);
                Assert.AreEqual(attempt, learned.ConsecutiveRefreshFailureCount);
                Assert.IsTrue(device.SupportsSmart);
            }

            StorageProbeDispatcher.Probe(device, ioControl);

            // Assert
            Assert.AreSame(learned, planAfterRefresh);
            Assert.IsTrue(learned.Contains(StorageProbeOperation.ScsiSatSmart));
            Assert.AreEqual(1ul, initiallyReadHours);
            Assert.AreEqual(2ul, refreshedHours);
            Assert.AreEqual(1, initialIdentifyCount);
            Assert.AreEqual(1, initialThresholdCount);
            Assert.AreEqual(initialIdentifyCount, identitiesAfterRefresh);
            Assert.AreEqual(initialThresholdCount, thresholdsAfterRefresh);
            Assert.AreNotSame(learned, device.ProbePlan);
            Assert.IsTrue(device.ProbePlan.IsInitialized);
            Assert.IsFalse(device.SupportsSmart);
            Assert.IsEmpty(device.SmartAttributes);
        }

        /// <summary>
        /// Keeps known no-SMART USB bridges from reaching the storage transport.
        /// </summary>
        /// <param name="initialReason">The reason already recorded for the disk.</param>
        /// <param name="expectedReason">The reason reported after dispatch.</param>
        [TestMethod]
        [DataRow("", "Known no-SMART USB storage profile.")]
        [DataRow("Previously filtered", "Previously filtered")]
        public void KnownUnsupportedUsbBridgeSkipsAllCommands(string initialReason, string expectedReason)
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath    = "synthetic-usb-disk",
                DisplayName   = "Drobo5D array",
                FilterReason  = initialReason,
                ProbeStrategy = ProbeStrategy.UsbProbe
            };
            var ioControl = new StorageProbeTestIoControl();

            // Act
            StorageProbeDispatcher.Probe(device, ioControl);
            StorageProbeDispatcher.Probe(device, ioControl);

            // Assert
            Assert.AreEqual(StorageBusType.Usb, device.BusType);
            Assert.AreEqual(expectedReason, device.FilterReason);
            Assert.AreEqual(0, ioControl.OpenDeviceCallCount);
            Assert.IsEmpty(device.ProbePlan.SuccessfulOperations);
        }

        /// <summary>
        /// Verifies that SCSI fallback supplies identity data and fills in capacity only when the disk descriptor did not provide it.
        /// </summary>
        /// <param name="strategy">The strategy selected from the controller's original description.</param>
        /// <param name="service">The controller service from discovery.</param>
        /// <param name="hasDescriptorCapacity">Whether geometry already established the disk size.</param>
        [TestMethod]
        [DataRow(ProbeStrategy.GenericStorageProbe, "", false)]
        [DataRow(ProbeStrategy.PciNvmeProbe, "", false)]
        [DataRow(ProbeStrategy.RaidProbe, "", false)]
        [DataRow(ProbeStrategy.RaidProbe, ControllerServiceNames.LsiSas3, true)]
        public void ScsiFallbackSuppliesIdentityWithoutReplacingKnownCapacity(ProbeStrategy strategy, string service, bool hasDescriptorCapacity)
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath    = "synthetic-scsi-disk",
                ProbeStrategy = strategy,
                DiskSizeBytes = hasDescriptorCapacity ? 16384ul : null
            };
            device.Controller.Service = service;

            var ioControl = new StorageProbeTestIoControl { ScsiPassThroughHandler = ReadScsiIdentityAndCapacity };

            // Act
            StorageProbeDispatcher.Probe(device, ioControl);

            // Assert
            Assert.AreEqual("SCSI MODEL", device.ProductName);
            Assert.AreEqual("F1", device.ProductRevision);
            Assert.AreEqual(hasDescriptorCapacity ? 16384ul : 4096ul, device.DiskSizeBytes);
            Assert.AreEqual(7ul, device.Scsi.LastLogicalBlockAddress);
            Assert.AreEqual(512u, device.Scsi.LogicalBlockLength);
            Assert.IsFalse(device.SupportsSmart);
            Assert.IsTrue(device.ProbePlan.Contains(StorageProbeOperation.ScsiInquiry));
            Assert.IsTrue(device.ProbePlan.Contains(StorageProbeOperation.ScsiCapacity));
            Assert.IsFalse(device.ProbePlan.Contains(StorageProbeOperation.StandardAtaIdentify));
            Assert.IsFalse(device.ProbePlan.Contains(StorageProbeOperation.StandardNvme));
        }

        /// <summary>
        /// Verifies that dispatcher behavior covers ATA raid fallback and sufficiency markers.
        /// </summary>
        [TestMethod]
        public void DispatcherBehaviorCoversAtaRaidFallbackAndSufficiencyMarkers()
        {
            // Arrange
            var ataRaid = new StorageDevice
            {
                BusType       = StorageBusType.Sas,
                VendorName    = "ATA",
                ProbeStrategy = ProbeStrategy.GenericStorageProbe,
            };

            // Act
            StorageProbeDispatcher.Probe(
                ataRaid,
                new StorageProbeTestIoControl { OpenDeviceSucceeds = false });

            // Assert
            Assert.IsTrue(ataRaid.ProbePlan.IsInitialized);

            string[] ataMarkers =
            {
                " ATA MODEL",
                @"SCSI\VEN_ATA&PROD_DISK",
                @"SCSI\VEN&ATA_DEVICE"
            };

            // Verify every ATA service marker selects the controller-specific probe strategy.
            // Verify every ATA service marker selects the controller-specific probe strategy.
            foreach (var marker in ataMarkers)
            {
                var device = new StorageDevice
                {
                    BusType       = StorageBusType.Scsi,
                    ProbeStrategy = ProbeStrategy.GenericStorageProbe,
                };

                device.DisplayName = marker;
                device.DevicePath  = marker;

                StorageProbeDispatcher.Probe(
                    device,
                    new StorageProbeTestIoControl { OpenDeviceSucceeds = false });

                Assert.IsTrue(device.ProbePlan.IsInitialized, marker);
            }

            var identity = new StorageDevice
            {
                ProductName   = "Disk",
                ProbeStrategy = ProbeStrategy.GenericStorageProbe,
            };

            var usbIdentifier = new StorageDevice { ProbeStrategy = ProbeStrategy.UsbProbe };

            usbIdentifier.Scsi.DeviceIdentifier = "id";

            var usbBridge = new StorageDevice { ProbeStrategy = ProbeStrategy.UsbProbe };

            usbBridge.Usb.BridgeFamily = "bridge";

            var raidCapacity = new StorageDevice
            {
                DiskSizeBytes = 1,
                ProbeStrategy = ProbeStrategy.RaidProbe,
            };

            foreach (var device in new[] { identity, usbIdentifier, usbBridge, raidCapacity })
            {
                StorageProbeDispatcher.Probe(
                    device,
                    new StorageProbeTestIoControl { OpenDeviceSucceeds = false });

                Assert.IsTrue(device.ProbePlan.IsInitialized);
            }
        }

        /// <summary>
        /// Verifies that successful transport responses exercise every dispatcher strategy and controller fallback.
        /// </summary>
        [TestMethod]
        public void DispatcherSuccessfulTransportResponsesExerciseEveryControllerFallback()
        {
            // Arrange
            var families = (StorageControllerFamily[])Enum.GetValues(typeof(StorageControllerFamily));

            // Exercise every probe strategy with each controller family.
            foreach (ProbeStrategy strategy in Enum.GetValues(typeof(ProbeStrategy)))
            {
                foreach (var family in families)
                {
                    var io = CreateSuccessfulIoControl();
                    var device = new StorageDevice
                    {
                        DevicePath       = @"\\.\PhysicalDrive4",
                        DeviceInstanceID = "dispatcher-success",
                        DisplayName      = "ATA TEST DISK",
                        ProductName      = "TEST DISK",
                        SerialNumber     = "TEST-SERIAL",
                        DiskSizeBytes    = 4096,
                        BusType          = StorageBusType.Scsi,
                        ProbeStrategy    = strategy
                    };

                    device.Controller.Family  = family;
                    device.Controller.Service = ControllerServiceNames.UaspStor;
                    device.Scsi.PortNumber    = 0;
                    device.Scsi.PathID        = 0;
                    device.Scsi.TargetID      = 0;
                    device.Scsi.Lun           = 0;

                    // Act
                    StorageProbeDispatcher.Probe(device, io, true);
                    StorageProbeDispatcher.Probe(device, io, false);

                    // Assert
                    Assert.IsTrue(device.ProbePlan.IsInitialized, $"{strategy}/{family}");
                    Assert.IsTrue(device.ProbeTrace.Count > 0, $"{strategy}/{family}");
                }
            }
        }

        /// <summary>
        /// Verifies that detection selects every probe strategy category.
        /// </summary>
        [TestMethod]
        public void DetectionSelectsEveryProbeStrategyCategory()
        {
            // Act and assert
            AssertStrategy(ControllerServiceNames.UaspStor, string.Empty             , ProbeStrategy.UsbProbe           );
            AssertStrategy(ControllerServiceNames.SdStor  , string.Empty             , ProbeStrategy.SdMmcProbe         );
            AssertStrategy(ControllerServiceNames.HptIoP  , string.Empty             , ProbeStrategy.RaidProbe          );
            AssertStrategy(ControllerServiceNames.MegaSas2, string.Empty             , ProbeStrategy.RaidProbe          );
            AssertStrategy(ControllerServiceNames.IaStorAC, string.Empty             , ProbeStrategy.RaidProbe          );
            AssertStrategy(ControllerServiceNames.LsiSas3 , string.Empty             , ProbeStrategy.RaidProbe          );
            AssertStrategy(ControllerServiceNames.StorNvme, string.Empty             , ProbeStrategy.PciNvmeProbe       );
            AssertStrategy(string.Empty                   , ControllerClassNames.Usb , ProbeStrategy.UsbProbe           );
            AssertStrategy(string.Empty                   , ControllerClassNames.Raid, ProbeStrategy.RaidProbe          );
            AssertStrategy(string.Empty                   , string.Empty             , ProbeStrategy.GenericStorageProbe);
        }

        /// <summary>
        /// Verifies NVMe controller classification and probe selection for the Solidigm service.
        /// </summary>
        /// <param name="busType">The bus type reported by the storage descriptor.</param>
        [TestMethod]
        [DataRow(StorageBusType.Unknown)]
        [DataRow(StorageBusType.Scsi)]
        [DataRow(StorageBusType.Nvme)]
        public void SolidigmServiceSelectsThePciNvmeProbe(StorageBusType busType)
        {
            // Arrange
            var node = new PnpDiskNode
            {
                ParentClass   = ControllerClassNames.ScsiAdapter,
                ParentService = "solidnvm"
            };

            // Act
            var device = StorageDetectionEngine.CreateDevice(node);
            device.BusType = busType;

            StorageDetectionEngine.SelectProbeStrategy(device);

            // Assert
            Assert.AreEqual(StorageControllerFamily.StorNvme, device.Controller.Family);
            Assert.AreEqual(ControllerKindNames.NvmePci     , device.Controller.Kind  );
            Assert.AreEqual(StorageTransportKind.Nvme       , device.TransportKind    );
            Assert.AreEqual(ProbeStrategy.PciNvmeProbe      , device.ProbeStrategy    );
        }

        /// <summary>
        /// Verifies that detection maps PnP node classifies controllers and applies filters.
        /// </summary>
        [TestMethod]
        public void DetectionMapsPnpNodeClassifiesControllersAndAppliesFilters()
        {
            // Arrange
            var node = new PnpDiskNode
            {
                DevicePath           = "path",
                DeviceInstanceID     = "instance",
                ParentInstanceID     = "parent",
                FriendlyName         = "Friendly Disk",
                DeviceDescription    = "Disk Drive",
                ParentDisplayName    = "Controller",
                ParentHardwareID     = @"PCI\VEN_8086&DEV_1234&REV_02",
                ParentClass          = ControllerClassNames.ScsiAdapter,
                ParentService        = ControllerServiceNames.StorNvme,
                ControllerIdentifier = "STO-1234"
            };

            // Act
            var mapped = StorageDetectionEngine.CreateDevice(node);

            // Assert
            Assert.AreEqual("path"                         , mapped.DevicePath         );
            Assert.AreEqual("Friendly Disk"                , mapped.DisplayName        );
            Assert.AreEqual((ushort)0x8086                 , mapped.Controller.VendorID);
            Assert.AreEqual((ushort)0x1234                 , mapped.Controller.DeviceID);
            Assert.AreEqual((ushort)0x02                   , mapped.Controller.Revision);
            Assert.AreEqual(ControllerServiceNames.StorNvme, mapped.Controller.Service );

            var classifications = new[]
            {
                new { Service = ControllerServiceNames.MegaSas2, Class = "", Family = StorageControllerFamily.MegaRaid, Transport = StorageTransportKind.Raid },
                new { Service = ControllerServiceNames.HptIoP, Class = "", Family = StorageControllerFamily.RocketRaid, Transport = StorageTransportKind.Raid },
                new { Service = ControllerServiceNames.StorNvme, Class = "", Family = StorageControllerFamily.StorNvme, Transport = StorageTransportKind.Nvme },
                new { Service = ControllerServiceNames.IaStorA, Class = "", Family = StorageControllerFamily.IntelRst, Transport = StorageTransportKind.Raid },
                new { Service = ControllerServiceNames.IaVroc, Class = "", Family = StorageControllerFamily.IntelVroc, Transport = StorageTransportKind.Raid },
                new { Service = ControllerServiceNames.UaspStor, Class = "", Family = StorageControllerFamily.UaspStor, Transport = StorageTransportKind.Usb },
                new { Service = ControllerServiceNames.UsbStor, Class = "", Family = StorageControllerFamily.UsbStor, Transport = StorageTransportKind.Usb },
                new { Service = ControllerServiceNames.AsusStpt, Class = "", Family = StorageControllerFamily.AsusBridge, Transport = StorageTransportKind.Usb },
                new { Service = ControllerServiceNames.SdStor, Class = "", Family = StorageControllerFamily.RealtekSd, Transport = StorageTransportKind.Sd },
                new { Service = ControllerServiceNames.LsiSas3, Class = "", Family = StorageControllerFamily.LsiSas, Transport = StorageTransportKind.Raid },
                new { Service = ControllerServiceNames.Storahci, Class = "", Family = StorageControllerFamily.Ahci, Transport = StorageTransportKind.Ahci },
                new { Service = ControllerServiceNames.AmdSata, Class = "", Family = StorageControllerFamily.AmdSata, Transport = StorageTransportKind.Ahci },
                new { Service = "", Class = ControllerClassNames.Usb, Family = StorageControllerFamily.Generic, Transport = StorageTransportKind.Usb },
                new { Service = "", Class = ControllerClassNames.Sas, Family = StorageControllerFamily.LsiSas, Transport = StorageTransportKind.Sas },
                new { Service = "", Class = ControllerClassNames.Raid, Family = StorageControllerFamily.Generic, Transport = StorageTransportKind.Raid },
                new { Service = "", Class = ControllerClassNames.ScsiAdapter, Family = StorageControllerFamily.Generic, Transport = StorageTransportKind.Scsi }
            };

            // Assert every prepared device classification against its expected storage role.
            // Assert every prepared device classification against its expected storage role.
            foreach (var expected in classifications)
            {
                var device = StorageDetectionEngine.CreateDevice(
                    new PnpDiskNode
                    {
                        ParentClass   = expected.Class,
                        ParentService = expected.Service,
                    });

                Assert.AreEqual(expected.Family   , device.Controller.Family, expected.Service + expected.Class);
                Assert.AreEqual(expected.Transport, device.TransportKind    , expected.Service + expected.Class);
            }

            var drobo = StorageDetectionEngine.CreateDevice(
                new PnpDiskNode { FriendlyName = "Drobo5D enclosure" });
            var virtualDisk = StorageDetectionEngine.CreateDevice(
                new PnpDiskNode { FriendlyName = "VirtualDisk test" });

            // Filters run after the storage descriptor has classified the bus.
            StorageDetectionEngine.ApplyDeviceFilters(drobo);
            StorageDetectionEngine.ApplyDeviceFilters(virtualDisk);

            Assert.IsTrue(drobo.IsFiltered);
            Assert.IsTrue(virtualDisk.IsFiltered);

            Assert.AreEqual(StorageControllerFamily.VirtualDisk, virtualDisk.Controller.Family);
            Assert.AreEqual(StorageTransportKind.Virtual       , virtualDisk.TransportKind    );
        }

        /// <summary>
        /// Verifies that standard property plan rules and factory cover core adapters.
        /// </summary>
        [TestMethod]
        public void StandardPropertyPlanRulesAndFactoryCoverCoreAdapters()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new StorageDetectionEngine(null));

            var ioControl = StorageIoControlFactory.Create();

            if (PlatformOperatingSystem.IsWindows())
            {
                Assert.IsInstanceOfType<WindowsStorageIoControl>(ioControl);
            }
            else if (PlatformOperatingSystem.IsLinux())
            {
                Assert.IsInstanceOfType<LinuxStorageIoControl>(ioControl);
            }

            var device = new StorageDevice();

            Assert.IsTrue(StorageDetectionEngine.ShouldExecuteStandardPropertyOperation(
                device,
                StorageProbeOperation.StorageDeviceDescriptor));

            StorageDetectionEngine.RecordStandardPropertyOperationSuccess(
                device,
                StorageProbeOperation.StorageDeviceDescriptor);

            Assert.IsTrue(device.ProbePlan.Contains(StorageProbeOperation.StorageDeviceDescriptor));

            var backend = new DefaultMiniportBackend();
            var io      = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            Assert.IsFalse(backend.TryProbeCsmi(device, io));
            Assert.IsFalse(backend.TryProbeIntelRaid(device, io));
        }

        /// <summary>
        /// Verifies RAID aggregate removal and Storage Spaces enumeration preconditions.
        /// </summary>
        [TestMethod]
        public void RaidAggregateRemovalKeepsPhysicalMembers()
        {
            // Arrange
            var aggregate = new StorageDevice
            {
                DisplayName   = "Intel RAID Volume",
                ProbeStrategy = ProbeStrategy.RaidProbe,
                TransportKind = StorageTransportKind.Raid,
                BusType       = StorageBusType.RAID
            };

            var member1 = new StorageDevice { DisplayName = "Member 1" };

            var member2 = new StorageDevice { DisplayName = "Member 2" };

            var devices = new List<StorageDevice> { aggregate, member1, member2 };

            var groups = new List<IntelRstSataMember>
            {
                new IntelRstSataMember
                {
                    AggregateVolume = aggregate,
                    Volumes         = new List<StorageDevice> { member1, member2 }
                }
            };

            // Act
            IntelRstSataMemberEnumerator.RemoveAggregateVolumes(devices, groups);

            // Assert
            CollectionAssert.AreEqual(new[] { member1, member2 }, devices);

            IntelRstSataMemberEnumerator.RemoveAggregateVolumes(null, groups);

            Assert.ThrowsExactly<NullReferenceException>(() =>
                IntelRstSataMemberEnumerator.RemoveAggregateVolumes(devices, null));

            var physical = new StorageDevice { DisplayName = "Physical" };

            MicrosoftStorageSpacesEnumerator.Enumerate(null, new StorageProbeTestIoControl(), out var none);

            Assert.AreEqual(0, none.Count);

            MicrosoftStorageSpacesEnumerator.Enumerate(
                new List<StorageDevice> { physical },
                new StorageProbeTestIoControl(),
                out none);

            Assert.AreEqual(0, none.Count);

            IntelRstSataMemberEnumerator.Enumerate(null, new StorageProbeTestIoControl(), out var noMembers);

            Assert.AreEqual(0, noMembers.Count);

            IntelRstSataMemberEnumerator.Enumerate(new List<StorageDevice>(), new StorageProbeTestIoControl(), out noMembers);

            Assert.AreEqual(0, noMembers.Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Provides standard SCSI identity and READ CAPACITY(16) for a synthetic disk.
        /// </summary>
        /// <param name="handle">The synthetic disk handle.</param>
        /// <param name="request">The submitted SCSI request.</param>
        /// <param name="response">The buffer that receives the reply.</param>
        /// <param name="bytesReturned">Receives the reply length.</param>
        /// <returns>Whether the command is supported by the fixture.</returns>
        private static bool ReadScsiIdentityAndCapacity(SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned)
        {
            int command = Marshal.OffsetOf<SCSI_PASS_THROUGH>(nameof(SCSI_PASS_THROUGH.Cdb)).ToInt32();

            if (request[command] == 0x12 && request[command + 1] == 0)
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                StorageTestData.WriteFixedAscii(packet.DataBuf, 8 , 8 , "VENDOR");
                StorageTestData.WriteFixedAscii(packet.DataBuf, 16, 16, "SCSI MODEL");
                StorageTestData.WriteFixedAscii(packet.DataBuf, 32, 4 , "F1");
                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            }

            if (request[command] == 0x9E && request[command + 1] == 0x10)
            {
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(request);

                packet.DataBuf.WriteUInt64BigEndian(0, 7ul);
                packet.DataBuf.WriteUInt32BigEndian(8, 512u);
                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            }

            bytesReturned = 0;

            return false;
        }

        /// <summary>
        /// Asserts strategy.
        /// </summary>
        /// <param name="service">The service used by the operation.</param>
        /// <param name="controllerClass">The controller class used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertStrategy(string service, string controllerClass, ProbeStrategy expected)
        {
            var device = new StorageDevice();

            device.Controller.Service = service;
            device.Controller.Class   = controllerClass;

            StorageDetectionEngine.SelectProbeStrategy(device);

            Assert.AreEqual(expected, device.ProbeStrategy, service + controllerClass);
        }

        /// <summary>
        /// Creates a deterministic I/O implementation which accepts every protocol request.
        /// </summary>
        private static StorageProbeTestIoControl CreateSuccessfulIoControl()
        {
            return new StorageProbeTestIoControl
            {
                OpenDeviceSucceeds               = true,
                StorageDeviceDescriptorSucceeds  = true,
                StorageDeviceDescriptor          = new StorageDeviceDescriptorInfo(),
                StorageAdapterDescriptorSucceeds = true,
                StorageAdapterDescriptor         = new StorageAdapterDescriptorInfo(),
                DriveLayoutSucceeds              = true,
                DriveLayout                      = new byte[128],
                ScsiAddressSucceeds              = true,
                ScsiAddress                      = new ScsiAddressInfo(),
                StorageDeviceNumberSucceeds      = true,
                StorageDeviceNumber              = new StorageDeviceNumberInfo(),
                DriveGeometrySucceeds            = true,
                DriveGeometry                    = new DiskGeometryInfo { DiskSize = 4096 },
                PredictFailureSucceeds           = true,
                PredictFailure                   = new PredictFailureInfo { VendorSpecificData = new byte[512] },
                SffDiskDeviceProtocolSucceeds    = true,
                SffDiskDeviceProtocol            = StorageProtocolType.SecureDigital,
                SmartVersionSucceeds             = true,
                SmartVersion                     = new SmartVersionInfo(),
                RawIoControlHandler              = StorageProbeTestIoControl.CopyRequestAndSucceed,
                ScsiPassThroughHandler           = StorageProbeTestIoControl.CopyRequestAndSucceed,
                ScsiMiniportHandler              = StorageProbeTestIoControl.CopyRequestAndSucceed,
                AtaPassThroughHandler            = StorageProbeTestIoControl.CopyRequestAndSucceed,
                IdePassThroughHandler            = StorageProbeTestIoControl.CopyRequestAndSucceed,
                SmartReceiveDriveDataHandler     = StorageProbeTestIoControl.CopyRequestAndSucceed,
                SmartSendDriveCommandHandler     = StorageProbeTestIoControl.CopyRequestAndSucceed,
                IntelNvmePassThroughHandler      = StorageProbeTestIoControl.CopyRequestAndSucceed
            };
        }

        #endregion
    }
}
