// SPDX-License-Identifier: MPL-2.0

using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using GeneratorProgram = BlackSharp.Tools.JEDECManufacturerGenerator.Program;

namespace BlackSharp.Tools.JEDECManufacturerGenerator.Tests
{
    /// <summary>
    /// Verifies JEP106 extraction, bank parsing, emitted source, and generation stamps using invented manufacturer data.
    /// </summary>
    [TestClass]
    public sealed class ManufacturerGeneratorTests
    {
        #region Public

        /// <summary>
        /// Verifies that unchanged inputs skip extraction and modified output is regenerated.
        /// </summary>
        [TestMethod]
        public void GeneratorRegeneratesModifiedOutputAndUsesTheCurrentStamp()
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("BlackSharp-JEDEC-").FullName;
            var input     = Path.Combine(directory, "source.pdf");
            var output    = Path.Combine(directory, "generated", "mapping.cs");
            var stamp     = Path.Combine(directory, "obj", "mapping.stamp");
            var textDump  = Path.Combine(directory, "diagnostics", "source.txt");

            try
            {
                WriteSyntheticPdf(input);

                var args = new[]
                {
                    "--input", input, "--output", output, "--stamp", stamp, "--dump-text", textDump,
                    "--namespace", "Fixture.Generated", "--class", "SyntheticMapping",
                };
                var forcedArgs = args.Append("--force").ToArray();

                // Act and assert
                Assert.AreEqual(0, GeneratorProgram.Main(args));

                var generated = File.ReadAllText(output);

                StringAssert.Contains(generated, "namespace Fixture.Generated");
                StringAssert.Contains(generated, "internal static class SyntheticMapping");
                StringAssert.Contains(generated, "JEP106XY");
                StringAssert.Contains(generated, "March 2020");
                StringAssert.Contains(generated, "case 0x81:");
                StringAssert.Contains(generated, "name = \"Synthetic Devices\";");
                StringAssert.Contains(generated, "name = \"Test Components\";");
                StringAssert.Contains(File.ReadAllText(textDump), "Test Components");

                File.Delete(textDump);

                Assert.AreEqual(0, GeneratorProgram.Main(args));
                Assert.IsFalse(File.Exists(textDump));

                // Losing the stamp rebuilds the metadata but leaves the identical source file intact.
                var previousWrite = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                File.SetLastWriteTimeUtc(output, previousWrite);
                File.Delete(stamp);

                Assert.AreEqual(0, GeneratorProgram.Main(args));
                Assert.AreEqual(previousWrite, File.GetLastWriteTimeUtc(output));
                Assert.IsTrue(File.Exists(stamp));

                File.Delete(textDump);

                Assert.AreEqual(0, GeneratorProgram.Main(forcedArgs));
                Assert.IsTrue(File.Exists(textDump));
                Assert.AreEqual(generated, File.ReadAllText(output));

                File.WriteAllText(output, "Modified generated source");

                Assert.AreEqual(0, GeneratorProgram.Main(args));
                Assert.AreEqual(generated, File.ReadAllText(output));
                Assert.IsTrue(GenerationStamp.IsCurrent(
                    stamp,
                    FileHash.CalculateHash(input),
                    FileHash.CalculateHash(typeof(GeneratorProgram).Assembly.Location),
                    FileHash.CalculateHash(output)));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        /// Verifies parsing of repeated codes, continued banks, and multi-line vendor names.
        /// </summary>
        [TestMethod]
        public void ParserSeparatesBanksAndDeduplicatesRepeatedCodes()
        {
            // Arrange
            var source = string.Join("\r\n", new[]
            {
                "Present list is complete as of SEPTEMBER 2, 2020",
                "2 Orphaned row 0 0 0 0 0 0 1 0 02",
                "1  Initial\tManufacturer 1 0 0 0 0 0 0 1 81",
                "2 Wrapped",
                "Example    Name",
                "0", "0", "0", "0", "0", "0", "1", "0", "02",
                "3 Repeated code 0 0 0 0 0 0 1 0 02",
                "1 Continuation bank 1 0 0 0 0 0 0 1 81",
            });

            // Act
            var document = JEP106ManufacturerParser.Parse(source, "local-revision");

            // Assert
            Assert.AreEqual("local-revision", document.DocumentID);
            Assert.AreEqual("September 2, 2020", document.Revision);
            Assert.HasCount(3, document.Entries);
            CollectionAssert.AreEqual(new[] { 1, 1, 2 }, document.Entries.Select(entry => entry.Bank).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x81, 0x02, 0x81 }, document.Entries.Select(entry => entry.Code).ToArray());
            Assert.AreEqual("Initial Manufacturer", document.Entries[0].Name);
            Assert.AreEqual("Wrapped Example Name", document.Entries[1].Name);
            Assert.AreEqual("Continuation bank", document.Entries[2].Name);
        }

        /// <summary>
        /// Verifies that malformed or incomplete extracted tables cannot produce manufacturer mappings.
        /// </summary>
        /// <param name="source">The invalid extracted PDF text.</param>
        [TestMethod]
        [DataRow("")]
        [DataRow("127 Invalid manufacturer 0 0 0 0 0 0 1 0 02")]
        [DataRow("1\nManufacturer\n0\n0\n02")]
        [DataRow("1\n0\n0\n0\n0\n0\n0\n0\n0\n81")]
        [DataRow("1 Maker\n2 Unrelated row")]
        [DataRow("1 Maker\nDescription\nFirst\nSecond\nThird\nFourth")]
        [DataRow("1 Maker\nA1")]
        public void ParserRejectsExtractsWithoutAValidBank(string source)
        {
            // Act and assert
            Assert.ThrowsExactly<InvalidOperationException>(() => JEP106ManufacturerParser.Parse(source, string.Empty));
        }

        /// <summary>
        /// Verifies string escaping in the generated C# source. The output preserves code and bank order.
        /// </summary>
        [TestMethod]
        public void WriterEscapesNamesAndPreservesNumericOrdering()
        {
            // Arrange
            var document = new JEP106ManufacturerDocument(
                "TEST",
                string.Empty,
                new[]
                {
                    new JEP106ManufacturerEntry(2, 1, 0x81, "Second bank"),
                    new JEP106ManufacturerEntry(1, 2, 0x03, "Later manufacturer number"),
                    new JEP106ManufacturerEntry(1, 1, 0x91, "Synthetic \"Quoted\"\\Devices"),
                });

            // Act
            var source = JEP106ManufacturerSourceWriter.Write(document, "Fixture", "Mapping");

            // Assert
            StringAssert.Contains(source, "name = \"Synthetic \\\"Quoted\\\"\\\\Devices\";");
            StringAssert.Contains(source, "SourceRevision   = \"\";");
            StringAssert.Contains(source, "int bank = continuationCount + 1;");
            StringAssert.Contains(source, "name = string.Empty;");
            Assert.IsTrue(source.IndexOf("case 0x91:", StringComparison.Ordinal) < source.IndexOf("case 0x03:", StringComparison.Ordinal));
            Assert.IsTrue(source.IndexOf("case 1:", StringComparison.Ordinal) < source.IndexOf("case 2:", StringComparison.Ordinal));
        }

        /// <summary>
        /// Verifies that directory selection uses the newest top-level PDF name and rejects missing inputs.
        /// </summary>
        [TestMethod]
        public void InputDirectorySelectsTheLexicallyNewestPdf()
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("BlackSharp-JEDEC-").FullName;
            var nested    = Path.Combine(directory, "nested");
            var last      = Path.Combine(directory, "revision-b.pdf");

            try
            {
                var options = CommandLineOptions.Parse(new[]
                {
                    "--input-directory", directory, "--output", Path.Combine(directory, "result.cs"),
                });

                options.Validate();

                // Act and assert
                Assert.ThrowsExactly<FileNotFoundException>(() => options.ResolveInputFile());

                Directory.CreateDirectory(nested);
                File.WriteAllText(Path.Combine(nested, "revision-z.pdf"), string.Empty);
                File.WriteAllText(Path.Combine(directory, "revision-a.pdf"), string.Empty);
                File.WriteAllText(Path.Combine(directory, "revision-z.txt"), string.Empty);
                File.WriteAllText(last, string.Empty);

                Assert.AreEqual(last, options.ResolveInputFile());
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        /// Verifies that command-line validation distinguishes argument errors from invalid PDF data.
        /// </summary>
        [TestMethod]
        public void GeneratorRejectsInvalidArgumentsAndNonPdfInput()
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("BlackSharp-JEDEC-").FullName;
            var input     = Path.Combine(directory, "input.pdf");
            var output    = Path.Combine(directory, "result.cs");

            try
            {
                // Act and assert
                Assert.AreEqual(0, GeneratorProgram.Main(new[] { "--help" }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--unknown" }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input" }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input", input, "--input-directory", directory, "--output", output }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--output", output }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input", input }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input", input, "--output", output, "--namespace", "Invalid..Namespace" }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input", input, "--output", output, "--class", "1Invalid" }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input", input, "--output", output, "--class", "Invalid-Name" }));
                Assert.AreEqual(2, GeneratorProgram.Main(new[] { "--input", input, "--output", output }));
                Assert.AreEqual(1, GeneratorProgram.Main(new[] { "--input-directory", Path.Combine(directory, "missing"), "--output", output }));

                File.WriteAllText(input, "This file is not a PDF.");

                Assert.AreEqual(1, GeneratorProgram.Main(new[] { "--input", input, "--output", output }));
                Assert.IsFalse(File.Exists(output));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a multi-page PDF containing fictional manufacturer rows.
        /// </summary>
        /// <param name="path">The temporary PDF path.</param>
        private static void WriteSyntheticPdf(string path)
        {
            using var builder = new PdfDocumentBuilder();
            var font          = builder.AddStandard14Font(Standard14Font.Helvetica);
            var cover         = builder.AddPage(600, 800);
            var rows          = builder.AddPage(600, 800);

            cover.AddText("JEP106XY", 12, new PdfPoint(45, 740), font);
            cover.AddText("MARCH 2020", 12, new PdfPoint(45, 714), font);
            rows.AddText("1 Synthetic Devices 1 0 0 0 0 0 0 1 81", 12, new PdfPoint(45, 740), font);
            rows.AddText("2 Test Components 0 0 0 0 0 0 1 0 02", 12, new PdfPoint(45, 714), font);
            builder.AddPage(600, 800);

            File.WriteAllBytes(path, builder.Build());
        }

        #endregion
    }
}
