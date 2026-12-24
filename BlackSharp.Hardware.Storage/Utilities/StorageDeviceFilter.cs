// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Pnp;

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Identifies storage models that must be excluded from device access.
    /// </summary>
    internal static class StorageDeviceFilter
    {
        #region Fields

        /// <summary>
        /// Maps PnP model IDs to the corresponding Windows friendly names.
        /// </summary>
        private static readonly Dictionary<string, string> s_excludedModels = new(StringComparer.OrdinalIgnoreCase)
        {
            // Standard storage IOCTLs can stall the Windows USB stack on the CS500.
            [@"USBSTOR\DISK&VEN_COOSPO&PROD_CS500"] = "COOSPO CS500 USB Device"
        };

        #endregion

        #region Internal

        /// <summary>
        /// Checks the identity reported by the disk enumerator.
        /// </summary>
        /// <param name="node">The disk interface metadata.</param>
        /// <returns>Whether the disk matches an excluded model.</returns>
        internal static bool IsExcluded(PnpDiskNode node)
        {
            return node != null && (MatchesModel(node.DeviceInstanceID)
                                 || MatchesModel(node.DevicePath)
                                 || s_excludedModels.Values.Contains(node.FriendlyName, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Checks the identity stored in a disk snapshot.
        /// </summary>
        /// <param name="device">The disk snapshot.</param>
        /// <returns>Whether the disk matches an excluded model.</returns>
        internal static bool IsExcluded(StorageDevice device)
        {
            return device != null && (MatchesModel(device.DeviceInstanceID)
                                   || MatchesModel(device.DevicePath)
                                   || MatchesModel(device.AlternateDevicePath)
                                   || s_excludedModels.Values.Contains(device.DisplayName, StringComparer.OrdinalIgnoreCase));
        }

        #endregion

        #region Private

        /// <summary>
        /// Compares the model part of a Windows instance ID or interface path with the exclusion list.
        /// </summary>
        /// <param name="identity">The instance ID or interface path.</param>
        /// <returns>Whether the model is listed.</returns>
        private static bool MatchesModel(string identity)
        {
            if (string.IsNullOrEmpty(identity))
            {
                return false;
            }

            // Windows encodes the instance ID separators as hashes in the interface path.
            if (identity.StartsWith(@"\\?\", StringComparison.Ordinal))
            {
                identity = identity.Substring(4).Replace('#', '\\');
            }

            int separator = identity.IndexOf('\\');

            if (separator < 0)
            {
                return false;
            }

            // The first two segments identify the model. The trailing segment identifies the individual unit.
            int instance = identity.IndexOf('\\', separator + 1);
            int revision = identity.IndexOf("&REV_", separator + 1, StringComparison.OrdinalIgnoreCase);
            int end      = identity.Length;

            if (instance >= 0)
            {
                end = instance;
            }

            if (revision >= 0 && revision < end)
            {
                end = revision;
            }

            return s_excludedModels.ContainsKey(identity.Substring(0, end));
        }

        #endregion
    }
}
