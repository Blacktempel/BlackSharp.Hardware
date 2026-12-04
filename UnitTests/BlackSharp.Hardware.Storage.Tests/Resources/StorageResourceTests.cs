// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.PCI;
using BlackSharp.Hardware.Storage.Usb;
using BlackSharp.Hardware.Storage.Utilities;
using System.IO.Compression;

namespace BlackSharp.Hardware.Storage.Tests.Resources
{
    /// <summary>
    /// Verifies the behavior of storage resource.
    /// </summary>
    [TestClass]
    public sealed class StorageResourceTests
    {
        #region Public

        /// <summary>
        /// Verifies that assembly contains both compressed hardware ID databases.
        /// </summary>
        [TestMethod]
        public void AssemblyContainsBothCompressedHardwareIDDatabases()
        {
            // Arrange
            var assembly = typeof(StorageDevice).Assembly;

            // Act
            var resources = assembly.GetManifestResourceNames();

            // Assert
            CollectionAssert.Contains(resources, "BlackSharp.Hardware.Storage.Resources.pci.ids.gz");
            CollectionAssert.Contains(resources, "BlackSharp.Hardware.Storage.Resources.usb.ids.gz");
        }

        /// <summary>
        /// Verifies that compressed hardware ID database can be read.
        /// </summary>
        /// <param name="resourceName">The resource name used by the operation.</param>
        /// <param name="expectedText">The expected text used by the operation.</param>
        [TestMethod]
        [DataRow("BlackSharp.Hardware.Storage.Resources.pci.ids.gz", "8086  Intel Corporation")]
        [DataRow("BlackSharp.Hardware.Storage.Resources.usb.ids.gz", "152d  JMicron Technology Corp.")]
        public void CompressedHardwareIDDatabaseCanBeRead(string resourceName, string expectedText)
        {
            // Act
            using GZipStream stream = ResourceExtractor.GetResourceFileGZipStream(resourceName);

            // Assert
            Assert.IsNotNull(stream);

            using var reader = new StreamReader(stream);

            var content = reader.ReadToEnd();

            StringAssert.Contains(content, expectedText);

            Assert.IsTrue(content.Length > 100_000);
        }

        /// <summary>
        /// Verifies that missing compressed resource returns null.
        /// </summary>
        [TestMethod]
        public void MissingCompressedResourceReturnsNull()
        {
            // Act and assert
            Assert.IsNull(ResourceExtractor.GetResourceFileGZipStream("missing.resource.gz"));
            Assert.IsNull(ResourceExtractor.GetResourceFileGZipStream(null));
        }

        /// <summary>
        /// Verifies that PCI database resolves known vendor and device.
        /// </summary>
        [TestMethod]
        public void PciDatabaseResolvesKnownVendorAndDevice()
        {
            // Act and assert
            Assert.IsTrue(PCIIDReader.Vendors.Count > 1000);
            Assert.IsTrue(PCIIDReader.TryGetVendorAndDeviceName(0x8086, 0x0007, out var vendor, out var device));

            Assert.AreEqual("Intel Corporation", vendor);
            Assert.AreEqual("82379AB"          , device);

            Assert.IsFalse(PCIIDReader.TryGetVendorAndDeviceName(0x0000, 0xFFFF, out vendor, out device));

            Assert.AreEqual(string.Empty, vendor);
            Assert.AreEqual(string.Empty, device);
        }

        /// <summary>
        /// Verifies that USB database resolves known vendor and product.
        /// </summary>
        [TestMethod]
        public void UsbDatabaseResolvesKnownVendorAndProduct()
        {
            // Act and assert
            Assert.IsTrue(USBIDReader.Vendors.Count > 1000);
            Assert.IsTrue(USBIDReader.TryGetVendorAndDeviceName(0x152D, 0x0578, out var vendor, out var device));

            StringAssert.StartsWith(vendor, "JMicron Technology Corp.");

            Assert.AreEqual("JMS578 SATA 6Gb/s", device);

            Assert.IsFalse(USBIDReader.TryGetVendorAndDeviceName(0xFFFF, 0xFFFF, out vendor, out device));

            Assert.AreEqual(string.Empty, vendor);
            Assert.AreEqual(string.Empty, device);
        }

        #endregion
    }
}
