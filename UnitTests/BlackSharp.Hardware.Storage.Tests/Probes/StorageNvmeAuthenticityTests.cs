// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the offline NVMe authenticity comparison using synthetic identity and topology snapshots.
    /// </summary>
    [TestClass]
    public sealed class StorageNvmeAuthenticityTests
    {
        #region Public

        /// <summary>
        /// Verifies the documented firmware signature and checks the vendor independently.
        /// </summary>
        /// <param name="model">The controller-reported model.</param>
        /// <param name="firmware">The controller-reported firmware.</param>
        /// <param name="vendorID">The platform's PCI vendor ID.</param>
        /// <param name="expectedFirmware">Whether the firmware matches the documented counterfeit signature.</param>
        /// <param name="expectedVendor">Whether the platform PCI vendor conflicts with the retail model.</param>
        /// <param name="expectedStatus">The strongest finding from the firmware and controller checks.</param>
        [TestMethod]
        [DataRow("Samsung SSD 990 PRO 1TB"     , "8888888" , 0x1E4B, true , true , StorageAuthenticityStatus.KnownFirmware     )]
        [DataRow("Samsung SSD 990 PRO 2TB"     , "8888888" , 0x144D, true , false, StorageAuthenticityStatus.KnownFirmware     )]
        [DataRow("Samsung SSD 990 PRO 2TB"     , "88888880", 0x144D, false, false, StorageAuthenticityStatus.NoDiscrepancy     )]
        [DataRow("Samsung SSD 990 EVO Plus 1TB", "8888888" , 0x144D, false, false, StorageAuthenticityStatus.NoDiscrepancy     )]
        [DataRow("Samsung SSD 980 PRO 2TB"     , "5B2QGXA7", 0x1E4B, false, true , StorageAuthenticityStatus.ControllerMismatch)]
        [DataRow("Samsung SSD 970 EVO Plus 1TB", "4B2QEXM7", 0x144D, false, false, StorageAuthenticityStatus.NoDiscrepancy     )]
        public void FirmwareAndControllerAreIndependent(
            string model,
            string firmware,
            int vendorID,
            bool expectedFirmware,
            bool expectedVendor,
            StorageAuthenticityStatus expectedStatus)
        {
            // Arrange
            var device = CreateDevice(model, firmware, (ushort)vendorID);

            // Act
            var result = StorageNvmeAuthenticityProbe.Evaluate(device);

            // Assert
            Assert.IsNotNull(result);

            Assert.AreEqual(expectedFirmware, result.HasKnownFirmware);
            Assert.AreEqual(expectedVendor, result.HasControllerMismatch);
            Assert.AreEqual(expectedStatus, result.Status);
            Assert.AreEqual((ushort)vendorID, result.ControllerVendorID);
            Assert.AreEqual(VendorIDConstants.Samsung, result.ExpectedControllerVendorID);
        }

        /// <summary>
        /// Verifies that Linux sysfs PCI topology provides the vendor ID used in the comparison.
        /// </summary>
        [TestMethod]
        public void UsesLinuxNvmeEndpointInsteadOfControllerReportedVendor()
        {
            // Arrange
            var device = CreateDevice("Samsung SSD 990 PRO with Heatsink 4TB", "5B2QJXD7", 0x1E4B);
            device.ParentInstanceID   = "/sys/devices/pci0000:00/0000:00:03.0/0000:05:00.0/nvme/nvme1";
            device.Controller.Service = "nvme";

            // Act
            var result = StorageNvmeAuthenticityProbe.Evaluate(device);

            // Assert
            Assert.IsNotNull(result);

            Assert.IsTrue(result.HasControllerMismatch);

            Assert.AreEqual((ushort)0x1E4B, result.ControllerVendorID);
        }

        /// <summary>
        /// Verifies that a RAID service, virtual endpoint, or nonmatching devnode cannot produce a vendor finding.
        /// </summary>
        /// <param name="parent">The parent devnode or resolved sysfs path.</param>
        /// <param name="service">The controller driver service.</param>
        /// <param name="strategy">The probe strategy selected for the disk.</param>
        /// <param name="isUsb">Whether the disk is attached through USB.</param>
        [TestMethod]
        [DataRow(@"PCI\VEN_1E4B&DEV_1602\1"                   , "AMD_RC2" , ProbeStrategy.RaidProbe   , false)]
        [DataRow(@"PCI\VEN_1E4B&DEV_1602\1"                   , "AMD_RC2" , ProbeStrategy.PciNvmeProbe, false)]
        [DataRow(@"PCI\VEN_144D&DEV_1602\1"                   , "stornvme", ProbeStrategy.PciNvmeProbe, false)]
        [DataRow(@"PCI\VEN_1E4B&DEV_1603\1"                   , "stornvme", ProbeStrategy.PciNvmeProbe, false)]
        [DataRow("/sys/devices/virtual/nvme-fabrics/ctl/nvme1", "nvme"    , ProbeStrategy.PciNvmeProbe, false)]
        [DataRow("/tmp/0000:05:00.0/nvme/nvme1"               , "nvme"    , ProbeStrategy.PciNvmeProbe, false)]
        [DataRow(@"PCI\VEN_1E4B&DEV_1602\1"                   , "stornvme", ProbeStrategy.PciNvmeProbe, true )]
        public void IgnoresNonNativeOrUnverifiedPaths(string parent, string service, ProbeStrategy strategy, bool isUsb)
        {
            // Arrange
            var device = CreateDevice("Samsung SSD 990 PRO 1TB", "8888888", 0x1E4B);
            device.ParentInstanceID   = parent;
            device.Controller.Service = service;
            device.ProbeStrategy      = strategy;
            device.IsUsbConnected     = isUsb;

            // Act
            var result = StorageNvmeAuthenticityProbe.Evaluate(device);

            // Assert
            Assert.IsNull(result);
        }

        /// <summary>
        /// Verifies that the Solidigm native driver is treated as a direct NVMe endpoint, like StorNVMe.
        /// </summary>
        [TestMethod]
        public void SolidigmNativeDriverYieldsControllerFinding()
        {
            // Arrange
            var device = CreateDevice("Samsung SSD 980 PRO 2TB", "5B2QGXA7", 0x1E4B);
            device.Controller.Service = ControllerServiceNames.Solidnvm;

            // Act
            var result = StorageNvmeAuthenticityProbe.Evaluate(device);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.HasControllerMismatch);
            Assert.AreEqual((ushort)0x1E4B, result.ControllerVendorID);
        }

        /// <summary>
        /// Verifies that unsupported OEM models and unknown or virtual PCI vendors do not produce an alert.
        /// </summary>
        /// <param name="model">The controller-reported model.</param>
        /// <param name="vendorID">The platform's PCI vendor ID.</param>
        [TestMethod]
        [DataRow("SAMSUNG MZVL21T0HCLR-00B00"   , 0x1E4B)]
        [DataRow("Samsung SSD 990 PRO 1TB - OEM", 0x1E4B)]
        [DataRow("Samsung SSD 990 PRO 1TB"      , 0x1B36)]
        [DataRow("Samsung SSD 990 PRO 1TB"      , 0xFFFF)]
        public void IgnoresUnlistedModelsAndVendors(string model, int vendorID)
        {
            // Arrange
            var device = CreateDevice(model, "8888888", (ushort)vendorID);

            // Act
            var result = StorageNvmeAuthenticityProbe.Evaluate(device);

            // Assert
            Assert.IsNull(result);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a synthetic NVMe snapshot with a native Windows PCI controller.
        /// </summary>
        /// <param name="model">The model to encode in the Identify Controller data.</param>
        /// <param name="firmware">The firmware to encode in the Identify Controller data.</param>
        /// <param name="vendorID">The endpoint's PCI vendor ID.</param>
        /// <returns>The storage device containing the synthetic data.</returns>
        private static StorageDevice CreateDevice(string model, string firmware, ushort vendorID)
        {
            var hardwareID = @"PCI\VEN_" + vendorID.ToString("X4", CultureInfo.InvariantCulture) + "&DEV_1602";

            var device     = new StorageDevice
            {
                BusType          = StorageBusType.Nvme,
                TransportKind    = StorageTransportKind.Nvme,
                ProbeStrategy    = ProbeStrategy.PciNvmeProbe,
                ParentInstanceID = hardwareID + @"\1",
            };

            device.Controller.Service    = ControllerServiceNames.StorNvme;
            device.Controller.HardwareID = hardwareID;

            var identify = new byte[4096];

            // Keep the Identify VID at Samsung's ID even if the PCI endpoint is from another manufacturer.
            identify[0] = 0x4D;
            identify[1] = 0x14;

            Encoding.ASCII.GetBytes(model   , 0, model.Length   , identify, 24);
            Encoding.ASCII.GetBytes(firmware, 0, firmware.Length, identify, 64);

            device.Nvme.IdentifyControllerData = identify;

            return device;
        }

        #endregion
    }
}
