// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Provides the program implementation used by the hardware monitoring system.
    /// </summary>
    internal static class Program
    {
        #region Public

        /// <summary>
        /// Processes main for the program component.
        /// </summary>
        /// <param name="args">The args used by the operation.</param>
        /// <returns>The value produced by main.</returns>
        public static int Main(string[] args)
        {
            try
            {
                var options = CommandLineOptions.Parse(args);

                if (options.Help)
                {
                    Console.WriteLine(CommandLineOptions.GetUsage());

                    return 0;
                }

                options.Validate();

                var inputFile  = options.ResolveInputFile();
                var outputFile = Path.GetFullPath(options.OutputFile!);

                if (!File.Exists(inputFile))
                {
                    Console.Error.WriteLine("Input PDF was not found: " + inputFile);

                    return 2;
                }

                var sourcePDFhash      = FileHash.CalculateHash(inputFile);
                var generatorHash      = FileHash.CalculateHash(typeof(Program).Assembly.Location);

                var existingOutputHash = File.Exists(outputFile)
                    ? FileHash.CalculateHash(outputFile)
                    : string.Empty;

                // The stamp covers the source document, generator binary, and existing output;
                // a change to any of them requires the deterministic pipeline to run again.
                if (!options.Force
                 && !string.IsNullOrWhiteSpace(existingOutputHash)
                 && GenerationStamp.IsCurrent(options.StampFile, sourcePDFhash, generatorHash, existingOutputHash))
                {
                    Console.WriteLine("JEDEC manufacturer mapping is current: " + outputFile);

                    return 0;
                }

                var text = JEP106PdfTextExtractor.ExtractText(inputFile);

                WriteTextDump(options.DumpTextFile, text);

                var fallbackDocumentID = Path.GetFileNameWithoutExtension(inputFile);
                var document           = JEP106ManufacturerParser.Parse(text, fallbackDocumentID);

                var source = JEP106ManufacturerSourceWriter.Write(document, options.NamespaceName, options.ClassName);

                var generatedSource     = TextFileWriter.Encode(source);
                var generatedSourceHash = FileHash.CalculateHash(generatedSource);

                // Rewriting is unnecessary when regeneration produced identical source, but the
                // stamp is still refreshed with the current document metadata.
                if (!options.Force
                 && string.Equals(existingOutputHash, generatedSourceHash, StringComparison.OrdinalIgnoreCase))
                {
                    GenerationStamp.Write(
                        options.StampFile,
                        sourcePDFhash,
                        generatorHash,
                        generatedSourceHash,
                        document.DocumentID,
                        document.Revision);

                    Console.WriteLine(
                        "Generated JEDEC manufacturer mapping is unchanged: " +
                        outputFile +
                        " (" +
                        document.Entries.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                        " manufacturer entries).");

                    return 0;
                }

                WriteOutput(outputFile, generatedSource);

                GenerationStamp.Write(
                    options.StampFile,
                    sourcePDFhash,
                    generatorHash,
                    generatedSourceHash,
                    document.DocumentID,
                    document.Revision);

                Console.WriteLine(
                    "Generated " +
                    outputFile +
                    " from " +
                    document.DocumentID +
                    document.RevisionSuffix +
                    " with " +
                    document.Entries.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                    " manufacturer entries.");

                return 0;
            }
            catch (ArgumentException exception)
            {
                Console.Error.WriteLine(exception.Message);
                Console.Error.WriteLine();
                Console.Error.WriteLine(CommandLineOptions.GetUsage());

                return 2;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.Message);

                return 1;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Writes output to the underlying device or platform.
        /// </summary>
        /// <param name="outputFile">The output file used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private static void WriteOutput(string outputFile, byte[] source)
        {
            var directory = Path.GetDirectoryName(outputFile);

            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(outputFile, source);
        }

        /// <summary>
        /// Writes text dump to the underlying device or platform.
        /// </summary>
        /// <param name="dumpTextFile">The dump text file used by the operation.</param>
        /// <param name="text">The text used by the operation.</param>
        private static void WriteTextDump(string? dumpTextFile, string text)
        {
            if (string.IsNullOrWhiteSpace(dumpTextFile))
            {
                return;
            }

            var fullPath  = Path.GetFullPath(dumpTextFile);
            var directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            TextFileWriter.WriteAllText(fullPath, text);
        }

        #endregion
    }
}
