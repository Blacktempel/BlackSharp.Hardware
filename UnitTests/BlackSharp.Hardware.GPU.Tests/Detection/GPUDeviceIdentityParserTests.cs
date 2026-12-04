// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Detection;

namespace BlackSharp.Hardware.GPU.Tests.Detection
{
    /// <summary>
    /// Verifies the behavior of GPU device identity parser.
    /// </summary>
    [TestClass]
    public sealed class GPUDeviceIdentityParserTests
    {
        #region Public

        /// <summary>
        /// Verifies that try create PCI address uses bus and encoded address.
        /// </summary>
        [TestMethod]
        public void TryCreatePciAddress_UsesBusAndEncodedAddress()
        {
            // Act
            var address = GPUDeviceIdentityParser.TryCreatePciAddress(3, 0x00020001, string.Empty, string.Empty);

            // Assert
            Assert.IsNotNull(address);

            Assert.AreEqual("0000:03:02.1", address.ToString());
        }

        /// <summary>
        /// Verifies that try parse hardware IDs extracts PCI identity.
        /// </summary>
        [TestMethod]
        public void TryParseHardwareIDs_ExtractsPciIdentity()
        {
            // Act
            var result = GPUDeviceIdentityParser.TryParseHardwareIDs(
                new[]
                {
                    @"PCI\VEN_1002&DEV_744C&SUBSYS_0E3B1002&REV_C8",
                },
                out var vendorID,
                out var deviceID,
                out var subsystemVendorID,
                out var subsystemDeviceID,
                out var revisionID);

            // Assert
            Assert.IsTrue(result);

            Assert.AreEqual((ushort)0x1002, vendorID         );
            Assert.AreEqual((ushort)0x744C, deviceID         );
            Assert.AreEqual((ushort)0x1002, subsystemVendorID);
            Assert.AreEqual((ushort)0x0E3B, subsystemDeviceID);
            Assert.AreEqual((byte)0xC8    , revisionID       );
        }

        /// <summary>
        /// Verifies that try parse hardware IDs skips invalid entries and allows minimal PCI identity.
        /// </summary>
        [TestMethod]
        public void TryParseHardwareIDs_SkipsInvalidEntriesAndAllowsMinimalPciIdentity()
        {
            // Act
            var result = GPUDeviceIdentityParser.TryParseHardwareIDs(
                new[]
                {
                    string.Empty,
                    "USB\\VID_1234&PID_5678",
                    @"PCI\VEN_10DE&DEV_2684",
                },
                out var vendorID,
                out var deviceID,
                out var subsystemVendorID,
                out var subsystemDeviceID,
                out var revisionID);

            // Assert
            Assert.IsTrue(result);

            Assert.AreEqual((ushort)0x10DE, vendorID);
            Assert.AreEqual((ushort)0x2684, deviceID);

            Assert.IsFalse(subsystemVendorID.HasValue);
            Assert.IsFalse(subsystemDeviceID.HasValue);
            Assert.IsFalse(revisionID.HasValue);
        }

        /// <summary>
        /// Verifies that try parse hardware IDs returns false when no PCI identity exists.
        /// </summary>
        [TestMethod]
        public void TryParseHardwareIDs_ReturnsFalseWhenNoPciIdentityExists()
        {
            // Act
            var result = GPUDeviceIdentityParser.TryParseHardwareIDs(
                new[] { "USB\\VID_1234&PID_5678" },
                out var vendorID,
                out var deviceID,
                out var subsystemVendorID,
                out var subsystemDeviceID,
                out var revisionID);

            // Assert
            Assert.IsFalse(result);

            Assert.AreEqual((ushort)0, vendorID);
            Assert.AreEqual((ushort)0, deviceID);

            Assert.IsFalse(subsystemVendorID.HasValue);
            Assert.IsFalse(subsystemDeviceID.HasValue);
            Assert.IsFalse(revisionID.HasValue);
        }

        /// <summary>
        /// Verifies that try create PCI address falls back to location information.
        /// </summary>
        [TestMethod]
        public void TryCreatePciAddress_FallsBackToLocationInformation()
        {
            // Act
            var address = GPUDeviceIdentityParser.TryCreatePciAddress(null, null, "PCI bus 5, device 2, function 1", string.Empty);

            // Assert
            Assert.IsNotNull(address);

            Assert.AreEqual("0000:05:02.1", address.ToString());
        }

        /// <summary>
        /// Verifies that try create PCI address uses last PCI location path when address is missing.
        /// </summary>
        [TestMethod]
        public void TryCreatePciAddress_UsesLastPciLocationPathWhenAddressIsMissing()
        {
            // Act
            var address = GPUDeviceIdentityParser.TryCreatePciAddress(
                7,
                null,
                string.Empty,
                "ACPI(_SB_)#ACPI(PCI0)#PCI(0300)#PCI(1F02)");

            // Assert
            Assert.IsNotNull(address);

            Assert.AreEqual("0000:07:1F.2", address.ToString());
        }

        #endregion
    }
}
