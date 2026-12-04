// SPDX-License-Identifier: MPL-2.0

using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Provides the JEP106 pdf text extractor implementation used by the hardware monitoring system.
    /// </summary>
    internal static class JEP106PdfTextExtractor
    {
        #region Public

        /// <summary>
        /// Processes extract text for the JEP106 pdf text extractor component.
        /// </summary>
        /// <param name="inputFile">The input file used by the operation.</param>
        /// <returns>The value produced by extract text.</returns>
        public static string ExtractText(string inputFile)
        {
            var builder = new StringBuilder();

            using (var document = PdfDocument.Open(inputFile))
            {
                // Extract and concatenate text from every PDF page in document order.
                foreach (var page in document.GetPages())
                {
                    var pageText = ContentOrderTextExtractor.GetText(page);

                    if (string.IsNullOrWhiteSpace(pageText))
                    {
                        pageText = page.Text;
                    }

                    builder.AppendLine(pageText);
                }
            }

            return builder.ToString();
        }

        #endregion
    }
}
