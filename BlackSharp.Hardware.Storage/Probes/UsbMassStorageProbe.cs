// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers USB mass storage entries exposed by the system.
    /// </summary>
    public static class UsbMassStorageProbe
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
            bool identified = false;
            bool smart      = false;

            // SAT is the standards-based path; proprietary bridge probes are attempted later only when classification permits them.
            if (ScsiSatProbe.TryPopulateIdentifyData(device, ioControl))
            {
                identified = true;

                ProbeTraceRecorder.Add(device, "USB mass-storage: SAT identify succeeded.");
            }
            else if (StandardAtaProbe.TryPopulateIdentifyData(device, ioControl))
            {
                identified = true;

                ProbeTraceRecorder.Add(device, "USB mass-storage: ATA identify succeeded.");
            }
            else if (ScsiInquiryProbe.TryPopulateData(device, ioControl))
            {
                identified = true;

                ProbeTraceRecorder.Add(device, "USB mass-storage: SCSI inquiry succeeded.");
            }

            if (ScsiSatProbe.TryPopulateSmartData(device, ioControl))
            {
                smart = true;

                ProbeTraceRecorder.Add(device, "USB mass-storage: SAT SMART succeeded.");
            }
            else if (SmartProbe.TryPopulateSmartData(device, ioControl))
            {
                smart = true;

                ProbeTraceRecorder.Add(device, "USB mass-storage: ATA SMART succeeded.");
            }

            if (ScsiCapacityProbe.TryPopulateData(device, ioControl))
            {
                identified = true;

                ProbeTraceRecorder.Add(device, "USB mass-storage: SCSI capacity succeeded.");
            }

            UsbBridgeClassifier.ApplyInquiryHeuristics(device);

            return identified || smart;
        }

        #endregion
    }
}
