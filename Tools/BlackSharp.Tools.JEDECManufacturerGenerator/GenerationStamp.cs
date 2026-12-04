// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Provides the generation stamp implementation used by the hardware monitoring system.
    /// </summary>
    internal static class GenerationStamp
    {
        #region Fields

        /// <summary>
        /// Defines the fixed source PDF hash value used by this component.
        /// </summary>
        private const string SourcePDFHash       = nameof(SourcePDFHash      );

        /// <summary>
        /// Defines the fixed generator hash value used by this component.
        /// </summary>
        private const string GeneratorHash       = nameof(GeneratorHash      );

        /// <summary>
        /// Defines the fixed generated source hash value used by this component.
        /// </summary>
        private const string GeneratedSourceHash = nameof(GeneratedSourceHash);

        #endregion

        #region Public

        /// <summary>
        /// Determines whether current.
        /// </summary>
        /// <param name="stampFile">The stamp file used by the operation.</param>
        /// <param name="sourcePDFhash">The source PD fhash used by the operation.</param>
        /// <param name="generatorHash">The generator hash used by the operation.</param>
        /// <param name="generatedSourceHash">The generated source hash used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsCurrent(
            string? stampFile,
            string sourcePDFhash,
            string generatorHash,
            string generatedSourceHash)
        {
            if (string.IsNullOrWhiteSpace(stampFile) || !File.Exists(stampFile))
            {
                return false;
            }

            var values = Read(stampFile);

            return values.TryGetValue(SourcePDFHash      , out var stampedSourcePDFhash)
                && values.TryGetValue(GeneratorHash      , out var stampedGeneratorHash)
                && values.TryGetValue(GeneratedSourceHash, out var stampedGeneratedSourceHash)
                && string.Equals(stampedSourcePDFhash      , sourcePDFhash      , StringComparison.OrdinalIgnoreCase)
                && string.Equals(stampedGeneratorHash      , generatorHash      , StringComparison.OrdinalIgnoreCase)
                && string.Equals(stampedGeneratedSourceHash, generatedSourceHash, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Processes write for the generation stamp component.
        /// </summary>
        /// <param name="stampFile">The stamp file used by the operation.</param>
        /// <param name="sourcePDFhash">The source PD fhash used by the operation.</param>
        /// <param name="generatorHash">The generator hash used by the operation.</param>
        /// <param name="generatedSourceHash">The generated source hash used by the operation.</param>
        /// <param name="documentID">The document identifier.</param>
        /// <param name="revision">The revision used by the operation.</param>
        public static void Write(
            string? stampFile,
            string sourcePDFhash,
            string generatorHash,
            string generatedSourceHash,
            string documentID,
            string revision)
        {
            if (string.IsNullOrWhiteSpace(stampFile))
            {
                return;
            }

            var fullPath  = Path.GetFullPath(stampFile);
            var directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            TextFileWriter.WriteAllText(
                fullPath,
                SourcePDFHash       + "=" + sourcePDFhash       + Environment.NewLine +
                GeneratorHash       + "=" + generatorHash       + Environment.NewLine +
                GeneratedSourceHash + "=" + generatedSourceHash + Environment.NewLine +
                "DocumentID="             + documentID          + Environment.NewLine +
                "Revision="               + revision            + Environment.NewLine);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes read for the generation stamp component.
        /// </summary>
        /// <param name="stampFile">The stamp file used by the operation.</param>
        /// <returns>The read entries.</returns>
        private static IReadOnlyDictionary<string, string> Read(string stampFile)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // Parse every stamp assignment and retain the recognized generation metadata fields.
            foreach (var line in File.ReadAllLines(stampFile))
            {
                var separatorIndex = line.IndexOf('=');

                if (separatorIndex <= 0)
                {
                    continue;
                }

                var key   = line.Substring(0, separatorIndex).Trim();
                var value = line.Substring(separatorIndex + 1).Trim();

                values[key] = value;
            }

            return values;
        }

        #endregion
    }
}
