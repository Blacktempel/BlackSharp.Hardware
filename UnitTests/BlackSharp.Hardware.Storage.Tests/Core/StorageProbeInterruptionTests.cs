// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Provider;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies probe plans after interrupted disk I/O.
    /// </summary>
    [TestClass]
    public sealed class StorageProbeInterruptionTests
    {
        #region Public

        /// <summary>
        /// Verifies that an I/O failure stops the initial probe.
        /// </summary>
        [TestMethod]
        public void InitialIoFailureDoesNotCacheAnEmptyPlan()
        {
            // Arrange
            var device = CreateDevice();
            var io     = new StorageProbeTestIoControl();
            int calls  = 0;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                ++calls;

                io.LastIoControlError = 1117;
                returned = 0;

                return false;
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.AreEqual(1, calls);
            Assert.AreEqual(0, io.ScsiPassThroughCallCount);
            Assert.IsFalse(device.ProbePlan?.IsInitialized == true);

            // Arrange
            io.RawIoControlHandler = null;

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.IsTrue(device.ProbePlan.IsInitialized);
            Assert.IsGreaterThan(0, io.ScsiPassThroughCallCount);
        }

        /// <summary>
        /// Verifies that unsuccessful NVMe SMART recovery stops the probe before vendor fallbacks.
        /// </summary>
        [TestMethod]
        public void FailedStandardNvmeRecoverySkipsVendorProbes()
        {
            // Arrange
            const uint dataTypeLogPage     = 2;
            const int errorIoDevice        = 1117;
            const int errorInvalidFunction = 1;

            var device = CreateDevice();
            var io     = new StorageProbeTestIoControl();

            var dataTypeIndex = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>() + sizeof(uint);
            int smartQueries  = 0;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                if (io.LastRawIoControlCode == IoControlCodes.IOCTL_STORAGE_QUERY_PROPERTY
                 && request.Length >= dataTypeIndex + sizeof(uint)
                 && BitConverter.ToUInt32(request, dataTypeIndex) == dataTypeLogPage)
                {
                    ++smartQueries;

                    io.LastIoControlError = smartQueries == 1 ? errorIoDevice : errorInvalidFunction;
                }

                returned = 0;

                return false;
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.AreEqual(6, smartQueries);
            Assert.AreEqual(1, io.OpenDeviceCallCount);
            Assert.AreEqual(0, io.IntelNvmePassThroughCallCount);
            Assert.AreEqual(0, io.ScsiMiniportCallCount);
            Assert.AreEqual(0, io.ScsiPassThroughCallCount);

            Assert.IsFalse(device.ProbePlan?.IsInitialized == true);
        }

        /// <summary>
        /// Verifies that an interrupted refresh preserves its probe plan.
        /// </summary>
        [TestMethod]
        public void CachedIoFailureStopsTheCurrentDiskOnly()
        {
            // Arrange
            var device = CreateDevice();
            var plan   = StorageProbePlan.CreateForFullProbe(device);
            var io     = new StorageProbeTestIoControl();
            int calls  = 0;

            plan.RecordSuccess(StorageProbeOperation.StandardNvme);
            plan.RecordSuccess(StorageProbeOperation.ScsiSatSmart);

            plan.IsInitialized = true;
            plan.ConsecutiveRefreshFailureCount = Storage.MaxConsecutiveRefreshFailureCount - 1;
            device.ProbePlan = plan;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                ++calls;

                io.LastIoControlError = 1117;
                returned = 0;

                return false;
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.AreEqual(6, calls);
            Assert.AreEqual(0, io.ScsiPassThroughCallCount);

            Assert.AreSame(plan, device.ProbePlan);
            Assert.IsTrue(plan.IsInitialized);

            // Arrange
            var other = CreateDevice("other-disk");
            io.RawIoControlHandler = null;

            // Act
            StorageProbeDispatcher.Probe(other, io);

            // Assert
            Assert.IsTrue(other.ProbePlan.IsInitialized);
            Assert.IsGreaterThan(0, io.ScsiPassThroughCallCount);
        }

        /// <summary>
        /// Verifies that successful identification preserves identity but does not cache a SMART refresh.
        /// </summary>
        [TestMethod]
        public void IdentifyAloneDoesNotCacheAStandardSmartRefresh()
        {
            // Arrange
            var device  = CreateDevice();
            var payload = StorageTestData.CreateIdentifyController();
            var io      = new StorageProbeTestIoControl();

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                returned = 0;

                int querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
                int protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();

                if (request.Length < querySize + protocolSize || response.Length < querySize + protocolSize + payload.Length
                 || BitConverter.ToUInt32(request, querySize + sizeof(uint)) != 1
                 || BitConverter.ToUInt32(request, querySize + 2 * sizeof(uint)) != 1)
                {
                    return false;
                }

                Buffer.BlockCopy(BitConverter.GetBytes((uint)payload.Length), 0, response, querySize + 5 * sizeof(uint), sizeof(uint));
                Buffer.BlockCopy(payload, 0, response, querySize + protocolSize, payload.Length);

                returned = querySize + protocolSize + payload.Length;

                return true;
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            CollectionAssert.AreEqual(payload, device.Nvme.IdentifyControllerData);

            Assert.IsFalse(device.ProbePlan.Contains(StorageProbeOperation.StandardNvme));
            Assert.IsGreaterThan(0, io.ScsiPassThroughCallCount);
        }

        /// <summary>
        /// Verifies that an interrupted refresh schedules a fresh probe for the next cycle.
        /// </summary>
        [TestMethod]
        public void RepeatedSevereErrorsRetireCachedPathForNextCycle()
        {
            // Arrange
            var device = CreateDevice();
            var plan   = StorageProbePlan.CreateForFullProbe(device);
            var io     = new StorageProbeTestIoControl();
            int calls  = 0;

            plan.RecordSuccess(StorageProbeOperation.StorageDeviceDescriptor);
            plan.RecordSuccess(StorageProbeOperation.StandardNvme);

            plan.IsInitialized                  = true;
            plan.ConsecutiveRefreshFailureCount = Storage.MaxConsecutiveRefreshFailureCount - 1;
            device.ProbePlan                    = plan;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                ++calls;

                io.LastIoControlError = 1117;
                returned = 0;

                return false;
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.AreEqual(6, calls);
            Assert.AreSame(plan, device.ProbePlan);

            Assert.AreEqual(Storage.MaxConsecutiveRefreshFailureCount, plan.ConsecutiveRefreshFailureCount);

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.AreNotSame(plan, device.ProbePlan);
            Assert.AreEqual(6, calls);

            Assert.IsFalse(device.ProbePlan.IsInitialized);
            Assert.IsGreaterThan(0, io.ScsiPassThroughCallCount);

            // Arrange
            io.RawIoControlHandler = null;

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.IsTrue(device.ProbePlan.IsInitialized);
        }

        /// <summary>
        /// Verifies that an interrupted SMART probe skips partition reads in the same refresh.
        /// </summary>
        [TestMethod]
        public void InterruptedCombinedRefreshSkipsPartitionIo()
        {
            // Arrange
            var device     = CreateDevice();
            var plan       = StorageProbePlan.CreateForFullProbe(device);
            var io         = new StorageProbeTestIoControl();

            var lastUpdate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            using var storage = new StorageRuntime(new StorageTestPlatform { IoControl = io });

            plan.RecordSuccess(StorageProbeOperation.StandardNvme);

            plan.IsInitialized   = true;
            device.ProbePlan     = plan;
            device.LastUpdatedUtc = lastUpdate;

            var openedPaths = new List<string>();

            io.OpenDeviceHandler = path =>
            {
                openedPaths.Add(path);

                return new SafeFileHandle(new IntPtr(1), false);
            };

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                io.LastIoControlError = 1117;
                returned = 0;

                return false;
            };

            // Act
            storage.Refresh(device, refreshProbeData: true, refreshPartitions: true, refreshSmartData: true);

            // Assert
            CollectionAssert.AreEqual(new[] { device.DevicePath }, openedPaths);

            Assert.IsNull(device.PartitionsLastCheckedUtc);
            Assert.AreEqual(lastUpdate, device.LastUpdatedUtc);
        }

        /// <summary>
        /// Verifies that an interrupted full probe preserves the last SMART snapshot.
        /// </summary>
        [TestMethod]
        public void InterruptedFullRefreshKeepsPreviousSmartData()
        {
            // Arrange
            var device = CreateDevice();
            var io     = new StorageProbeTestIoControl();
            var log    = StorageTestData.CreateNvmeSmartLog();

            using var storage = new StorageRuntime(new StorageTestPlatform { IoControl = io });

            device.SupportsSmart      = true;
            device.Nvme.SmartLogData   = log;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                io.LastIoControlError = 1117;
                returned = 0;

                return false;
            };

            // Act
            storage.Refresh(device, refreshProbeData: true, refreshPartitions: false, refreshSmartData: true);

            // Assert
            Assert.IsTrue(device.SupportsSmart);
            CollectionAssert.AreEqual(log, device.Nvme.SmartLogData);
            Assert.IsFalse(device.ProbePlan?.IsInitialized == true);
        }

        /// <summary>
        /// Verifies that alternate entry points skip a deferred ATA or SAT SMART route.
        /// </summary>
        /// <param name="operation">The deferred operation.</param>
        [TestMethod]
        [DataRow(StorageProbeOperation.AtaSmart)]
        [DataRow(StorageProbeOperation.ScsiSatSmart)]
        [DataRow(StorageProbeOperation.UsbVendorScsiSmart)]
        public void DeferredSmartOperationDoesNotRunFromAnotherEntryPoint(StorageProbeOperation operation)
        {
            // Arrange
            var device = CreateDevice();
            var io     = new StorageProbeTestIoControl();

            using var handle = new SafeFileHandle(new IntPtr(1), false);

            device.ProbePlan = StorageProbePlan.CreateForFullProbe(device);
            device.ProbePlan.DeferredRefreshOperation = operation;
            device.Usb.BridgeFamily = UsbBridgeFamilyNames.Sunplus;

            // Act
            var result = operation switch
            {
                StorageProbeOperation.AtaSmart => SmartProbe.TryPopulateSmartData(device, io),
                StorageProbeOperation.ScsiSatSmart => ScsiSatProbe.TryPopulateSmartDataFromHandle(device, io, handle),
                _ => UsbVendorScsiSmartProbe.TryPopulateData(device, io)
            };

            // Assert
            Assert.IsFalse(result);

            Assert.AreEqual(0, io.OpenDeviceCallCount);
            Assert.AreEqual(0, io.ScsiPassThroughCallCount);
        }

        /// <summary>
        /// Verifies that an interrupted SMART read stays unsuccessful.
        /// </summary>
        [TestMethod]
        public void HardwareRefreshReportsAnInterruptedSmartSampleUntilRecovery()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();
            device.DevicePath = "fixture-disk";
            device.ProbePlan.CaptureDeviceState(device);

            var io = new StorageProbeTestIoControl();

            using var storage = new StorageRuntime(new StorageTestPlatform { IoControl = io })
            {
                PartitionRefreshInterval = TimeSpan.Zero
            };

            var hardware = new StorageHardware(device, storage, new StorageHardwareProviderOptions { SmartUpdateCycleInterval = 2 });

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                io.LastIoControlError = 1117;
                returned = 0;

                return false;
            };

            // Act
            hardware.Refresh();
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.LastRefreshSucceeded);

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.LastRefreshSucceeded);

            // Arrange
            var log = StorageTestData.CreateNvmeSmartLog();

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                int querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
                int protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();

                Buffer.BlockCopy(BitConverter.GetBytes((uint)log.Length), 0, response, querySize + 5 * sizeof(uint), sizeof(uint));
                Buffer.BlockCopy(log, 0, response, querySize + protocolSize, log.Length);

                returned = querySize + protocolSize + log.Length;

                return true;
            };

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a synthetic disk with a PCI NVMe probe strategy.
        /// </summary>
        /// <param name="path">The synthetic device path.</param>
        /// <returns>The test disk.</returns>
        private static StorageDevice CreateDevice(string path = "test-disk")
        {
            return new StorageDevice
            {
                DevicePath       = path,
                DeviceInstanceID = path,
                ProbeStrategy    = ProbeStrategy.PciNvmeProbe,
                BusType          = StorageBusType.Nvme
            };
        }

        #endregion
    }
}
