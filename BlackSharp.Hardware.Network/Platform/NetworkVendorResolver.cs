// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Resolves network vendor metadata from the available identifiers.
    /// </summary>
    internal static class NetworkVendorResolver
    {
        #region Fields

        /// <summary>
        /// Stores the known vendors entries used by this component.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> Vendors =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["0x8086"] = "Intel Corporation",
                ["0x10EC"] = "Realtek Semiconductor Corp.",
                ["0x14E4"] = "Broadcom Inc.",
                ["0x168C"] = "Qualcomm Atheros",
                ["0x17CB"] = "Qualcomm Technologies, Inc.",
                ["0x15B3"] = "NVIDIA Networking / Mellanox Technologies",
                ["0x1D6A"] = "Marvell / Aquantia",
                ["0x11AB"] = "Marvell Technology Group Ltd.",
                ["0x1969"] = "Qualcomm Atheros",
                ["0x1414"] = "Microsoft Corporation",
                ["0x15AD"] = "VMware, Inc.",
                ["0x1AF4"] = "Red Hat, Inc. / Virtio",
                ["0x80EE"] = "Oracle Corporation / VirtualBox",
            };

        #endregion

        #region Public

        /// <summary>
        /// Processes resolve for the network vendor component.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <returns>The value produced by resolve.</returns>
        public static string Resolve(string vendorID)
        {
            var normalized = NormalizeIdentifier(vendorID);

            return Vendors.TryGetValue(normalized, out var vendor)
                 ? vendor
                 : string.Empty;
        }

        /// <summary>
        /// Normalizes identifier.
        /// </summary>
        /// <param name="value">The value to use for normalize identifier.</param>
        /// <returns>The normalized identifier value.</returns>
        public static string NormalizeIdentifier(string value)
        {
            value = (value ?? string.Empty).Trim();

            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(2);
            }

            return string.IsNullOrWhiteSpace(value)
                 ? string.Empty
                 : "0x" + value.ToUpperInvariant();
        }

        #endregion
    }
}
