// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies NVMe protocol query selection and reply bounds.
    /// </summary>
    [TestClass]
    public sealed class StorageNvmeQuerySafetyTests
    {
        #region Fields

        /// <summary>
        /// Identifies the adapter protocol property in the recorded queries.
        /// </summary>
        private const int AdapterProtocolProperty = 49;

        /// <summary>
        /// Identifies the device protocol property in the recorded queries.
        /// </summary>
        private const int DeviceProtocolProperty = 50;

        #endregion

        #region Public

        /// <summary>
        /// Verifies property selection during discovery and SMART refresh.
        /// </summary>
        /// <param name="family">The detected controller family.</param>
        /// <param name="service">The reported controller service.</param>
        /// <param name="allowDeviceQuery">Whether to expect the device protocol property.</param>
        [TestMethod]
        [DataRow(StorageControllerFamily.IntelRst , ""              , false)]
        [DataRow(StorageControllerFamily.IntelVroc, ""              , false)]
        [DataRow(StorageControllerFamily.Unknown  , "  IASTORvd21  ", false)]
        [DataRow(StorageControllerFamily.Unknown  , "iaVROC"        , false)]
        [DataRow(StorageControllerFamily.StorNvme , "stornvme"      , true )]
        [DataRow(StorageControllerFamily.Unknown  , "mtinvme"       , true )]
        [DataRow(StorageControllerFamily.UaspStor , "UASPStor"      , true )]
        public void StandardProbeSelectsTheExpectedProtocolProperties(StorageControllerFamily family, string service, bool allowDeviceQuery)
        {
            // Arrange
            var queriedProperties = new List<int>();
            var io                = new StorageProbeTestIoControl();
            var device            = new StorageDevice { DevicePath = "synthetic-nvme" };

            device.Controller.Family  = family;
            device.Controller.Service = service;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                queriedProperties.Add(BitConverter.ToInt32(request, 0));

                bytesReturned = 0;

                return false;
            };

            // Act
            var discovered = NvmeProbe.TryPopulateStandardNvmeData(device, io);
            var refreshed  = NvmeProbe.TryRefreshStandardNvmeSmartLog(device, io);

            // Assert
            Assert.IsFalse(discovered);
            Assert.IsFalse(refreshed);

            Assert.AreEqual(10, queriedProperties.Count(property => property == AdapterProtocolProperty));
            Assert.AreEqual(allowDeviceQuery ? 10 : 0, queriedProperties.Count(property => property == DeviceProtocolProperty));
        }

        /// <summary>
        /// Verifies that the numbered Intel VMD service blocks the device property.
        /// </summary>
        [TestMethod]
        public void NumberedIntelVmdServiceBlocksDeviceQueryAndKeepsStandardRouting()
        {
            // Arrange
            var node = new PnpDiskNode
            {
                ParentClass   = ControllerClassNames.ScsiAdapter,
                ParentService = "iaStorVD21"
            };

            var device = StorageDetectionEngine.CreateDevice(node);
            device.BusType = StorageBusType.Nvme;

            // Act
            StorageDetectionEngine.SelectProbeStrategy(device);

            // Assert
            Assert.AreEqual(StorageControllerFamily.Generic, device.Controller.Family);
            Assert.AreEqual(ProbeStrategy.PciNvmeProbe, device.ProbeStrategy);

            Assert.IsFalse(ControllerServiceProbeRules.AllowsNvmeDeviceProtocolQuery(device));
        }

        /// <summary>
        /// Verifies that Intel RAID ancestry survives snapshot cloning.
        /// </summary>
        [TestMethod]
        public void IntelVmdAncestorProtectsClonedSnapshotWithGenericParent()
        {
            // Arrange
            var node = new PnpDiskNode
            {
                DevicePath           = "synthetic-nvme",
                ParentService        = "disk",
                HasIntelRaidAncestor = true,
            };

            var queriedProperties = new List<int>();
            var io                = new StorageProbeTestIoControl();
            var device            = StorageDetectionEngine.CreateDevice(node);

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                queriedProperties.Add(BitConverter.ToInt32(request, 0));

                bytesReturned = 0;

                return false;
            };

            // Act
            var clone     = StorageDeviceCloneHelper.Clone(device);
            var refreshed = NvmeProbe.TryRefreshStandardNvmeSmartLog(clone, io);

            // Assert
            Assert.IsFalse(refreshed);
            Assert.AreEqual("disk", clone.Controller.Service);
            Assert.AreNotEqual(StorageControllerFamily.IntelRst, clone.Controller.Family);

            CollectionAssert.AreEqual(new[] { AdapterProtocolProperty, AdapterProtocolProperty, AdapterProtocolProperty }, queriedProperties);
        }

        /// <summary>
        /// Verifies that a NVMe SMART operation skips the device protocol property for Intel VMD.
        /// </summary>
        [TestMethod]
        public void CachedIntelVmdSmartRefreshSkipsDeviceProtocolProperty()
        {
            // Arrange
            var queriedProperties = new List<int>();
            var io                = new StorageProbeTestIoControl();

            var device            = new StorageDevice
            {
                DevicePath       = "synthetic-nvme",
                DeviceInstanceID = "synthetic-nvme-instance",
                ProbeStrategy    = ProbeStrategy.PciNvmeProbe,
            };

            device.Controller.Service = "iaStorVD21";

            var plan = StorageProbePlan.CreateForFullProbe(device);

            plan.RecordSuccess(StorageProbeOperation.StandardNvme);
            plan.IsInitialized = true;

            device.ProbePlan = plan;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                if (io.LastRawIoControlCode == IoControlCodes.IOCTL_STORAGE_QUERY_PROPERTY)
                {
                    queriedProperties.Add(BitConverter.ToInt32(request, 0));
                }

                bytesReturned = 0;

                return false;
            };

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            Assert.AreSame(plan, device.ProbePlan);

            CollectionAssert.AreEqual(new[] { AdapterProtocolProperty, AdapterProtocolProperty, AdapterProtocolProperty }, queriedProperties);
        }

        /// <summary>
        /// Verifies that a SMART reply uses the bytes reported by the storage query.
        /// </summary>
        /// <param name="truncateReply">Whether the reported reply is shorter than its advertised payload.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void StandardSmartRefreshRejectsTruncatedPayload(bool truncateReply)
        {
            // Arrange
            var device = new StorageDevice { DevicePath = "synthetic-nvme" };
            var io     = new StorageProbeTestIoControl();
            var log    = StorageTestData.CreateNvmeSmartLog(percentageUsed: 44);

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned) =>
            {
                var querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
                var protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();
                var protocol     = STORAGE_PROTOCOL_SPECIFIC_DATA.CreateDefault();

                protocol.ProtocolType       = 3;
                protocol.DataType           = 2;
                protocol.ProtocolDataOffset = (uint)protocolSize;
                protocol.ProtocolDataLength = (uint)log.Length;

                var protocolBytes = MarshalExtensions.GetBytes(protocol);
                var payloadOffset = querySize + protocolSize;

                Buffer.BlockCopy(protocolBytes, 0, response, querySize, protocolBytes.Length);
                Buffer.BlockCopy(log, 0, response, payloadOffset, log.Length);

                bytesReturned = payloadOffset + (truncateReply ? log.Length - 1 : log.Length);

                return true;
            };

            // Act
            var result = NvmeProbe.TryRefreshStandardNvmeSmartLog(device, io);

            // Assert
            Assert.AreEqual(!truncateReply, result);
            Assert.AreEqual(!truncateReply, device.SupportsSmart);

            if (!truncateReply)
            {
                Assert.AreEqual(56, device.Health);
                CollectionAssert.AreEqual(log, device.Nvme.SmartLogData);
            }
        }

        #endregion
    }
}
