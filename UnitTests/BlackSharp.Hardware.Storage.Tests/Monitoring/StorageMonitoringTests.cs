// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;

namespace BlackSharp.Hardware.Storage.Tests.Monitoring
{
    /// <summary>
    /// Verifies the behavior of storage monitoring.
    /// </summary>
    [TestClass]
    public sealed class StorageMonitoringTests
    {
        #region Public

        /// <summary>
        /// Verifies that stable key uses documented identity precedence and normalization.
        /// </summary>
        [TestMethod]
        public void StableKeyUsesDocumentedIdentityPrecedenceAndNormalization()
        {
            // Arrange
            var device = new StorageDevice
            {
                DeviceInstanceID    = " instance-id ",
                StorageDeviceNumber = 7,
                SerialNumber        = " serial ",
                ProductName         = " model ",
                DevicePath          = " path ",
                AlternateDevicePath = " alternate ",
            };

            // Act and assert
            Assert.AreEqual("INSTANCE:INSTANCE-ID", StorageDeviceIdentityMatcher.GetStableKey(device));

            device.DeviceInstanceID = string.Empty;

            Assert.AreEqual("DISK:7", StorageDeviceIdentityMatcher.GetStableKey(device));

            device.StorageDeviceNumber = null;

            Assert.AreEqual("SERIAL:SERIAL|MODEL", StorageDeviceIdentityMatcher.GetStableKey(device));

            device.SerialNumber = string.Empty;

            Assert.AreEqual("PATH:PATH", StorageDeviceIdentityMatcher.GetStableKey(device));

            device.DevicePath = string.Empty;

            Assert.AreEqual("ALT:ALTERNATE", StorageDeviceIdentityMatcher.GetStableKey(device));

            device.AlternateDevicePath = string.Empty;

            Assert.AreEqual(string.Empty, StorageDeviceIdentityMatcher.GetStableKey(device));
            Assert.AreEqual(string.Empty, StorageDeviceIdentityMatcher.GetStableKey(null)  );
        }

        /// <summary>
        /// Verifies that find best match uses stable key then documented fallbacks.
        /// </summary>
        [TestMethod]
        public void FindBestMatch_UsesStableKeyThenDocumentedFallbacks()
        {
            // Arrange
            var reference = new StorageDevice
            {
                DeviceInstanceID    = "reference-instance",
                DevicePath          = "same-path",
                AlternateDevicePath = "same-alternate",
                SerialNumber        = "same-serial",
                ProductName         = "same-model",
            };

            var pathMatch = new StorageDevice
            {
                DeviceInstanceID = "other-instance",
                DevicePath       = "same-path",
            };

            var serialMatch = new StorageDevice
            {
                DeviceInstanceID = "third-instance",
                SerialNumber     = "same-serial",
                ProductName      = "same-model",
            };

            var exact = new StorageDevice
            {
                DeviceInstanceID = "REFERENCE-INSTANCE",
            };

            // Act and assert
            Assert.AreSame(
                exact,
                StorageDeviceIdentityMatcher.FindBestMatch(
                    new[] { pathMatch, serialMatch, exact },
                    reference));
            Assert.AreSame(
                pathMatch,
                StorageDeviceIdentityMatcher.FindBestMatch(
                    new[] { pathMatch, serialMatch },
                    reference));

            reference.DevicePath          = "unmatched";
            reference.AlternateDevicePath = "unmatched";

            Assert.AreSame(
                serialMatch,
                StorageDeviceIdentityMatcher.FindBestMatch(
                    new[] { serialMatch },
                    reference));

            Assert.IsNull(StorageDeviceIdentityMatcher.FindBestMatch(null, reference));
            Assert.IsNull(StorageDeviceIdentityMatcher.FindBestMatch(new[] { exact }, null));
            Assert.IsNull(StorageDeviceIdentityMatcher.FindBestMatch(Array.Empty<StorageDevice>(), reference));
        }

        /// <summary>
        /// Verifies that clone creates independent nested storage snapshot.
        /// </summary>
        [TestMethod]
        public void Clone_CreatesIndependentNestedStorageSnapshot()
        {
            // Arrange
            var source = StorageTestData.CreateDevice();

            // Act
            var clone = StorageDeviceCloneHelper.Clone(source);

            // Assert
            Assert.AreNotSame(source, clone);

            Assert.IsFalse(StorageDeviceSnapshotComparer.AreDifferent(source, clone));

            Assert.AreNotSame(source.Controller                    , clone.Controller                    );
            Assert.AreNotSame(source.Usb                           , clone.Usb                           );
            Assert.AreNotSame(source.Scsi                          , clone.Scsi                          );
            Assert.AreNotSame(source.Nvme                          , clone.Nvme                          );
            Assert.AreNotSame(source.Csmi                          , clone.Csmi                          );
            Assert.AreNotSame(source.Partitions                    , clone.Partitions                    );
            Assert.AreNotSame(source.Partitions[0]                 , clone.Partitions[0]                 );
            Assert.AreNotSame(source.SmartAttributes               , clone.SmartAttributes               );
            Assert.AreNotSame(source.SmartAttributes[0]            , clone.SmartAttributes[0]            );
            Assert.AreNotSame(source.ProbeTrace                    , clone.ProbeTrace                    );
            Assert.AreNotSame(source.ProbePlan                     , clone.ProbePlan                     );
            Assert.AreNotSame(source.ProbePlan.SuccessfulOperations, clone.ProbePlan.SuccessfulOperations);
            Assert.AreNotSame(source.Nvme.SmartLogData             , clone.Nvme.SmartLogData             );
            Assert.AreNotSame(source.PredictFailureVendorData      , clone.PredictFailureVendorData      );

            clone.Controller.Name             = "changed";
            clone.Partitions[0].GptName       = "changed";
            clone.SmartAttributes[0].RawValue = 999;
            clone.ProbeTrace[0]               = "changed";
            clone.Nvme.SmartLogData[0]        = 0xFF;
            clone.PredictFailureVendorData[0] = 0xFF;

            Assert.AreEqual("Test NVMe Controller", source.Controller.Name      );
            Assert.AreEqual("Windows"             , source.Partitions[0].GptName);

            Assert.AreNotEqual((ulong)999, source.SmartAttributes[0].RawValue);

            Assert.AreEqual("Synthetic full probe succeeded", source.ProbeTrace[0]              );
            Assert.AreEqual((byte)0                         , source.Nvme.SmartLogData[0]       );
            Assert.AreEqual((byte)1                         , source.PredictFailureVendorData[0]);
        }

        /// <summary>
        /// Verifies that cloning preserves the device data. Copying it into another device reports a change only when the values differ.
        /// </summary>
        [TestMethod]
        public void CloneList_AndCopyIntoPreserveValuesAndReportChanges()
        {
            // Arrange
            var source = CreateMinimalDevice("one", "Original");

            // Act
            var clones = StorageDeviceCloneHelper.CloneList(new[] { source });

            // Assert
            Assert.AreEqual(1, clones.Count);

            Assert.AreNotSame(source, clones[0]);

            Assert.AreEqual("Original", clones[0].DisplayName                         );
            Assert.AreEqual(0         , StorageDeviceCloneHelper.CloneList(null).Count);

            var target = StorageDeviceCloneHelper.Clone(source);

            Assert.IsFalse(StorageDeviceCloneHelper.CopyInto(source, target));

            source.DisplayName = "Updated";

            Assert.IsTrue(StorageDeviceCloneHelper.CopyInto(source, target));

            Assert.AreEqual("Updated", target.DisplayName);

            Assert.IsFalse(StorageDeviceCloneHelper.CopyInto(null, target));
            Assert.IsFalse(StorageDeviceCloneHelper.CopyInto(source, null));
        }

        /// <summary>
        /// Verifies that snapshot comparer detects identity telemetry controller and partition changes.
        /// </summary>
        [TestMethod]
        public void SnapshotComparerDetectsIdentityTelemetryControllerAndPartitionChanges()
        {
            // Arrange
            var original = CreateMinimalDevice("one", "Disk");

            original.Controller.Name = "Controller";

            original.Partitions.Add(new StoragePartitionInfo
            {
                PartitionNumber         = 1,
                PartitionLength         = 100,
                AvailableFreeSpaceBytes = 50,
            });

            // Act
            var clone = StorageDeviceCloneHelper.Clone(original);

            // Assert
            Assert.IsFalse(StorageDeviceSnapshotComparer.AreDifferent(original, clone));

            clone.DisplayName = "Other";

            Assert.IsTrue(StorageDeviceSnapshotComparer.AreDifferent(original, clone));

            clone                 = StorageDeviceCloneHelper.Clone(original);
            clone.Controller.Name = "Other";

            Assert.IsTrue(StorageDeviceSnapshotComparer.AreDifferent(original, clone));

            clone                                       = StorageDeviceCloneHelper.Clone(original);
            clone.Partitions[0].AvailableFreeSpaceBytes = 49;

            Assert.IsTrue(StorageDeviceSnapshotComparer.AreDifferent(original, clone));

            Assert.IsFalse(StorageDeviceSnapshotComparer.AreDifferent(null, null));

            Assert.IsTrue(StorageDeviceSnapshotComparer.AreDifferent(original, null));
        }

        /// <summary>
        /// Verifies that the diff classifies storage changes and returns copies of the affected devices.
        /// </summary>
        [TestMethod]
        public void DiffBuilderClassifiesAddsUpdatesAndRemovalsAndReturnsClones()
        {
            // Arrange
            var removed       = CreateMinimalDevice("removed", "Removed");
            var updatedBefore = CreateMinimalDevice("updated", "Before" );
            var updatedAfter  = CreateMinimalDevice("UPDATED", "After"  );
            var added         = CreateMinimalDevice("added"  , "Added"  );

            // Act
            var result = StorageDeviceDiffBuilder.Build(
                new List<StorageDevice> { removed, updatedBefore },
                new List<StorageDevice> { updatedAfter, added, added });

            // Assert
            Assert.IsTrue(result.HasChanges);

            Assert.AreEqual(1        , result.Added.Count           );
            Assert.AreEqual("Added"  , result.Added[0].DisplayName  );
            Assert.AreEqual(1        , result.Updated.Count         );
            Assert.AreEqual("After"  , result.Updated[0].DisplayName);
            Assert.AreEqual(1        , result.Removed.Count         );
            Assert.AreEqual("Removed", result.Removed[0].DisplayName);
            Assert.AreEqual(3        , result.Current.Count         );

            Assert.AreNotSame(added       , result.Added[0]  );
            Assert.AreNotSame(updatedAfter, result.Updated[0]);
            Assert.AreNotSame(removed     , result.Removed[0]);
            Assert.AreNotSame(updatedAfter, result.Current[0]);
        }

        /// <summary>
        /// Verifies diff generation for null input and devices with stable keys.
        /// </summary>
        [TestMethod]
        public void DiffBuilderHandlesNullAndIgnoresDevicesWithoutStableKeys()
        {
            // Act
            var result = StorageDeviceDiffBuilder.Build(
                null,
                new List<StorageDevice> { new StorageDevice() });

            // Assert
            Assert.IsFalse(result.HasChanges);

            Assert.AreEqual(0, result.Added.Count  );
            Assert.AreEqual(1, result.Current.Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create minimal device.
        /// </summary>
        /// <param name="instanceID">The instance identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>A new minimal device instance.</returns>
        private static StorageDevice CreateMinimalDevice(string instanceID, string name)
        {
            return new StorageDevice
            {
                DeviceInstanceID = instanceID,
                DisplayName      = name,
                ProductName      = name,
            };
        }

        #endregion
    }
}
