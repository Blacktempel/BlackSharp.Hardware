// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Provides the SMART attribute metadata applicator implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SmartAttributeMetadataApplicator
    {
        #region Public

        /// <summary>
        /// Processes apply for the SMART attribute metadata applicator component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public static void Apply(StorageDevice device)
        {
            // Resolve one profile for the device, then apply its names/units consistently to every
            // raw SMART entry without altering the underlying values.
            if (device == null)
            {
                return;
            }

            device.SmartAttributeProfile = SmartAttributeProfileResolver.Resolve(device);

            if (device.SmartAttributes == null)
            {
                return;
            }

            // Apply catalog names and metadata to every SMART entry exposed by the selected profile.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                var definition = SmartAttributeCatalog.GetDefinition(device.SmartAttributeProfile, entry.ID);

                entry.AttributeKey = definition != null ? definition.AttributeKey : string.Empty;

                entry.SetCanonicalName(device.SmartAttributeProfile);
            }
        }

        #endregion
    }
}
