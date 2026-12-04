// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Reader;
using static BlackSharp.Hardware.SMBIOS.Tests.TestSupport.SMBIOSTestData;

namespace BlackSharp.Hardware.SMBIOS.Tests.Reader
{
    /// <summary>
    /// Verifies the behavior of Linux SMBIOS reader.
    /// </summary>
    [TestClass]
    public sealed class LinuxSMBIOSReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that the Linux DMI reader accepts an SMBIOS 3 entry point.
        /// </summary>
        [TestMethod]
        public void ReadsLinuxDmiTableWithSmbios3EntryPoint()
        {
            // Arrange
            var directory = CreateTemporaryDirectory();
            var tablePath = Path.Combine(directory, "DMI");

            // Act
            var entryPointPath = Path.Combine(directory, "smbios_entry_point");

            // Assert
            try
            {
                File.WriteAllBytes(tablePath, CreateEndOfTable());
                File.WriteAllBytes(entryPointPath, CreateSMBIOS3EntryPoint(3, 7, 1));

                var reader = new LinuxSMBIOSReader(tablePath, entryPointPath);
                var data   = reader.GetSMBIOSData();

                Assert.AreEqual(new SMBIOSVersion(3, 7)       , data.Version                    );
                Assert.AreEqual((byte)1                       , data.DMIRevision                );
                Assert.AreEqual(1                             , data.Structures.Count           );
                Assert.AreEqual(SMBIOSStructureType.EndOfTable, data.Structures[0].StructureType);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        /// Verifies that returns empty data when Linux DMI table is unavailable.
        /// </summary>
        [TestMethod]
        public void ReturnsEmptyDataWhenLinuxDmiTableIsUnavailable()
        {
            // Act
            var directory = CreateTemporaryDirectory();

            // Assert
            try
            {
                var reader = new LinuxSMBIOSReader(
                    Path.Combine(directory, "missing-DMI"),
                    Path.Combine(directory, "missing-entry-point"));

                Assert.AreSame(SMBIOSData.Empty, reader.GetSMBIOSData());
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates an SMBIOS 3 entry point for the reader tests.
        /// </summary>
        /// <param name="major">The major used by the operation.</param>
        /// <param name="minor">The minor used by the operation.</param>
        /// <param name="dmiRevision">The DMI revision used by the operation.</param>
        /// <returns>The encoded SMBIOS 3 entry-point bytes.</returns>
        private static byte[] CreateSMBIOS3EntryPoint(byte major, byte minor, byte dmiRevision)
        {
            var result = new byte[0x18];
            var anchor = "_SM3_";

            for (int index = 0; index < anchor.Length; ++index)
            {
                result[index] = (byte)anchor[index];
            }

            result[6] = (byte)result.Length;
            result[7] = major;
            result[8] = minor;
            result[9] = dmiRevision;

            return result;
        }

        /// <summary>
        /// Verifies that create temporary directory.
        /// </summary>
        /// <returns>A new temporary directory instance.</returns>
        private static string CreateTemporaryDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.SMBIOS.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        #endregion
    }
}
