// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Reporting;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Pnp
{
    /// <summary>
    /// Verifies the behavior of storage PnP coverage.
    /// </summary>
    [TestClass]
    public sealed class StoragePnpCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that PnP disk node initializes every text property.
        /// </summary>
        [TestMethod]
        public void PnpDiskNodeInitializesEveryTextProperty()
        {
            // Arrange
            var node = new PnpDiskNode();

            // Act and assert
            Assert.AreEqual(string.Empty, node.DevicePath          );
            Assert.AreEqual(string.Empty, node.DeviceInstanceID    );
            Assert.AreEqual(string.Empty, node.ParentInstanceID    );
            Assert.AreEqual(string.Empty, node.DeviceDescription   );
            Assert.AreEqual(string.Empty, node.FriendlyName        );
            Assert.AreEqual(string.Empty, node.HardwareID          );
            Assert.AreEqual(string.Empty, node.ParentHardwareID    );
            Assert.AreEqual(string.Empty, node.ParentClass         );
            Assert.AreEqual(string.Empty, node.ParentService       );
            Assert.AreEqual(string.Empty, node.ParentDisplayName   );
            Assert.AreEqual(string.Empty, node.ControllerIdentifier);

            node.DevicePath           = "path";
            node.DeviceInstanceID     = "instance";
            node.ParentInstanceID     = "parent";
            node.DeviceDescription    = "description";
            node.FriendlyName         = "friendly";
            node.HardwareID           = "hardware";
            node.ParentHardwareID     = "parent-hardware";
            node.ParentClass          = "class";
            node.ParentService        = "service";
            node.ParentDisplayName    = "display";
            node.ControllerIdentifier = "identifier";

            Assert.AreEqual("path"           , node.DevicePath          );
            Assert.AreEqual("instance"       , node.DeviceInstanceID    );
            Assert.AreEqual("parent"         , node.ParentInstanceID    );
            Assert.AreEqual("description"    , node.DeviceDescription   );
            Assert.AreEqual("friendly"       , node.FriendlyName        );
            Assert.AreEqual("hardware"       , node.HardwareID          );
            Assert.AreEqual("parent-hardware", node.ParentHardwareID    );
            Assert.AreEqual("class"          , node.ParentClass         );
            Assert.AreEqual("service"        , node.ParentService       );
            Assert.AreEqual("display"        , node.ParentDisplayName   );
            Assert.AreEqual("identifier"     , node.ControllerIdentifier);
        }

        /// <summary>
        /// Verifies that vendor ID parser covers USB ti revision overrides and malformed segments.
        /// </summary>
        [TestMethod]
        public void VendorIDParserCoversUsbTiRevisionOverridesAndMalformedSegments()
        {
            // Act and assert
            Assert.IsFalse(VendorIDParser.TryParse(
                @"USB_TI\VID_1234&PID_ABCD&REV_7F00",
                out var vendor,
                out var device,
                out var revision,
                out var usb));

            Assert.IsNull(vendor);
            Assert.IsNull(device);
            Assert.IsNull(revision);

            Assert.IsTrue(usb);

            Assert.IsTrue(VendorIDParser.TryParse(
                @"PCI\VEN_1234&DEV_5678&SUBSYS_ABCD&REV_02",
                out vendor,
                out device,
                out revision,
                out usb));

            Assert.AreEqual((ushort)0x02, revision);

            Assert.IsFalse(usb);

            Assert.IsTrue(VendorIDParser.TryParse(@"PCI\VEN_1234&DEV_5678&SUBSYS_ABCD", out _, out _, out revision, out _));

            Assert.AreEqual((ushort)0xABCD, revision);

            string[] malformed =
            {
                string.Empty,
                " ",
                @"PCI\VEN_1234",
                @"PCI\VEN_ZZZZ&DEV_1234",
                @"PCI\VEN_1234&DEV_ZZZZ",
                @"USB\VID_12&PID_1234",
                @"SCSI\VEN_1234&DEV_5678"
            };

            foreach (var value in malformed)
            {
                Assert.IsFalse(VendorIDParser.TryParse(value, out _, out _, out _, out _), value);
            }
        }

        /// <summary>
        /// Verifies that Linux sysfs enumeration rules skip virtual devices and classify NVMe nodes.
        /// </summary>
        [TestMethod]
        public void LinuxSysfsEnumerationRulesSkipVirtualDevicesAndClassifyNvmeNodes()
        {
            // Arrange
            string[] skipped = { null, string.Empty, "loop0", "RAM1", "zram0", "dm-0", "md127", "fd0" };

            // Act and assert
            foreach (var name in skipped)
            {
                Assert.IsTrue(LinuxSysfsDiskEnumerator.ShouldSkipBlockDevice(name));
            }

            Assert.IsFalse(LinuxSysfsDiskEnumerator.ShouldSkipBlockDevice("sda"));

            var root            = Path.Combine(Path.GetTempPath(), "blacksharp-storage-pnp-" + Guid.NewGuid().ToString("N"));
            var block           = Path.Combine(root , "nvme0n1");
            var deviceDirectory = Path.Combine(block, "device" );

            try
            {
                Directory.CreateDirectory(deviceDirectory);

                File.WriteAllText(Path.Combine(root, "vendor"), "0xNOPE\n");
                File.WriteAllText(Path.Combine(root, "device"), "0x1234\n");

                var node = LinuxSysfsDiskEnumerator.CreateNode(block, "nvme0n1", "/dev/nvme0n1");

                Assert.AreEqual(ControllerClassNames.ScsiAdapter, node.ParentClass);
                Assert.AreEqual(string.Empty                    , node.HardwareID );

                Assert.IsFalse(string.IsNullOrWhiteSpace(node.ControllerIdentifier));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Publishes only supported block entries with corresponding device nodes.
        /// </summary>
        [TestMethod]
        public void LinuxSysfsScanSkipsVirtualEntriesAndMissingDeviceNodes()
        {
            // Arrange
            var root       = Path.Combine(Path.GetTempPath(), "blacksharp-storage-pnp-" + Guid.NewGuid().ToString("N"));
            var blockRoot  = Path.Combine(root, "block");
            var deviceRoot = Path.Combine(root, "dev");
            var disk       = Path.Combine(blockRoot, "sda", "device");
            var devicePath = Path.Combine(deviceRoot, "sda");

            try
            {
                Directory.CreateDirectory(disk);
                Directory.CreateDirectory(Path.Combine(blockRoot, "sdb"));
                Directory.CreateDirectory(Path.Combine(blockRoot, "loop0"));
                Directory.CreateDirectory(deviceRoot);
                File.WriteAllText(devicePath, string.Empty);
                File.WriteAllText(Path.Combine(deviceRoot, "loop0"), string.Empty);
                File.WriteAllText(Path.Combine(disk, "model"), "Synthetic media\n");

                // Act
                var missing = LinuxSysfsDiskEnumerator.EnumerateDiskInterfaces(Path.Combine(root, "missing"), deviceRoot);
                var entries = LinuxSysfsDiskEnumerator.EnumerateDiskInterfaces(blockRoot, deviceRoot);

                // Assert
                Assert.IsEmpty(missing);
                Assert.HasCount(1, entries);
                Assert.AreEqual(devicePath, entries[0].DevicePath);
                Assert.AreEqual("Synthetic media", entries[0].FriendlyName);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that Linux sysfs create node reads metadata and builds hardware identity.
        /// </summary>
        [TestMethod]
        public void LinuxSysfsCreateNodeReadsMetadataAndBuildsHardwareIdentity()
        {
            // Arrange
            var root  = Path.Combine(Path.GetTempPath(), "blacksharp-storage-pnp-" + Guid.NewGuid().ToString("N"));
            var pci   = Path.Combine(root              , "pci"                                                   );
            var block = Path.Combine(pci, "block", "sda");

            // Act
            var deviceDirectory = Path.Combine(block, "device");

            // Assert
            try
            {
                Directory.CreateDirectory(deviceDirectory);
                Directory.CreateDirectory(Path.Combine(deviceDirectory, "driver"));
                Directory.CreateDirectory(Path.Combine(deviceDirectory, "subsystem"));

                File.WriteAllText(Path.Combine(deviceDirectory, "model") , " Test Disk \n"           );
                File.WriteAllText(Path.Combine(deviceDirectory, "rev")   , " 1.2 \n"                 );
                File.WriteAllText(Path.Combine(deviceDirectory, "serial"), " SERIAL \n"              );
                File.WriteAllText(Path.Combine(pci, "vendor")            , "0x8086\n"                );
                File.WriteAllText(Path.Combine(pci, "device")            , "0x1234\n"                );
                File.WriteAllText(Path.Combine(pci, "revision")          , "0x0A\n"                  );
                File.WriteAllText(Path.Combine(pci, "label")             , "PCI Storage Controller\n");

                var node = LinuxSysfsDiskEnumerator.CreateNode(block, "sda", "/dev/sda");

                Assert.AreEqual("/dev/sda"                      , node.DevicePath       );
                Assert.AreEqual("Test Disk 1.2"                 , node.DeviceDescription);
                Assert.AreEqual("Test Disk"                     , node.FriendlyName     );
                Assert.AreEqual(@"PCI\VEN_8086&DEV_1234&REV_0A" , node.HardwareID       );
                Assert.AreEqual(node.HardwareID                 , node.ParentHardwareID );
                Assert.AreEqual(ControllerClassNames.ScsiAdapter, node.ParentClass      );
                Assert.AreEqual("driver"                        , node.ParentService    );
                Assert.AreEqual("PCI Storage Controller"        , node.ParentDisplayName);

                StringAssert.StartsWith(node.ControllerIdentifier, "DRI-");

                Assert.IsFalse(string.IsNullOrWhiteSpace(node.DeviceInstanceID));
                Assert.IsFalse(string.IsNullOrWhiteSpace(node.ParentInstanceID));

            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that Linux sysfs create node handles missing files and invalid paths.
        /// </summary>
        [TestMethod]
        public void LinuxSysfsCreateNodeHandlesMissingFilesAndInvalidPaths()
        {
            // Act
            var node = LinuxSysfsDiskEnumerator.CreateNode("missing-directory", "sda", "/dev/sda");

            // Assert
            Assert.AreEqual("/dev/sda"                      , node.DevicePath  );
            Assert.AreEqual("sda"                           , node.FriendlyName);
            Assert.AreEqual(string.Empty                    , node.HardwareID  );
            Assert.AreEqual(ControllerClassNames.ScsiAdapter, node.ParentClass );

            Assert.IsFalse(string.IsNullOrWhiteSpace(node.ControllerIdentifier));
        }

        /// <summary>
        /// Verifies that the report lists comma-separated controller IDs in registry order and that PCI fields remain parseable.
        /// </summary>
        [TestMethod]
        public void WindowsPnpHardwareIDListPreservesEntriesInReportAndPciIdentity()
        {
            // Arrange
            const string firstID  = @"PCI\VEN_1234&DEV_5678&SUBSYS_12345678&REV_01";
            const string secondID = @"PCI\VEN_1234&DEV_5678&REV_01";
            const string thirdID  = @"PCI\CC_010802";

            var rawIDs = Encoding.Unicode.GetBytes(firstID + "\0" + secondID + "\0" + thirdID + "\0\0");
            var device = new StorageDevice();

            // Act
            device.Controller.HardwareID = PnpDiskEnumerator.DecodeRegistryPropertyString(rawIDs, rawIDs.Length, AdvApi32.RegMultiSz);

            var report = StorageHardwareReportBuilder.Build(device);
            var parsed = VendorIDParser.TryParse(device.Controller.HardwareID, out var vendor, out var product, out var revision, out var usb);

            // Assert
            Assert.AreEqual(firstID + ", " + secondID + ", " + thirdID, device.Controller.HardwareID);

            StringAssert.Contains(report, "HardwareID: " + device.Controller.HardwareID);

            Assert.AreEqual(-1, report.IndexOf('\0'));

            Assert.IsTrue(parsed);
            Assert.IsFalse(usb  );

            Assert.AreEqual((ushort)0x1234, vendor  );
            Assert.AreEqual((ushort)0x5678, product );
            Assert.AreEqual((ushort)0x01  , revision);
        }

        /// <summary>
        /// Verifies the decoded text for a padded single-string property and an empty multi-string property.
        /// </summary>
        /// <param name="propertyValue">The property text including its NUL padding.</param>
        /// <param name="propertyType">The Windows registry type of the simulated property.</param>
        /// <param name="expected">The expected decoded text.</param>
        [TestMethod]
        [DataRow("  stornvme  \0", AdvApi32.RegSz, "stornvme")]
        [DataRow("\0\0", AdvApi32.RegMultiSz, "")]
        public void WindowsPnpRegistryStringsTrimSingleValuesAndOmitEmptyLists(string propertyValue, uint propertyType, string expected)
        {
            // Arrange
            var bytes = Encoding.Unicode.GetBytes(propertyValue);

            // Act
            var value = PnpDiskEnumerator.DecodeRegistryPropertyString(bytes, bytes.Length, propertyType);

            // Assert
            Assert.AreEqual(expected, value);
        }

        /// <summary>
        /// Verifies that Windows PnP native helpers return empty for invalid handles and device instances.
        /// </summary>
        [TestMethod]
        public void WindowsPnpNativeHelpersReturnEmptyForInvalidHandlesAndDeviceInstances()
        {
            if (!PlatformOperatingSystem.IsWindows())
            {
                return;
            }

            // Arrange
            var info = new DeviceInfoData();

            // Act and assert
            Assert.AreEqual(string.Empty, PnpDiskEnumerator.GetSetupDiInstanceID(IntPtr.Zero, ref info));
            Assert.AreEqual(
                string.Empty,
                PnpDiskEnumerator.GetSetupDiPropertyString(IntPtr.Zero, ref info, SetupApi.SpdrpDeviceDescription));
            Assert.AreEqual(string.Empty, PnpDiskEnumerator.GetDeviceID(uint.MaxValue));
            Assert.AreEqual(
                string.Empty,
                PnpDiskEnumerator.GetDevNodeRegistryPropertyString(uint.MaxValue, CfgMgr32.CrpHardwareId));
            Assert.AreEqual(
                string.Empty,
                PnpDiskEnumerator.GetRawDevNodeRegistryPropertyString(uint.MaxValue, uint.MaxValue));
            Assert.AreEqual(string.Empty, PnpDiskEnumerator.GetParentDisplayName(uint.MaxValue)             );
            Assert.AreEqual(string.Empty, PnpDiskEnumerator.BuildControllerIdentifier(uint.MaxValue, "stor"));
        }

        #endregion
    }
}
