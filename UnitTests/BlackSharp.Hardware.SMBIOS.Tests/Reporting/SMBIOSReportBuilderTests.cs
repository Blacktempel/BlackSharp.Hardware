// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Parsing;
using BlackSharp.Hardware.SMBIOS.Reporting;
using System.Text;
using static BlackSharp.Hardware.SMBIOS.Tests.TestSupport.SMBIOSTestData;

namespace BlackSharp.Hardware.SMBIOS.Tests.Reporting
{
    /// <summary>
    /// Verifies the behavior of SMBIOS report builder.
    /// </summary>
    [TestClass]
    public sealed class SMBIOSReportBuilderTests
    {
        #region Public

        /// <summary>
        /// Verifies that report contains table data and only non standard unstructured data.
        /// </summary>
        [TestMethod]
        public void Build_ReportContainsTableDataAndOnlyNonStandardUnstructuredData()
        {
            // Arrange
            var baseboard = CreateStructure(
                new byte[]
                {
                    2, 0x0F, 0x34, 0x12,
                    1, 2, 3, 4, 5,
                    (byte)SMBIOSBaseboardFeatureFlags.HostingBoard,
                    6,
                    0x78, 0x56,
                    (byte)SMBIOSBaseboardType.Motherboard,
                    0,
                },
                "Board Vendor",
                "Board Product",
                "Board Version",
                "Board Serial",
                "Board Asset",
                "Board Location");
            var oem = CreateStructure(
                new byte[] { 200, 5, 0xAA, 0x55, 0x7F },
                "OEM Diagnostic String");
            var rawData = CreateRawSMBIOSData(3, 9, 0x42, false, baseboard, oem, CreateEndOfTable());
            var data    = SMBIOSParser.ParseRawSMBIOSData(rawData);

            // Act
            var report = SMBIOSReportBuilder.Build(data);

            // Assert
            StringAssert.Contains(report, "SMBIOS"                    );
            StringAssert.Contains(report, "Version: 3.9"              );
            StringAssert.Contains(report, "DMIRevision: 0x42"         );
            StringAssert.Contains(report, "TableData"                 );
            StringAssert.Contains(report, "Manufacturer: Board Vendor");
            StringAssert.Contains(report, "ProductName: Board Product");
            StringAssert.Contains(report, "UnstructuredSMBIOSData"    );
            StringAssert.Contains(report, "- Structure #1"            );
            StringAssert.Contains(report, "StructureType: 200"        );
            StringAssert.Contains(report, "RawData"                   );
            StringAssert.Contains(report, "FormattedData"             );
            StringAssert.Contains(report, "UnstructuredData"          );
            StringAssert.Contains(report, "C8 05 AA 55 7F"            );
            StringAssert.Contains(report, "[1]: OEM Diagnostic String");

            Assert.AreEqual(1, CountLinesEqual(report, "FormattedData")   );
            Assert.AreEqual(1, CountLinesEqual(report, "RawData")         );
            Assert.AreEqual(1, CountLinesEqual(report, "UnstructuredData"));

            Assert.IsFalse(report.Contains("DecodedFields", StringComparison.Ordinal));
            Assert.IsFalse(report.Contains("- Structure #0", StringComparison.Ordinal));
            Assert.IsFalse(report.Contains("StructureType: BaseboardOrModuleInformation", StringComparison.Ordinal));
        }

        /// <summary>
        /// Verifies that report omits unstructured SMBIOS data when only standard structures exist.
        /// </summary>
        [TestMethod]
        public void Build_ReportOmitsUnstructuredSMBIOSDataWhenOnlyStandardStructuresExist()
        {
            // Arrange
            var baseboard = CreateStructure(
                new byte[]
                {
                    2, 0x0F, 0x34, 0x12,
                    1, 2, 3, 4, 5,
                    (byte)SMBIOSBaseboardFeatureFlags.HostingBoard,
                    6,
                    0x78, 0x56,
                    (byte)SMBIOSBaseboardType.Motherboard,
                    0,
                },
                "Board Vendor",
                "Board Product",
                "Board Version",
                "Board Serial",
                "Board Asset",
                "Board Location");
            var rawData = CreateRawSMBIOSData(3, 9, 0x42, false, baseboard, CreateEndOfTable());
            var data    = SMBIOSParser.ParseRawSMBIOSData(rawData);

            // Act
            var report = SMBIOSReportBuilder.Build(data);

            // Assert
            StringAssert.Contains(report, "TableData"                 );
            StringAssert.Contains(report, "Manufacturer: Board Vendor");
            StringAssert.Contains(report, "ProductName: Board Product");

            Assert.IsFalse(report.Contains("UnstructuredSMBIOSData", StringComparison.Ordinal));
            Assert.IsFalse(report.Contains("DecodedFields", StringComparison.Ordinal));
            Assert.IsFalse(report.Contains("- Structure #0", StringComparison.Ordinal));
            Assert.IsFalse(report.Contains("FormattedData", StringComparison.Ordinal));
            Assert.IsFalse(report.Contains("RawData", StringComparison.Ordinal));
        }

        /// <summary>
        /// Verifies that empty data can be rendered safely.
        /// </summary>
        [TestMethod]
        public void Build_EmptyDataCanBeRenderedSafely()
        {
            // Act
            var report = SMBIOSReportBuilder.Build(null);

            // Assert
            StringAssert.Contains(report, "SMBIOS"          );
            StringAssert.Contains(report, "PrimaryBaseboard");
            StringAssert.Contains(report, "Baseboards"      );
            StringAssert.Contains(report, "(null)"          );
            StringAssert.Contains(report, "(empty)"         );
        }

        /// <summary>
        /// Verifies that appending SMBIOS preserves the report text already in the destination buffer.
        /// </summary>
        [TestMethod]
        public void Append_PreservesExistingReportText()
        {
            // Arrange
            var prefix = "Hardware report" + Environment.NewLine;
            var buffer = new StringBuilder(prefix);

            // Act
            SMBIOSReportBuilder.Append(buffer, SMBIOSData.Empty);

            // Assert
            Assert.AreEqual(prefix + SMBIOSReportBuilder.Build(SMBIOSData.Empty), buffer.ToString());
        }

        /// <summary>
        /// Verifies structure constructor validation and out-of-range read fallbacks.
        /// </summary>
        [TestMethod]
        public void StructureValidatesDataAndRejectsInvalidRanges()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new SMBIOSStructure(null, Array.Empty<byte>(), Array.Empty<string>()));
            Assert.ThrowsExactly<ArgumentException>(
                () => new SMBIOSStructure(new byte[] { 1, 2, 3 }, Array.Empty<byte>(), Array.Empty<string>()));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new SMBIOSStructure(new byte[] { 127, 4, 0, 0 }, null, Array.Empty<string>()));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new SMBIOSStructure(new byte[] { 127, 4, 0, 0 }, Array.Empty<byte>(), null));

            var structure = new SMBIOSStructure(
                new byte[] { 127, 4, 0, 0 },
                new byte[] { 127, 4, 0, 0, 0, 0 },
                Array.Empty<string>());

            Assert.AreEqual(99  , structure.ReadByte(-1, 99)       );
            Assert.AreEqual(99  , structure.ReadUInt16(4, 99)      );
            Assert.AreEqual(99U , structure.ReadUInt32(1, 99)      );
            Assert.AreEqual(99UL, structure.ReadUInt64(0, 99)      );
            Assert.AreEqual(0   , structure.ReadBytes(-1, 1).Length);
            Assert.AreEqual(0   , structure.ReadBytes(0, -1).Length);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that count lines equal.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="value">The value to use for count lines equal.</param>
        /// <returns>The number of lines equal to the supplied value.</returns>
        private static int CountLinesEqual(string text, string value)
        {
            return SplitLines(text)
                .Count(line => string.Equals(line.Trim(), value, StringComparison.Ordinal));
        }

        /// <summary>
        /// Verifies that split lines.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The split lines entries.</returns>
        private static IEnumerable<string> SplitLines(string text)
        {
            return (text ?? string.Empty)
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split(new[] { '\n' }, StringSplitOptions.None);
        }

        #endregion
    }
}
