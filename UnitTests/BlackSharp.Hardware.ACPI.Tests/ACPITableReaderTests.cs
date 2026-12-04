// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.ACPI.Models;
using BlackSharp.Hardware.ACPI.Reader;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.ACPI.Tests
{
    /// <summary>
    /// Verifies read-only ACPI table snapshots and validation of firmware bytes.
    /// </summary>
    [TestClass]
    public sealed class ACPITableReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that static and dynamic Linux tables remain separate instances.
        /// </summary>
        [TestMethod]
        public void LinuxReaderCollectsStaticAndDynamicTables()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPITables-" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(Path.Combine(root, "dynamic"));

                File.WriteAllBytes(Path.Combine(root, "DSDT"            ), CreateTable("DSDT"));
                File.WriteAllBytes(Path.Combine(root, "SSDT1"           ), CreateTable("SSDT"));
                File.WriteAllBytes(Path.Combine(root, "dynamic", "SSDT1"), CreateTable("SSDT"));

                // Act
                var result = LinuxACPITableReader.ReadAll(root);

                // Assert
                Assert.IsTrue(result.IsComplete);

                Assert.HasCount(3, result.Tables);

                CollectionAssert.AreEquivalent(
                    new[] { "DSDT", "SSDT1", "dynamic/SSDT1" },
                    result.Tables.Select(table => table.Name).ToArray());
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
        /// Verifies that the reader reports corrupt table files.
        /// </summary>
        [TestMethod]
        public void LinuxReaderReportsInvalidTables()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPITables-" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(root);

                File.WriteAllBytes(Path.Combine(root, "DSDT"), new byte[] { 1, 2, 3 });

                // Act
                var result = LinuxACPITableReader.ReadAll(root);

                // Assert
                Assert.IsFalse(result.IsComplete);

                Assert.IsEmpty(result.Tables);

                Assert.HasCount(1, result.Issues);

                Assert.AreEqual(ACPITableReadIssueReason.InvalidTable, result.Issues[0].Reason);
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
        /// Verifies that the reader reports a missing firmware-table directory.
        /// </summary>
        [TestMethod]
        public void LinuxReaderReportsMissingRoot()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPITables-" + Guid.NewGuid().ToString("N"));

            // Act
            var result = LinuxACPITableReader.ReadAll(root);

            // Assert
            Assert.IsFalse(result.IsComplete);

            Assert.HasCount(1, result.Issues);

            Assert.AreEqual(ACPITableReadIssueReason.EnumerationFailed, result.Issues[0].Reason);
        }

        /// <summary>
        /// Verifies that a mounted but empty table directory does not yield a complete report.
        /// </summary>
        [TestMethod]
        public void LinuxReaderReportsAnEmptyDirectoryAsIncomplete()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPITables-" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(root);
            Directory.CreateDirectory(Path.Combine(root, "dynamic"));

            try
            {
                // Act
                var result = LinuxACPITableReader.ReadAll(root);

                // Assert
                Assert.IsFalse(result.IsComplete);

                Assert.IsEmpty(result.Tables);

                Assert.AreEqual(root, result.Issues.Single().Name);
                Assert.AreEqual(ACPITableReadIssueReason.EnumerationFailed, result.Issues.Single().Reason);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that Windows file-sharing denial is recorded for only the affected table.
        /// </summary>
        [TestMethod]
        public void LinuxTableReportKeepsReadableDataWhenWindowsDeniesAccessToOneFixtureFile()
        {
            // Arrange
            if (!PlatformOperatingSystem.IsWindows())
            {
                Assert.Inconclusive("Windows file-sharing semantics are required for this test fixture.");
                return;
            }

            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPITables-" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(root);

            try
            {
                File.WriteAllBytes(Path.Combine(root, "DSDT"), CreateTable("DSDT"));
                File.WriteAllBytes(Path.Combine(root, "SSDT"), CreateTable("SSDT"));

                using var held = File.Open(Path.Combine(root, "SSDT"), FileMode.Open, FileAccess.Read, FileShare.None);

                // Act
                var result = LinuxACPITableReader.ReadAll(root);

                // Assert
                Assert.AreEqual("DSDT", result.Tables.Single().Signature);
                Assert.AreEqual("SSDT", result.Issues.Single().Name);
                Assert.AreEqual(ACPITableReadIssueReason.ReadFailed, result.Issues.Single().Reason);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that an oversized table does not prevent a valid table from being reported.
        /// </summary>
        [TestMethod]
        public void LinuxReaderSkipsAnOversizedFileAndKeepsTheOtherTables()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPITables-" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(root);

            try
            {
                using (var file = File.Create(Path.Combine(root, "APIC")))
                {
                    file.SetLength((long)ACPITableValidator.MaximumTableSize + 1);
                }

                File.WriteAllBytes(Path.Combine(root, "DSDT"), CreateTable("DSDT"));

                // Act
                var result = LinuxACPITableReader.ReadAll(root);

                // Assert
                Assert.AreEqual("DSDT", result.Tables.Single().Signature);
                Assert.AreEqual("APIC", result.Issues.Single().Name);
                Assert.AreEqual(ACPITableReadIssueReason.TooLarge, result.Issues.Single().Reason);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that the reader accepts a synthetic ACPI table.
        /// </summary>
        [TestMethod]
        public void ValidatorAcceptsSyntheticTable()
        {
            // Arrange
            const string name = "Generated/DSDT";

            var data = CreateTable("DSDT");

            // Act
            var succeeded = ACPITableValidator.TryCreate(name, data, out var table);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.IsNotNull(table);

            Assert.AreEqual(name, table.Name);
            Assert.AreEqual("DSDT", table.Signature);

            CollectionAssert.AreEqual(data, table.Data);
        }

        /// <summary>
        /// Verifies that firmware enumeration supplements the registry tables. An inaccessible duplicate is reported.
        /// </summary>
        [TestMethod]
        public void WindowsReaderDoesNotCountDuplicateFirmwareTableAsAnotherInstance()
        {
            // Arrange
            var ssdt = CreateTable("SSDT");
            var firmware = new FirmwareSource("DSDTSSDTSSDTFACP") { EnumerationSizeHint = 20 };

            firmware.AddTable("SSDT", ssdt);
            firmware.AddTable("FACP", CreateTable("FACP"));

            var registryTables = new List<ACPITable>
            {
                new("Registry/DSDT", "DSDT", CreateTable("DSDT")),
                new("Registry/SSDT", "SSDT", ssdt),
            };

            // Act
            var result = WindowsACPITableReader.CompleteRead(firmware, registryTables, new List<ACPITableReadIssue>());

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "Registry/DSDT", "Registry/SSDT", "Windows firmware API/FACP" },
                result.Tables.Select(table => table.Name).ToArray());

            var issue = result.Issues.Single();

            Assert.AreEqual("SSDT", issue.Name);
            Assert.AreEqual(ACPITableReadIssueReason.MissingInstances, issue.Reason);

            Assert.IsFalse(result.IsComplete);
        }

        /// <summary>
        /// Verifies that the ACPI reader retries a read when the table outgrows its buffer.
        /// It distinguishes malformed table data from a failed firmware read.
        /// </summary>
        [TestMethod]
        public void WindowsReaderRetriesGrowingTableAndReportsUnavailableTables()
        {
            // Arrange
            var firmware = new FirmwareSource("DSDTAPICHPET") { TableSizeHint = 8 };
            var dsdt     = CreateTable("DSDT");

            firmware.AddTable("DSDT", dsdt);
            firmware.AddTable("APIC", new byte[] { 1, 2, 3 });

            // Act
            var result = WindowsACPITableReader.CompleteRead(firmware, new List<ACPITable>(), new List<ACPITableReadIssue>());

            // Assert
            CollectionAssert.AreEqual(dsdt, result.Tables.Single().Data);

            Assert.IsTrue(result.Issues.Any(issue => issue.Name == "APIC" && issue.Reason == ACPITableReadIssueReason.InvalidTable));
            Assert.IsTrue(result.Issues.Any(issue => issue.Name == "HPET" && issue.Reason == ACPITableReadIssueReason.ReadFailed));
            Assert.IsFalse(result.IsComplete);
        }

        /// <summary>
        /// Verifies that partial or unexpectedly oversized signature lists do not reach table lookup.
        /// </summary>
        [TestMethod]
        [DataRow("BAD", 3U)]
        [DataRow("DSDTFACP", 4U)]
        public void WindowsReaderRejectsInconsistentSignatureEnumeration(string signatures, uint sizeHint)
        {
            // Arrange
            var firmware = new FirmwareSource(signatures) { EnumerationSizeHint = sizeHint };

            // Act
            var result = WindowsACPITableReader.CompleteRead(firmware, new List<ACPITable>(), new List<ACPITableReadIssue>());

            // Assert
            Assert.IsEmpty(result.Tables);
            Assert.IsTrue(result.Issues.Any(issue => issue.Reason == ACPITableReadIssueReason.EnumerationFailed));
            Assert.IsTrue(result.Issues.Any(issue => issue.Name == "DSDT" && issue.Reason == ACPITableReadIssueReason.MissingInstances));
        }

        /// <summary>
        /// Verifies that an oversized firmware table is not requested into a data buffer.
        /// </summary>
        [TestMethod]
        public void WindowsReaderReportsOversizedTablesBeforeReadingPayload()
        {
            // Arrange
            var firmware = new FirmwareSource("FACP")
            {
                TableSizeHint = ACPITableValidator.MaximumTableSize + 1U,
                RejectReads   = true,
            };

            firmware.AddTable("FACP", CreateTable("FACP"));

            // Act
            var result = WindowsACPITableReader.CompleteRead(firmware, new List<ACPITable>(), new List<ACPITableReadIssue>());

            // Assert
            Assert.IsEmpty(result.Tables);

            Assert.IsTrue(result.Issues.Any(issue => issue.Name == "FACP" && issue.Reason == ACPITableReadIssueReason.TooLarge));
        }

        /// <summary>
        /// Verifies that a short write from the firmware is validated at its actual byte count.
        /// </summary>
        [TestMethod]
        public void WindowsReaderUsesReportedLengthInsteadOfCapacity()
        {
            // Arrange
            var dsdt     = CreateTable("DSDT");
            var firmware = new FirmwareSource("DSDT") { TableSizeHint = (uint)dsdt.Length + 16U };

            firmware.AddTable("DSDT", dsdt);

            // Act
            var result = WindowsACPITableReader.CompleteRead(firmware, new List<ACPITable>(), new List<ACPITableReadIssue>());

            // Assert
            Assert.IsTrue(result.IsComplete);

            CollectionAssert.AreEqual(dsdt, result.Tables.Single().Data);
        }

        /// <summary>
        /// Verifies that changing firmware cannot yield a table after the buffer retry also fails.
        /// </summary>
        /// <param name="growsDuringRetry">Whether the source requests another buffer after the retry.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void WindowsReaderReportsTableDisappearingOrChangingDuringRead(bool growsDuringRetry)
        {
            // Arrange
            var dsdt     = CreateTable("DSDT");

            var firmware = new FirmwareSource("DSDT")
            {
                TableSizeHint   = 8,
                ReportedLengths = new Queue<uint>(growsDuringRetry ? new[] { 36U, 40U } : new[] { 0U }),
            };

            firmware.AddTable("DSDT", dsdt);

            // Act
            var result = WindowsACPITableReader.CompleteRead(firmware, new List<ACPITable>(), new List<ACPITableReadIssue>());

            // Assert
            Assert.IsFalse(result.IsComplete);

            Assert.IsEmpty(result.Tables);
            Assert.IsEmpty(firmware.ReportedLengths);

            Assert.IsTrue(result.Issues.Any(issue => issue.Name == "DSDT" && issue.Reason == ACPITableReadIssueReason.ReadFailed));
        }

        /// <summary>
        /// Verifies that registry instances remain distinct when supplemented by missing firmware signatures.
        /// </summary>
        [TestMethod]
        public void WindowsRegistryAndFirmwareReadPreservesDistinctInstances()
        {
            // Arrange
            const string keyPath = @"HARDWARE\ACPI";

            var hive  = new FixtureACPIRegistryKey();
            var root  = new FixtureACPIRegistryKey();
            var child = new FixtureACPIRegistryKey();

            hive.SubKeys.Add(keyPath, root);
            root.SubKeys.Add("Instance02", child);

            root.Values.Add("SSDT", CreateTable("SSDT"));
            root.Values.Add("Unrelated", "metadata");

            child.Values.Add("SSDT", CreateTable("SSDT"));
            child.Values.Add("Invalid", new byte[] { 1, 2, 3 });

            var firmware = new FirmwareSource("DSDTFACPSSDTSSDT");
            firmware.AddTable("DSDT", CreateTable("DSDT"));
            firmware.AddTable("FACP", CreateTable("FACP"));

            // Act
            var result = WindowsACPITableReader.ReadAll(hive, keyPath, firmware);

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "Registry/SSDT", "Registry/Instance02/SSDT", "Windows firmware API/DSDT", "Windows firmware API/FACP" },
                result.Tables.Select(table => table.Name).ToArray());

            var issue = result.Issues.Single();
            Assert.AreEqual("Registry/Instance02/Invalid", issue.Name);
            Assert.AreEqual(ACPITableReadIssueReason.InvalidTable, issue.Reason);
        }

        /// <summary>
        /// Verifies that an absent registry table root receives an enumeration issue.
        /// </summary>
        [TestMethod]
        public void WindowsRegistryReaderReportsMissingRoot()
        {
            // Arrange
            const string path = @"HARDWARE\ACPI";

            var hive   = new FixtureACPIRegistryKey();
            var tables = new List<ACPITable>();
            var issues = new List<ACPITableReadIssue>();

            // Act
            WindowsACPITableReader.ReadRegistryTables(hive, path, tables, issues);

            // Assert
            Assert.IsEmpty(tables);

            Assert.AreEqual(path, issues.Single().Name);
            Assert.AreEqual(ACPITableReadIssueReason.EnumerationFailed, issues.Single().Reason);
        }

        /// <summary>
        /// Verifies that FACS records use their own short header.
        /// </summary>
        [TestMethod]
        public void ValidatorAcceptsShortFACSRecord()
        {
            // Arrange
            var data = new byte[] { (byte)'F', (byte)'A', (byte)'C', (byte)'S', 8, 0, 0, 0 };

            // Act
            var succeeded = ACPITableValidator.TryCreate("FACS", data, out var table);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual("FACS", table.Signature);
            CollectionAssert.AreEqual(data, table.Data);
        }

        /// <summary>
        /// Verifies that an RSDP record requires its complete signature.
        /// </summary>
        /// <param name="signature">The signature encoded in the record.</param>
        /// <param name="expected">Whether the record should be accepted.</param>
        [TestMethod]
        [DataRow("RSD PTR ", true)]
        [DataRow("RSD PTR.", false)]
        public void ValidatorChecksRSDPSignature(string signature, bool expected)
        {
            // Arrange
            var data = new byte[20];

            Encoding.ASCII.GetBytes(signature).CopyTo(data, 0);

            // Act
            var succeeded = ACPITableValidator.TryCreate("RSDP", data, out var table);

            // Assert
            Assert.AreEqual(expected, succeeded);
            Assert.AreEqual(expected ? "RSDP" : null, table?.Signature);
        }

        /// <summary>
        /// Verifies rejection of a declared-length mismatch or a malformed signature.
        /// </summary>
        /// <param name="signature">The four-byte standard header signature.</param>
        /// <param name="declaredSize">The byte count declared in the header.</param>
        [TestMethod]
        [DataRow("DSDT", 37U)]
        [DataRow("dsdt", 36U)]
        [DataRow("DS?T", 36U)]
        public void ValidatorRejectsMalformedStandardHeaders(string signature, uint declaredSize)
        {
            // Arrange
            var payload = CreateTable(signature);

            BitConverter.GetBytes(declaredSize).CopyTo(payload, 4);

            // Act
            var succeeded = ACPITableValidator.TryCreate(signature, payload, out var table);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.IsNull(table);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a minimal ACPI table with a matching signature and declared byte length.
        /// </summary>
        /// <param name="signature">The four-character ACPI table signature.</param>
        /// <returns>The binary table used by a reader test.</returns>
        private static byte[] CreateTable(string signature)
        {
            var table = new byte[36];

            Encoding.ASCII.GetBytes(signature, 0, 4, table, 0);

            Array.Copy(BitConverter.GetBytes(table.Length), 0, table, 4, 4);

            return table;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides synthetic signature lists and table bytes through the firmware buffer protocol.
        /// </summary>
        private sealed class FirmwareSource : IWindowsACPIFirmwareSource
        {
            #region Constructor

            /// <summary>
            /// Encodes the supplied signature list as firmware bytes.
            /// </summary>
            /// <param name="signatures">The concatenated table identifiers.</param>
            public FirmwareSource(string signatures)
            {
                _signatures = Encoding.ASCII.GetBytes(signatures);
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the bytes returned by signature enumeration.
            /// </summary>
            private readonly byte[] _signatures;

            /// <summary>
            /// Stores the first instance returned for each identifier.
            /// </summary>
            private readonly Dictionary<uint, byte[]> _tables = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets a size hint that differs from the signature list length.
            /// </summary>
            public uint? EnumerationSizeHint { get; set; }

            /// <summary>
            /// Gets or sets a size hint for available tables.
            /// </summary>
            public uint? TableSizeHint { get; set; }

            /// <summary>
            /// Gets or sets whether payload reads should be treated as unexpected.
            /// </summary>
            public bool RejectReads { get; set; }

            /// <summary>
            /// Gets or sets the sizes returned by successive payload reads.
            /// </summary>
            public Queue<uint> ReportedLengths { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Registers the bytes returned for a table signature.
            /// </summary>
            /// <param name="signature">The four-character signature.</param>
            /// <param name="data">The table bytes to return.</param>
            public void AddTable(string signature, byte[] data)
            {
                _tables.Add(BitConverter.ToUInt32(Encoding.ASCII.GetBytes(signature), 0), data);
            }

            /// <inheritdoc/>
            public uint Enumerate(byte[] buffer, uint bufferSize)
            {
                return CopyResponse(_signatures, buffer, bufferSize, EnumerationSizeHint);
            }

            /// <inheritdoc/>
            public uint Read(uint identifier, byte[] buffer, uint bufferSize)
            {
                if (RejectReads)
                {
                    Assert.IsNull(buffer, "The reader must reject the reported table size before requesting its contents.");
                }

                if (buffer != null && ReportedLengths?.Count > 0)
                {
                    return ReportedLengths.Dequeue();
                }

                return _tables.TryGetValue(identifier, out var data)
                     ? CopyResponse(data, buffer, bufferSize, TableSizeHint)
                     : 0;
            }

            #endregion

            #region Private

            /// <summary>
            /// Copies a response only when the caller supplies enough space.
            /// </summary>
            /// <param name="data">The response bytes.</param>
            /// <param name="buffer">The destination, or no buffer for a size query.</param>
            /// <param name="bufferSize">The reported capacity of the destination.</param>
            /// <param name="sizeHint">The optional size returned to a size query.</param>
            /// <returns>The estimated or actual response length.</returns>
            private static uint CopyResponse(byte[] data, byte[] buffer, uint bufferSize, uint? sizeHint)
            {
                var actual = (uint)data.Length;

                if (buffer == null)
                {
                    return sizeHint ?? actual;
                }

                if (actual <= bufferSize)
                {
                    Array.Copy(data, buffer, data.Length);
                }

                return actual;
            }

            #endregion
        }

        #endregion
    }
}
