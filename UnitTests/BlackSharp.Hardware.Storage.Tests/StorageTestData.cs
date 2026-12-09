// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using BlackSharp.Hardware.Storage.StorageSpaces;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests
{
    /// <summary>
    /// Provides the storage test data implementation used by the hardware monitoring system.
    /// </summary>
    internal static class StorageTestData
    {
        #region Fields

        /// <summary>
        /// Defines the fixed GIGABYTE value used by this component.
        /// </summary>
        public const ulong Gigabyte = 1_000_000_000UL;

        #endregion

        #region Public

        /// <summary>
        /// Verifies that create ATA identify.
        /// </summary>
        /// <param name="serial">The serial used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>The newly created ATA identify entries.</returns>
        public static byte[] CreateAtaIdentify(string serial, string firmware, string model)
        {
            var data = new byte[512];

            WriteAtaString(data, 10, 10, serial  );
            WriteAtaString(data, 23, 4 , firmware);
            WriteAtaString(data, 27, 20, model   );

            return data;
        }

        /// <summary>
        /// Creates a synthetic NVMe snapshot with no primary path for live power-state queries.
        /// </summary>
        /// <param name="deviceNumber">The device number involved in the operation.</param>
        /// <param name="instanceID">The instance identifier.</param>
        /// <returns>A new device instance.</returns>
        public static StorageDevice CreateDevice(uint deviceNumber = 1, string instanceID = null)
        {
            var smartLog           = CreateNvmeSmartLog();
            var identifyController = new byte[4096];

            identifyController.WriteUInt16LittleEndian(266, 343);
            identifyController.WriteUInt16LittleEndian(268, 348);

            var device = new StorageDevice
            {
                AlternateDevicePath      = "synthetic-storage-" + deviceNumber,
                DeviceInstanceID         = instanceID ?? "STORAGE\\DISK&VEN_BLACKSHARP&DEV_TEST_" + deviceNumber,
                ParentInstanceID         = "PCI\\TEST_CONTROLLER",
                DisplayName              = "BlackSharp Test NVMe " + deviceNumber,
                DeviceDescription        = "NVMe disk drive",
                DeviceTypeLabel          = "NVMe drive",
                VendorName               = "BlackSharp",
                ProductName              = "Test NVMe " + deviceNumber,
                ProductRevision          = "FW1.2",
                SerialNumber             = "SERIAL-" + deviceNumber,
                TransportKind            = StorageTransportKind.Nvme,
                ProbeStrategy            = ProbeStrategy.PciNvmeProbe,
                BusType                  = StorageBusType.Nvme,
                SupportsSmart            = true,
                StorageDeviceNumber      = deviceNumber,
                DiskSizeBytes            = 2_000UL * Gigabyte,
                CapacitySource           = "NVMe namespace",
                PredictsFailure          = false,
                PredictFailureVendorData = new byte[] { 1, 2, 3 },
                LastUpdatedUtc           = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                SmartAttributeProfile    = SmartAttributeProfile.NVMe,
            };

            device.Controller.Name       = "Test NVMe Controller";
            device.Controller.VendorName = "BlackSharp";
            device.Controller.DeviceName = "Test Controller";
            device.Controller.Service    = "stornvme";
            device.Controller.Class      = "SCSIAdapter";
            device.Controller.Identifier = "PCI\\VEN_1234&DEV_5678";
            device.Controller.HardwareID = "PCI\\VEN_1234&DEV_5678&REV_01";
            device.Controller.VendorID   = 0x1234;
            device.Controller.DeviceID   = 0x5678;
            device.Controller.Revision   = 1;
            device.Controller.Family     = StorageControllerFamily.StorNvme;

            device.Nvme.IdentifyControllerData = identifyController;
            device.Nvme.IdentifyNamespaceData  = new byte[] { 4, 5, 6 };

            device.Nvme.SmartLogData               = smartLog;
            device.Nvme.NamespaceSize              = 4_000_000;
            device.Nvme.NamespaceCapacity          = 3_900_000;
            device.Nvme.NamespaceUtilization       = 2_000_000;
            device.Nvme.NamespaceLbaDataSize       = 4096;
            device.Nvme.NamespaceFormattedLbaIndex = 1;

            device.Partitions.Add(new StoragePartitionInfo
            {
                PartitionStyle          = DiskPartitionStyle.Gpt,
                PartitionNumber         = 1,
                StartingOffset          = 1_048_576,
                PartitionLength         = 1_500L * (long)Gigabyte,
                DriveLetter             = 'C',
                VolumePath              = @"\\?\Volume{test}\",
                AvailableFreeSpaceBytes = 400UL * Gigabyte,
                GptName                 = "Windows",
            });
            device.Partitions.Add(new StoragePartitionInfo
            {
                PartitionStyle          = DiskPartitionStyle.Gpt,
                PartitionNumber         = 2,
                StartingOffset          = 1_500L * (long)Gigabyte,
                PartitionLength         = 500L * (long)Gigabyte,
                AvailableFreeSpaceBytes = 100UL * Gigabyte,
                GptName                 = "Data",
            });
            device.ProbeTrace.Add("Synthetic full probe succeeded");

            device.ProbePlan = StorageProbePlan.CreateForFullProbe(device);

            device.ProbePlan.RecordSuccess(StorageProbeOperation.StandardNvme);

            device.ProbePlan.IsInitialized = true;

            NvmeSmartLogParser.ApplySmartLog(device, smartLog);

            return device;
        }

        /// <summary>
        /// Verifies that create identify controller.
        /// </summary>
        /// <returns>The newly created identify controller entries.</returns>
        public static byte[] CreateIdentifyController()
        {
            var data = new byte[4096];

            for (int index = 0; index < 72; ++index)
            {
                data[index] = (byte)' ';
            }

            WriteAscii(data, 4 , 20, "NVME-SERIAL"    );
            WriteAscii(data, 24, 40, "BlackSharp NVMe");
            WriteAscii(data, 64, 8 , "FW9"            );

            return data;
        }

        /// <summary>
        /// Verifies that create NVMe SMART log.
        /// </summary>
        /// <param name="criticalWarning">The critical warning used by the operation.</param>
        /// <param name="availableSpare">The available spare used by the operation.</param>
        /// <param name="spareThreshold">The spare threshold used by the operation.</param>
        /// <param name="percentageUsed">The percentage used used by the operation.</param>
        /// <returns>The newly created NVMe SMART log entries.</returns>
        public static byte[] CreateNvmeSmartLog(
            byte criticalWarning = 0,
            byte availableSpare = 95,
            byte spareThreshold = 10,
            byte percentageUsed = 8)
        {
            var data = new byte[512];

            data[0] = criticalWarning;

            data.WriteUInt16LittleEndian(1, 303);

            data[3] = availableSpare;
            data[4] = spareThreshold;
            data[5] = percentageUsed;

            data.WriteUInt64LittleEndian(32 , 2_097_152);
            data.WriteUInt64LittleEndian(48 , 1_048_576);
            data.WriteUInt64LittleEndian(64 , 123_456  );
            data.WriteUInt64LittleEndian(80 , 234_567  );
            data.WriteUInt64LittleEndian(112, 17       );
            data.WriteUInt64LittleEndian(128, 482      );
            data.WriteUInt64LittleEndian(160, 0        );

            data.WriteUInt32LittleEndian(192, 7);
            data.WriteUInt32LittleEndian(196, 2);

            data.WriteUInt16LittleEndian(200, 305);

            return data;
        }

        /// <summary>
        /// Verifies that create SMART data page.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The newly created SMART data page entries.</returns>
        public static byte[] CreateSmartDataPage(byte id, ulong rawValue)
        {
            var page = new byte[512];

            page[2] = id;
            page[5] = 100;
            page[6] = 90;

            page.WriteUInt48LittleEndian(7, rawValue);

            return page;
        }

        /// <summary>
        /// Verifies that create threshold page.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="threshold">The threshold used by the operation.</param>
        /// <returns>The newly created threshold page entries.</returns>
        public static byte[] CreateThresholdPage(byte id, byte threshold)
        {
            var page = new byte[512];

            page[2] = id;
            page[3] = threshold;

            return page;
        }

        /// <summary>
        /// Verifies that copy structure.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="value">The value to use for copy structure.</param>
        /// <param name="destination">The destination used by the operation.</param>
        /// <returns>The number of bytes copied.</returns>
        public static int CopyStructure<T>(T value, byte[] destination)
            where T : struct
        {
            var bytes        = MarshalExtensions.GetBytes(value);
            var copiedLength = Math.Min(bytes.Length, destination.Length);

            Buffer.BlockCopy(bytes, 0, destination, 0, copiedLength);

            return copiedLength;
        }

        /// <summary>
        /// Verifies that write ascii.
        /// </summary>
        /// <param name="destination">The destination used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        public static void WriteAscii(byte[] destination, int offset, int count, string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value ?? string.Empty);

            Buffer.BlockCopy(bytes, 0, destination, offset, Math.Min(count, bytes.Length));
        }

        /// <summary>
        /// Verifies that write ATA string.
        /// </summary>
        /// <param name="destination">The destination used by the operation.</param>
        /// <param name="wordOffset">The word offset used by the operation.</param>
        /// <param name="wordCount">The word count used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        public static void WriteAtaString(byte[] destination, int wordOffset, int wordCount, string value)
        {
            int byteCount = wordCount * 2;
            var padded = (value ?? string.Empty)
                .PadRight(byteCount)
                .Substring(0, byteCount);
            var bytes  = Encoding.ASCII.GetBytes(padded);
            int offset = wordOffset * 2;

            for (int index = 0; index < bytes.Length; index += 2)
            {
                destination[offset + index]     = bytes[index + 1];
                destination[offset + index + 1] = bytes[index];
            }
        }

        /// <summary>
        /// Verifies that write fixed ascii.
        /// </summary>
        /// <param name="destination">The destination used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        public static void WriteFixedAscii(byte[] destination, int offset, int count, string value)
        {
            var bytes = Encoding.ASCII.GetBytes((value ?? string.Empty) .PadRight(count) .Substring(0, count));

            Buffer.BlockCopy(bytes, 0, destination, offset, count);
        }

        #endregion
    }

    /// <summary>
    /// Provides the fake storage device access implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class FakeStorageDeviceAccess : IStorageDeviceAccess
    {
        #region Fields

        /// <summary>
        /// Stores the devices changed state associated with this instance.
        /// </summary>
        private EventHandler<StorageDevicesChangedEventArgs> _devicesChanged;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the disks associated with this instance.
        /// </summary>
        public List<StorageDevice> Disks { get; } = new List<StorageDevice>();

        /// <summary>
        /// Gets or sets the snapshots returned by pool discovery.
        /// </summary>
        public IReadOnlyList<StoragePool> Pools { get; set; } = Array.Empty<StoragePool>();

        /// <summary>
        /// Gets the disks from the most recent pool discovery request.
        /// </summary>
        public IReadOnlyList<StorageDevice> LastPoolDisks { get; private set; }

        /// <summary>
        /// Gets the refresh calls associated with this instance.
        /// </summary>
        public List<StorageRefreshCall> RefreshCalls { get; } = new List<StorageRefreshCall>();

        /// <summary>
        /// Gets or sets the subscription count.
        /// </summary>
        public int SubscriptionCount { get; private set; }

        /// <summary>
        /// Gets or sets the unsubscription count.
        /// </summary>
        public int UnsubscriptionCount { get; private set; }

        /// <summary>
        /// Gets or sets the get disks count.
        /// </summary>
        public int GetDisksCount { get; private set; }

        /// <summary>
        /// Gets or sets the throw on get disks.
        /// </summary>
        public bool ThrowOnGetDisks { get; set; }

        /// <summary>
        /// Gets or sets the throw on refresh.
        /// </summary>
        public bool ThrowOnRefresh { get; set; }

        /// <summary>
        /// Gets or sets the refresh action.
        /// </summary>
        public Action<StorageDevice, StorageRefreshCall> RefreshAction { get; set; }

        /// <summary>
        /// Gets or sets the action invoked with a device change handler during its unsubscription.
        /// </summary>
        public Action<EventHandler<StorageDevicesChangedEventArgs>> DeviceChangeUnsubscriptionAction { get; set; }

        /// <summary>
        /// Gets or sets the synthetic source of disk transfer counters.
        /// </summary>
        public IStorageTransferCounterReader TransferCounterReader { get; set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<StorageDevice> GetDisks()
        {
            ++GetDisksCount;
            if (ThrowOnGetDisks)
            {
                throw new InvalidOperationException("Synthetic enumeration failure.");
            }

            return Disks.ToArray();
        }

        /// <inheritdoc/>
        public IReadOnlyList<StoragePool> GetStoragePools(IReadOnlyList<StorageDevice> disks)
        {
            LastPoolDisks = disks;

            return Pools;
        }

        /// <inheritdoc/>
        public bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData)
        {
            var call = new StorageRefreshCall(device, refreshProbeData, refreshPartitions, refreshSmartData);

            RefreshCalls.Add(call);

            if (ThrowOnRefresh)
            {
                throw new InvalidOperationException("Synthetic refresh failure.");
            }

            RefreshAction?.Invoke(device, call);

            return true;
        }

        /// <inheritdoc/>
        public IStorageTransferCounterReader CreateTransferCounterReader()
        {
            return TransferCounterReader;
        }

        /// <summary>
        /// Verifies that raise devices changed.
        /// </summary>
        /// <param name="args">The args used by the operation.</param>
        public void RaiseDevicesChanged(StorageDevicesChangedEventArgs args)
        {
            _devicesChanged?.Invoke(this, args);
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<StorageDevicesChangedEventArgs> DevicesChanged
        {
            add
            {
                ++SubscriptionCount;
                _devicesChanged += value;
            }
            remove
            {
                ++UnsubscriptionCount;
                _devicesChanged -= value;
                DeviceChangeUnsubscriptionAction?.Invoke(value);
            }
        }

        #endregion
    }

    /// <summary>
    /// Provides the storage refresh call implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class StorageRefreshCall
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageRefreshCall"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="refreshProbeData">The refresh probe data used by the operation.</param>
        /// <param name="refreshPartitions">The refresh partitions used by the operation.</param>
        /// <param name="refreshSmartData">The refresh SMART data used by the operation.</param>
        public StorageRefreshCall(
            StorageDevice device,
            bool refreshProbeData,
            bool refreshPartitions,
            bool refreshSmartData)
        {
            Device            = device;
            RefreshProbeData  = refreshProbeData;
            RefreshPartitions = refreshPartitions;
            RefreshSmartData  = refreshSmartData;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the device.
        /// </summary>
        public StorageDevice Device { get; }

        /// <summary>
        /// Gets the refresh partitions.
        /// </summary>
        public bool RefreshPartitions { get; }

        /// <summary>
        /// Gets the refresh probe data.
        /// </summary>
        public bool RefreshProbeData { get; }

        /// <summary>
        /// Gets the refresh SMART data.
        /// </summary>
        public bool RefreshSmartData { get; }

        #endregion
    }
}
