// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies the behavior of storage refresh.
    /// </summary>
    [TestClass]
    public class StorageRefreshTests
    {
        #region Public

        /// <summary>
        /// Verifies that refresh API SMART data overloads reject null device.
        /// </summary>
        [TestMethod]
        public void RefreshApiSmartDataOverloadsRejectNullDevice()
        {
            // Arrange
            Func<StorageDevice, bool, bool> refreshWithSmartData           = Storage.Refresh;
            Func<StorageDevice, bool, bool, bool, bool> refreshWithOptions = Storage.Refresh;

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => refreshWithSmartData(null, false));
            Assert.ThrowsExactly<ArgumentNullException>(() => refreshWithOptions(null, false, false, false));
        }

        /// <summary>
        /// Verifies that standard property refresh skips SMART operations when disabled.
        /// </summary>
        [TestMethod]
        public void StandardPropertyRefreshSkipsSmartOperationsWhenDisabled()
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath               = @"\\?\PhysicalDrive42",
                SupportsSmart            = true,
                SmartVersionRaw          = 0x1234,
                PredictsFailure          = false,
                PredictFailureVendorData = new byte[] { 1, 2, 3 }
            };

            var ioControl = new CountingStorageIoControl();

            // Act
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl, false);

            // Assert
            Assert.AreEqual(1                , ioControl.OpenDeviceCount                     );
            Assert.AreEqual(1                , ioControl.StorageDeviceDescriptorCount        );
            Assert.AreEqual(0                , ioControl.SmartVersionCount                   );
            Assert.AreEqual(0                , ioControl.PredictFailureCount                 );
            Assert.AreEqual("Updated Product", device.ProductName                            );
            Assert.AreEqual((uint)42         , device.StorageDeviceNumber.GetValueOrDefault());
            Assert.AreEqual((ulong)4096      , device.DiskSizeBytes.GetValueOrDefault()      );

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual((uint)0x1234, device.SmartVersionRaw);

            Assert.IsFalse(device.PredictsFailure.GetValueOrDefault());

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, device.PredictFailureVendorData);
        }

        /// <summary>
        /// Verifies that standard property refresh includes SMART operations by default.
        /// </summary>
        [TestMethod]
        public void StandardPropertyRefreshIncludesSmartOperationsByDefault()
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath = @"\\?\PhysicalDrive42"
            };

            var ioControl = new CountingStorageIoControl();

            // Act
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl);

            // Assert
            Assert.AreEqual(1, ioControl.SmartVersionCount  );
            Assert.AreEqual(1, ioControl.PredictFailureCount);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual((uint)0x5678, device.SmartVersionRaw);

            Assert.IsTrue(device.PredictsFailure.GetValueOrDefault());

            CollectionAssert.AreEqual(new byte[] { 4, 5, 6 }, device.PredictFailureVendorData);
        }

        /// <summary>
        /// Verifies that a Storage Spaces disk stays visible. Refresh skips physical SMART and protocol reads.
        /// </summary>
        [TestMethod]
        public void StorageSpaceUsesOnlyStandardVirtualDiskProperties()
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath  = @"\\?\synthetic-storage-space",
                DisplayName = "Virtual Disk",
                IsRemovable = true
            };
            device.Controller.Service = "stornvme";
            var ioControl = new CountingStorageIoControl { DescriptorBusType = StorageBusType.Spaces };

            // Act
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl);
            StorageDetectionEngine.ApplyDeviceFilters(device);
            StorageDetectionEngine.SelectProbeStrategy(device);
            StorageProbeDispatcher.Probe(device, ioControl);
            StorageProbeDispatcher.Probe(device, ioControl, false);

            // Assert
            Assert.AreEqual(StorageBusType.Spaces, device.BusType);

            Assert.IsFalse(device.IsFiltered);

            Assert.AreEqual(StorageTransportKind.Virtual, device.TransportKind);
            Assert.AreEqual(ProbeStrategy.None, device.ProbeStrategy);
            Assert.AreEqual((uint)42, device.StorageDeviceNumber);
            Assert.AreEqual((ulong)4096, device.DiskSizeBytes);
            Assert.AreEqual(4, ioControl.TotalIoCount);
            Assert.AreEqual(0, ioControl.SmartVersionCount);
            Assert.AreEqual(0, ioControl.PredictFailureCount);
            Assert.IsFalse(device.SupportsSmart);
            Assert.IsNull(device.PredictsFailure);
            Assert.IsFalse(StorageMediaPresenceMonitor.IsMediaWatchCandidate(device));
        }

        /// <summary>
        /// Verifies Storage Spaces classification with an unspecified bus descriptor.
        /// </summary>
        [TestMethod]
        public void StorageSpaceClassificationSurvivesUnknownDescriptorBusType()
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath = @"\\?\synthetic-storage-space",
                BusType    = StorageBusType.Spaces
            };
            var ioControl = new CountingStorageIoControl { DescriptorBusType = StorageBusType.Unknown };

            // Act
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl);

            // Assert
            Assert.AreEqual(StorageBusType.Spaces, device.BusType);
            Assert.AreEqual(4, ioControl.TotalIoCount);
            Assert.AreEqual(0, ioControl.SmartVersionCount);
            Assert.AreEqual(0, ioControl.PredictFailureCount);
        }

        /// <summary>
        /// Verifies that card protocol detection updates the transport metadata. The SCSI address is preserved.
        /// </summary>
        /// <param name="protocol">The card's reported protocol.</param>
        /// <param name="transport">The resulting transport kind.</param>
        /// <param name="protocolName">The resulting user-facing protocol name.</param>
        [TestMethod]
        [DataRow(StorageProtocolType.MultiMediaCard, StorageTransportKind.Mmc, StorageTextConstants.Mmc)]
        [DataRow(StorageProtocolType.SecureDigital, StorageTransportKind.Sd, StorageTextConstants.Sd)]
        public void CardProtocolUpdatesTransportAndLearnsSuccessfulStandardQueries(StorageProtocolType protocol, StorageTransportKind transport, string protocolName)
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath    = "synthetic-card",
                TransportKind = StorageTransportKind.Sd
            };
            var ioControl = new StorageProbeTestIoControl
            {
                StorageAdapterDescriptorSucceeds = true,
                StorageAdapterDescriptor         = new StorageAdapterDescriptorInfo { BusType = StorageBusType.Sd },
                ScsiAddressSucceeds               = true,
                ScsiAddress                       = new ScsiAddressInfo { PortNumber = 2, PathID = 3, TargetID = 4, Lun = 5 },
                SffDiskDeviceProtocolSucceeds     = true,
                SffDiskDeviceProtocol             = protocol
            };

            // Act
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl, false);

            // Assert
            Assert.AreEqual(StorageBusType.Sd, device.BusType);
            Assert.AreEqual(transport, device.TransportKind);
            Assert.AreEqual(protocol, device.SdProtocolType);
            Assert.AreEqual(protocolName, device.SdProtocolName);
            Assert.AreEqual((byte)2, device.Scsi.PortNumber);
            Assert.AreEqual((byte)3, device.Scsi.PathID);
            Assert.AreEqual((byte)4, device.Scsi.TargetID);
            Assert.AreEqual((byte)5, device.Scsi.Lun);
            CollectionAssert.AreEquivalent(
                new[] { StorageProbeOperation.StorageAdapterDescriptor, StorageProbeOperation.ScsiAddress, StorageProbeOperation.SffDiskDeviceProtocol },
                device.ProbePlan.SuccessfulOperations.ToArray());
        }

        /// <summary>
        /// Verifies that a matching probe plan avoids reopening the device. A path change invalidates the plan.
        /// </summary>
        [TestMethod]
        public void StandardPropertyRefreshRetriesWhenTheLearnedPathChanges()
        {
            // Arrange
            var device = new StorageDevice { DevicePath = "original-slot" };
            var plan   = StorageProbePlan.CreateForFullProbe(device);
            plan.RecordSuccess(StorageProbeOperation.ScsiInquiry);
            plan.IsInitialized = true;
            device.ProbePlan   = plan;

            var ioControl = new StorageProbeTestIoControl { StorageDeviceNumberSucceeds = true, StorageDeviceNumber = new StorageDeviceNumberInfo { DeviceNumber = 42 } };

            // Act
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl, false);
            var openedOriginalSlot = ioControl.OpenDeviceCallCount;

            device.DevicePath = "replacement-slot";
            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl, false);

            // Assert
            Assert.AreEqual(0, openedOriginalSlot);
            Assert.AreEqual(1, ioControl.OpenDeviceCallCount);
            Assert.AreEqual("replacement-slot", ioControl.LastOpenedPath);
            Assert.AreEqual(42u, device.StorageDeviceNumber);
            CollectionAssert.AreEqual(new[] { StorageProbeOperation.ScsiInquiry }, plan.SuccessfulOperations.ToArray());
        }

        /// <summary>
        /// Verifies that probe refresh skips SMART operations and preserves SMART state when disabled.
        /// </summary>
        [TestMethod]
        public void Probe_RefreshSkipsSmartOperationsAndPreservesSmartStateWhenDisabled()
        {
            // Arrange
            var device = new StorageDevice
            {
                DevicePath               = @"\\?\PhysicalDrive42",
                ProbeStrategy            = ProbeStrategy.GenericStorageProbe,
                SupportsSmart            = true,
                SmartVersionRaw          = 0x1234,
                PredictsFailure          = false,
                PredictFailureVendorData = new byte[] { 1, 2, 3 },
                SmartAttributeProfile    = SmartAttributeProfile.Smart,
                SmartAttributes = new List<SmartAttributeEntry>
                {
                    new SmartAttributeEntry
                    {
                        ID             = 0xC2,
                        RawValue       = 33,
                        CurrentValue   = 67,
                        WorstValue     = 65,
                        ThresholdValue = 0
                    }
                }
            };

            var probePlan = StorageProbePlan.CreateForFullProbe(device);

            probePlan.RecordSuccess(StorageProbeOperation.AtaSmart);

            probePlan.ConsecutiveRefreshFailureCount = 2;
            probePlan.IsInitialized                  = true;
            device.ProbePlan                         = probePlan;

            var ioControl = new CountingStorageIoControl();

            // Act
            StorageProbeDispatcher.Probe(device, ioControl, false);

            // Assert
            Assert.AreEqual(0, ioControl.TotalIoCount);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual((uint)0x1234, device.SmartVersionRaw);

            Assert.IsFalse(device.PredictsFailure.GetValueOrDefault());

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, device.PredictFailureVendorData);

            Assert.AreEqual(SmartAttributeProfile.Smart, device.SmartAttributeProfile                   );
            Assert.AreEqual(1                          , device.SmartAttributes.Count                   );
            Assert.AreEqual((ulong)33                  , device.SmartAttributes[0].RawValue             );
            Assert.AreEqual(2                          , device.ProbePlan.ConsecutiveRefreshFailureCount);

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("SMART data refresh skipped by caller", StringComparison.Ordinal)));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the counting storage I/O control implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class CountingStorageIoControl : IStorageIoControl
        {
            #region Properties

            /// <summary>
            /// Gets or sets the bus type returned by the synthetic descriptor.
            /// </summary>
            public StorageBusType DescriptorBusType { get; set; } = StorageBusType.Sata;

            /// <summary>
            /// Gets or sets the open device count.
            /// </summary>
            public int OpenDeviceCount { get; private set; }

            /// <summary>
            /// Gets or sets the storage device descriptor count.
            /// </summary>
            public int StorageDeviceDescriptorCount { get; private set; }

            /// <summary>
            /// Gets or sets the SMART version count.
            /// </summary>
            public int SmartVersionCount { get; private set; }

            /// <summary>
            /// Gets or sets the predict failure count.
            /// </summary>
            public int PredictFailureCount { get; private set; }

            /// <summary>
            /// Gets or sets the total I/O count.
            /// </summary>
            public int TotalIoCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public SafeFileHandle OpenDevice(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes)
            {
                ++OpenDeviceCount;
                ++TotalIoCount;

                return new SafeFileHandle(new IntPtr(1), false);
            }

            /// <inheritdoc/>
            public bool SendRawIoControl(SafeFileHandle handle, uint ioControlCode, byte[] inBuffer, byte[] outBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetStorageDeviceDescriptor(SafeFileHandle handle, out StorageDeviceDescriptorInfo descriptor)
            {
                ++StorageDeviceDescriptorCount;
                ++TotalIoCount;
                descriptor = new StorageDeviceDescriptorInfo
                {
                    VendorID        = "Updated Vendor",
                    ProductID       = "Updated Product",
                    ProductRevision = "1.0",
                    SerialNumber    = "UPDATED-SERIAL",
                    BusType         = DescriptorBusType
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryGetStorageAdapterDescriptor(SafeFileHandle handle, out StorageAdapterDescriptorInfo descriptor)
            {
                ++TotalIoCount;
                descriptor = new StorageAdapterDescriptorInfo
                {
                    BusType = StorageBusType.Sata
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryGetDriveLayout(SafeFileHandle handle, out byte[] rawLayout)
            {
                ++TotalIoCount;
                rawLayout = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetScsiAddress(SafeFileHandle handle, out ScsiAddressInfo scsiAddress)
            {
                ++TotalIoCount;
                scsiAddress = new ScsiAddressInfo
                {
                    PortNumber = 1,
                    PathID     = 2,
                    TargetID   = 3,
                    Lun        = 4
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryGetStorageDeviceNumber(SafeFileHandle handle, out StorageDeviceNumberInfo info)
            {
                ++TotalIoCount;
                info = new StorageDeviceNumberInfo
                {
                    DeviceNumber = 42
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryGetDriveGeometryEx(SafeFileHandle handle, out DiskGeometryInfo info)
            {
                ++TotalIoCount;
                info = new DiskGeometryInfo
                {
                    DiskSize = 4096
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryGetPredictFailure(SafeFileHandle handle, out PredictFailureInfo info)
            {
                ++PredictFailureCount;
                ++TotalIoCount;
                info = new PredictFailureInfo
                {
                    PredictsFailure    = true,
                    VendorSpecificData = new byte[] { 4, 5, 6 }
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryGetSffDiskDeviceProtocol(SafeFileHandle handle, out StorageProtocolType protocolType)
            {
                ++TotalIoCount;
                protocolType = StorageProtocolType.Unknown;

                return false;
            }

            /// <inheritdoc/>
            public bool TryGetSmartVersion(SafeFileHandle handle, out SmartVersionInfo info)
            {
                ++SmartVersionCount;
                ++TotalIoCount;
                info = new SmartVersionInfo
                {
                    Capabilities = 0x5678
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryScsiPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryScsiMiniport(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryAtaPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryIdePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TrySmartReceiveDriveData(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TrySmartSendDriveCommand(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryIntelNvmePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
            {
                ++TotalIoCount;
                bytesReturned = 0;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
