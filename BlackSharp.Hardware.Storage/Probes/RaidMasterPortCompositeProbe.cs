// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers raid master port composite entries exposed by the system.
    /// </summary>
    public static class RaidMasterPortCompositeProbe
    {
        #region Public

        /// <summary>
        /// Attempts to populate data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateData(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);

            var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);

            // One master port can expose several controller APIs; merge every successful probe instead of stopping at the first.
            var handle = ioControl.OpenDevice(
                scsiPortPath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                bool changed = false;

                if (device.Controller.Family == StorageControllerFamily.IntelRst || device.Controller.Family == StorageControllerFamily.IntelVroc)
                {
                    if (IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweepFromHandle(device, ioControl, handle, scsiPortPath))
                    {
                        changed = true;
                    }
                }

                if (!StorageProbeIoScope.ShouldStop(ioControl)
                 && CsmiPortCompositeProbe.TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath))
                {
                    changed = true;
                }

                if (!StorageProbeIoScope.ShouldStop(ioControl)
                 && RaidPortCompositeProbe.TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath))
                {
                    changed = true;
                }

                if (changed && string.IsNullOrWhiteSpace(device.Controller.Kind))
                {
                    device.Controller.Kind = ControllerKindNames.RaidPort;
                }

                return changed;
            }
        }

        #endregion
    }
}
