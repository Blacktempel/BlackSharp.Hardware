// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Provides the storage device diff builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class StorageDeviceDiffBuilder
    {
        #region Public

        /// <summary>
        /// Processes build for the storage device diff builder component.
        /// </summary>
        /// <param name="previous">The previous used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        public static StorageDevicesChangedEventArgs Build(List<StorageDevice> previous, List<StorageDevice> current)
        {
            var args = new StorageDevicesChangedEventArgs();

            // Compare keyed snapshots and clone every published object so event consumers cannot
            // mutate the monitor's current device graph.
            args.Current = StorageDeviceCloneHelper.CloneList(current);

            var oldByKey = ToDictionary(previous);
            var newByKey = ToDictionary(current);

            // Classify every current device as added, updated or unchanged against the previous snapshot.
            foreach (var pair in newByKey)
            {
                if (!oldByKey.TryGetValue(pair.Key, out var oldDevice))
                {
                    args.Added.Add(StorageDeviceCloneHelper.Clone(pair.Value));
                    continue;
                }

                if (StorageDeviceSnapshotComparer.AreDifferent(oldDevice, pair.Value))
                {
                    args.Updated.Add(StorageDeviceCloneHelper.Clone(pair.Value));
                }
            }

            foreach (var pair in oldByKey)
            {
                if (!newByKey.ContainsKey(pair.Key))
                {
                    args.Removed.Add(StorageDeviceCloneHelper.Clone(pair.Value));
                }
            }

            return args;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes to dictionary for the storage device diff builder component.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>The value produced by to dictionary.</returns>
        private static Dictionary<string, StorageDevice> ToDictionary(List<StorageDevice> devices)
        {
            var result = new Dictionary<string, StorageDevice>(StringComparer.OrdinalIgnoreCase);

            if (devices == null)
            {
                return result;
            }

            foreach (var device in devices)
            {
                var key = StorageDeviceIdentityMatcher.GetStableKey(device);

                if (!string.IsNullOrWhiteSpace(key) && !result.ContainsKey(key))
                {
                    result.Add(key, device);
                }
            }

            return result;
        }

        #endregion
    }
}
