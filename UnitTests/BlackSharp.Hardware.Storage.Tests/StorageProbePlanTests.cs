// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests
{
    /// <summary>
    /// Verifies the behavior of storage probe plan.
    /// </summary>
    [TestClass]
    public sealed class StorageProbePlanTests
    {
        #region Public

        /// <summary>
        /// Verifies that full probe plan captures device state and preserves only standard operations.
        /// </summary>
        [TestMethod]
        public void CreateForFullProbe_CapturesStateAndStandardOperations()
        {
            // Arrange
            var device   = StorageTestData.CreateDevice();
            var previous = new StorageProbePlan();

            previous.RecordSuccess(StorageProbeOperation.StorageDeviceDescriptor);
            previous.RecordSuccess(StorageProbeOperation.StandardNvme);

            // Act
            var plan = StorageProbePlan.CreateForFullProbe(device, previous);

            // Assert
            Assert.IsFalse(plan.IsInitialized);

            Assert.AreEqual(device.ProbeStrategy        , plan.Strategy            );
            Assert.AreEqual(device.Controller.Family    , plan.ControllerFamily    );
            Assert.AreEqual(device.DevicePath           , plan.DevicePath          );
            Assert.AreEqual(device.DeviceInstanceID     , plan.DeviceInstanceID    );
            Assert.AreEqual(device.Controller.Service   , plan.ControllerService   );
            Assert.AreEqual(device.Controller.Identifier, plan.ControllerIdentifier);

            Assert.IsTrue(plan.Contains(StorageProbeOperation.StorageDeviceDescriptor));

            Assert.IsFalse(plan.Contains(StorageProbeOperation.StandardNvme));
        }

        /// <summary>
        /// Verifies that compatibility requires initialization and all captured fields.
        /// </summary>
        [TestMethod]
        public void CreateForFullProbe_RequiresInitializationAndCapturedFields()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            // Act
            var plan = StorageProbePlan.CreateForFullProbe(device);

            // Assert
            Assert.IsFalse(plan.IsCompatibleWith(device));
            Assert.IsFalse(plan.IsStandardPropertyCompatibleWith(device));

            plan.IsInitialized = true;

            Assert.IsTrue(plan.IsCompatibleWith(device));
            Assert.IsTrue(plan.IsStandardPropertyCompatibleWith(device));

            var changed = StorageTestData.CreateDevice();

            changed.ProbeStrategy = ProbeStrategy.UsbProbe;

            Assert.IsFalse(plan.IsCompatibleWith(changed));

            Assert.IsTrue(plan.IsStandardPropertyCompatibleWith(changed));

            changed                   = StorageTestData.CreateDevice();
            changed.Controller.Family = StorageControllerFamily.UsbStor;

            Assert.IsFalse(plan.IsCompatibleWith(changed));

            Assert.IsTrue(plan.IsStandardPropertyCompatibleWith(changed));

            // Remove each captured compatibility field in turn and verify that plan reuse is rejected.
            foreach (var mutation in new Action<StorageDevice>[]
            {
                value => value.DevicePath += "x",
                value => value.DeviceInstanceID += "x",
                value => value.Controller.Service += "x",
                value => value.Controller.Identifier += "x",
            })
            {
                changed = StorageTestData.CreateDevice();

                mutation(changed);

                Assert.IsFalse(plan.IsCompatibleWith(changed));
                Assert.IsFalse(plan.IsStandardPropertyCompatibleWith(changed));
            }

            Assert.IsFalse(plan.IsCompatibleWith(null));
            Assert.IsFalse(plan.IsStandardPropertyCompatibleWith(null));
        }

        /// <summary>
        /// Verifies that record success deduplicates and threshold cache can be reset.
        /// </summary>
        [TestMethod]
        public void RecordSuccess_DeduplicatesAndThresholdCacheCanBeReset()
        {
            // Arrange
            var plan = new StorageProbePlan();

            plan.RecordSuccess(StorageProbeOperation.AtaSmart);
            plan.RecordSuccess(StorageProbeOperation.AtaSmart);

            // Act
            plan.RecordSmartThresholds(new[]
            {
                new SmartAttributeEntry { ID = 0x05, ThresholdValue = 10 },
                null,
                new SmartAttributeEntry { ID = 0xC2, ThresholdValue = 20 },
            });

            plan.ConsecutiveRefreshFailureCount = 3;

            // Assert
            Assert.AreEqual(1       , plan.SuccessfulOperationsStore.Count);
            Assert.AreEqual((byte)10, plan.CachedSmartThresholds[0x05]    );
            Assert.AreEqual((byte)20, plan.CachedSmartThresholds[0xC2]    );

            plan.ResetRefreshFailures();

            Assert.AreEqual(0, plan.ConsecutiveRefreshFailureCount);

            plan.RecordSmartThresholds(null);

            Assert.AreEqual(2, plan.CachedSmartThresholds.Count);
        }

        /// <summary>
        /// Verifies that capture null leaves plan defaults unchanged.
        /// </summary>
        [TestMethod]
        public void CaptureDeviceState_CaptureNullLeavesPlanDefaultsUnchanged()
        {
            // Arrange
            var plan = new StorageProbePlan();

            // Act
            plan.CaptureDeviceState(null);

            // Assert
            Assert.AreEqual(string.Empty, plan.DevicePath          );
            Assert.AreEqual(string.Empty, plan.DeviceInstanceID    );
            Assert.AreEqual(string.Empty, plan.ControllerService   );
            Assert.AreEqual(string.Empty, plan.ControllerIdentifier);
        }

        /// <summary>
        /// Verifies that standard property operation classification is complete.
        /// </summary>
        /// <param name="operation">The operation used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        [TestMethod]
        [DataRow(StorageProbeOperation.StorageDeviceDescriptor, true)]
        [DataRow(StorageProbeOperation.StorageAdapterDescriptor, true)]
        [DataRow(StorageProbeOperation.ScsiAddress, true)]
        [DataRow(StorageProbeOperation.SmartVersion, true)]
        [DataRow(StorageProbeOperation.StorageDeviceNumber, true)]
        [DataRow(StorageProbeOperation.DriveGeometryEx, true)]
        [DataRow(StorageProbeOperation.PredictFailure, true)]
        [DataRow(StorageProbeOperation.SffDiskDeviceProtocol, true)]
        [DataRow(StorageProbeOperation.AtaSmart, false)]
        [DataRow(StorageProbeOperation.StandardNvme, false)]
        public void IsStandardPropertyOperation_CompleteClassification(StorageProbeOperation operation, bool expected)
        {
            // Act and assert
            Assert.AreEqual(expected, StorageProbePlan.IsStandardPropertyOperation(operation));
        }

        #endregion
    }
}
