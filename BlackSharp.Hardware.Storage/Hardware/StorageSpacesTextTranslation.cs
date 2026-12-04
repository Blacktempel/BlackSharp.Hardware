// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.StorageSpaces;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Resolves Storage Spaces hardware labels and driver statuses for the active storage culture.
    /// </summary>
    internal static class StorageSpacesTextTranslation
    {
        #region Internal

        /// <summary>
        /// Retrieves a localized label from the storage resource catalog.
        /// </summary>
        /// <param name="key">The Storage Spaces text key.</param>
        /// <returns>The localized label.</returns>
        internal static string GetText(StorageSpacesTextKey key)
        {
            return Storage.GetTextProvider().GetText("StorageSpaces." + key);
        }

        /// <summary>
        /// Translates a verified pool or space health status.
        /// </summary>
        /// <param name="status">The reported health status.</param>
        /// <returns>The localized status.</returns>
        internal static string GetHealthStatus(StorageSpacesHealthStatus status)
        {
            return GetText(status switch
            {
                StorageSpacesHealthStatus.Healthy   => StorageSpacesTextKey.HealthHealthy,
                StorageSpacesHealthStatus.Warning   => StorageSpacesTextKey.HealthWarning,
                StorageSpacesHealthStatus.Unhealthy => StorageSpacesTextKey.HealthUnhealthy,
                _                                   => StorageSpacesTextKey.HealthUnknown
            });
        }

        /// <summary>
        /// Translates one of the operational states reported for a storage space.
        /// </summary>
        /// <param name="status">The reported operational status.</param>
        /// <returns>The localized status.</returns>
        internal static string GetOperationalStatus(StorageSpaceOperationalStatus status)
        {
            return GetText(status switch
            {
                StorageSpaceOperationalStatus.OK         => StorageSpacesTextKey.OperationalOK,
                StorageSpaceOperationalStatus.InService  => StorageSpacesTextKey.OperationalInService,
                StorageSpaceOperationalStatus.Incomplete => StorageSpacesTextKey.OperationalIncomplete,
                StorageSpaceOperationalStatus.Degraded   => StorageSpacesTextKey.OperationalDegraded,
                StorageSpaceOperationalStatus.Detached   => StorageSpacesTextKey.OperationalDetached,
                _                                        => StorageSpacesTextKey.OperationalUnknown
            });
        }

        #endregion
    }
}
