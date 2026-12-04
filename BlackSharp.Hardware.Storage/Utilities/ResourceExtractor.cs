// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using System.IO.Compression;

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Provides the resource extractor implementation used by the hardware monitoring system.
    /// </summary>
    internal static class ResourceExtractor
    {
        #region Public

        /// <summary>
        /// Retrieves resource file G zip stream.
        /// </summary>
        /// <param name="resourceName">The resource name used by the operation.</param>
        /// <returns>The requested resource file G zip stream.</returns>
        public static GZipStream GetResourceFileGZipStream(string resourceName)
        {
            var assembly = typeof(ResourceExtractor).Assembly;

            return assembly.GetGZipResourceStream(resourceName);
        }

        #endregion
    }
}
