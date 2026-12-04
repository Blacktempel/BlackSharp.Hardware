// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Detection;
using BlackSharp.Hardware.GPU.Provider;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Tests.Detection
{
    /// <summary>
    /// Verifies the behavior of Linux GPU device enumerator.
    /// </summary>
    [TestClass]
    public sealed class LinuxGPUDeviceEnumeratorTests
    {
        #region Public

        /// <summary>
        /// Verifies that enumerates display class PCI devices and ignores other classes.
        /// </summary>
        [TestMethod]
        public void EnumeratesDisplayClassPciDevicesAndIgnoresOtherClasses()
        {
            // Act
            var root = CreateTemporarySysfsRoot();

            // Assert
            try
            {
                var pciRoot = Path.Combine(root, "bus", "pci", "devices");

                CreatePciDevice(
                    Path.Combine(pciRoot, "pci-device-0"),
                    "0x030000",
                    "0x10de",
                    "0x2684",
                    "0x1043",
                    "0x88e2",
                    "0xa1",
                    "nvidia",
                    "0000:01:00.0");
                CreatePciDevice(
                    Path.Combine(pciRoot, "pci-device-1"),
                    "0x020000",
                    "0x8086",
                    "0x125c",
                    null,
                    null,
                    null,
                    "igc",
                    "0000:02:00.0");

                var identity = CreateEnumerator(root).GetDisplayAdapters().Single();

                Assert.AreEqual(0                                              , identity.Index                );
                Assert.AreEqual(0x10DE                                         , identity.VendorID             );
                Assert.AreEqual(0x2684                                         , identity.DeviceID             );
                Assert.AreEqual((ushort?)0x1043                                , identity.SubsystemVendorID    );
                Assert.AreEqual((ushort?)0x88E2                                , identity.SubsystemDeviceID    );
                Assert.AreEqual((byte?)0xA1                                    , identity.RevisionID           );
                Assert.AreEqual("NVIDIA"                                       , identity.Manufacturer         );
                Assert.AreEqual("nvidia"                                       , identity.Service              );
                Assert.AreEqual("0000:01:00.0"                                 , identity.PciAddress.ToString());
                Assert.AreEqual(@"PCI\VEN_10DE&DEV_2684&SUBSYS_88E21043&REV_A1", identity.DeviceInstanceID     );
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that adds DRM devices and deduplicates them by PCI address.
        /// </summary>
        [TestMethod]
        public void AddsDrmDevicesAndDeduplicatesThemByPciAddress()
        {
            // Act
            var root = CreateTemporarySysfsRoot();

            // Assert
            try
            {
                CreatePciDevice(
                    Path.Combine(root, "bus", "pci", "devices", "pci-device-0"),
                    "0x030000",
                    "0x10de",
                    "0x2684",
                    null,
                    null,
                    null,
                    "nvidia",
                    "0000:01:00.0");
                CreatePciDevice(
                    Path.Combine(root, "class", "drm", "card0", "device"),
                    "0x030000",
                    "0x10de",
                    "0x2684",
                    null,
                    null,
                    null,
                    "nvidia",
                    "0000:01:00.0");
                CreatePciDevice(
                    Path.Combine(root, "class", "drm", "card1", "device"),
                    "0x038000",
                    "0x1002",
                    "0x744c",
                    null,
                    null,
                    null,
                    "amdgpu",
                    "0000:03:00.0");
                Directory.CreateDirectory(Path.Combine(root, "class", "drm", "card1-DP-1"));

                var identities = CreateEnumerator(root).GetDisplayAdapters();

                Assert.AreEqual(2             , identities.Count                   );
                Assert.AreEqual("0000:01:00.0", identities[0].PciAddress.ToString());
                Assert.AreEqual("0000:03:00.0", identities[1].PciAddress.ToString());
                Assert.AreEqual(1             , identities[1].Index                );
                Assert.AreEqual("amdgpu"      , identities[1].Service              );
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that missing or malformed sysfs entries return no devices.
        /// </summary>
        [TestMethod]
        public void MissingOrMalformedSysfsEntriesReturnNoDevices()
        {
            // Act
            var missingRoot = Path.Combine(Path.GetTempPath(), "BlackSharp.Driver.GPU.Tests", Guid.NewGuid().ToString("N"));

            // Assert
            Assert.AreEqual(0, CreateEnumerator(missingRoot).GetDisplayAdapters().Count);

            var root = CreateTemporarySysfsRoot();

            try
            {
                var malformed = Path.Combine(root, "bus", "pci", "devices", "pci-device-0");

                Directory.CreateDirectory(malformed);
                File.WriteAllText(Path.Combine(malformed, "class"), "not-a-class");

                Assert.AreEqual(0, CreateEnumerator(root).GetDisplayAdapters().Count);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that factory selects platform enumerator.
        /// </summary>
        [TestMethod]
        public void FactorySelectsPlatformEnumerator()
        {
            // Arrange
            var options = new GPUHardwareProviderOptions();

            // Act and assert
            Assert.IsInstanceOfType(
                GPUDeviceEnumeratorFactory.Create(OSPlatform.Windows, options),
                typeof(WindowsGPUDeviceEnumerator));
            Assert.IsInstanceOfType(
                GPUDeviceEnumeratorFactory.Create(OSPlatform.Linux, options),
                typeof(LinuxGPUDeviceEnumerator));

            Assert.AreEqual(
                0,
                GPUDeviceEnumeratorFactory
                    .Create(OSPlatform.Create("TEST"), options)
                    .GetDisplayAdapters()
                    .Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create enumerator.
        /// </summary>
        /// <param name="sysfsRoot">The sysfs root used by the operation.</param>
        /// <returns>A new enumerator instance.</returns>
        private static LinuxGPUDeviceEnumerator CreateEnumerator(string sysfsRoot)
        {
            return new LinuxGPUDeviceEnumerator(sysfsRoot);
        }

        /// <summary>
        /// Verifies that create PCI device.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="classCode">The class code used by the operation.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <param name="subsystemVendorID">The subsystem vendor identifier.</param>
        /// <param name="subsystemDeviceID">The subsystem device identifier.</param>
        /// <param name="revisionID">The revision identifier.</param>
        /// <param name="driver">The driver used by the operation.</param>
        /// <param name="pciSlotName">The PCI slot name used by the operation.</param>
        private static void CreatePciDevice(
            string path,
            string classCode,
            string vendorID,
            string deviceID,
            string subsystemVendorID,
            string subsystemDeviceID,
            string revisionID,
            string driver,
            string pciSlotName)
        {
            Directory.CreateDirectory(path);

            File.WriteAllText(Path.Combine(path, "class" ), classCode);
            File.WriteAllText(Path.Combine(path, "vendor"), vendorID );
            File.WriteAllText(Path.Combine(path, "device"), deviceID );

            WriteOptionalFile(path, "subsystem_vendor", subsystemVendorID);
            WriteOptionalFile(path, "subsystem_device", subsystemDeviceID);
            WriteOptionalFile(path, "revision"        , revisionID);

            File.WriteAllText(Path.Combine(path, "uevent"), "DRIVER=" + driver + "\nPCI_SLOT_NAME=" + pciSlotName + "\n");
        }

        /// <summary>
        /// Verifies that create temporary sysfs root.
        /// </summary>
        /// <returns>A new temporary sysfs root instance.</returns>
        private static string CreateTemporarySysfsRoot()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Driver.GPU.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// Verifies that write optional file.
        /// </summary>
        /// <param name="directory">The directory used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteOptionalFile(string directory, string name, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                File.WriteAllText(Path.Combine(directory, name), value);
            }
        }

        #endregion
    }
}
