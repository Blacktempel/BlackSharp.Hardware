// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers USB bridge entries exposed by the system.
    /// </summary>
    public static class UsbBridgeProbe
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
            if (device == null || ioControl == null)
            {
                return false;
            }

            UsbBridgeClassifier.Apply(device);
            UsbNvmeSetupModeDetector.Apply(device);

            // Classification narrows the probe order so vendor commands are attempted only against compatible bridge firmware.
            if (!string.IsNullOrWhiteSpace(device.Usb.BridgeFamily))
            {
                ProbeTraceRecorder.Add(device, "USB path: bridge family classified as " + device.Usb.BridgeFamily + ".");
            }

            if (!string.IsNullOrWhiteSpace(device.Usb.NvmeSetupMode))
            {
                ProbeTraceRecorder.Add(device, "USB path: NVMe setup mode classified as " + device.Usb.NvmeSetupMode + ".");
            }

            if (ControllerServiceProbeRules.ShouldFilterNoSmartSupport(device))
            {
                if (string.IsNullOrWhiteSpace(device.FilterReason))
                {
                    device.FilterReason = "No SMART support on this USB storage path.";
                }

                ProbeTraceRecorder.Add(device, "USB path: filtered because the device matches a known no-SMART USB profile.");

                return true;
            }

            var isUsbNvmeCandidate = UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(device);

            if (isUsbNvmeCandidate)
            {
                if (UsbNvmeBridgeProbe.TryPopulateData(device, ioControl))
                {
                    UsbBridgeClassifier.ApplyInquiryHeuristics(device);

                    return true;
                }

                if (ShouldStopAfterSevereUsbIoError(device, ioControl, "USB NVMe bridge probe"))
                {
                    return false;
                }
            }
            else
            {
                ProbeTraceRecorder.Add(device, "USB path: skipping USB-NVMe vendor probe because no positive NVMe bridge marker was detected.");
            }

            if (device.Usb.IsMassStorageLike || UsbBridgeClassifier.IsUsbSatCapableBridge(device))
            {
                var any = UsbMassStorageProbe.TryPopulateData(device, ioControl);

                if (!any && ShouldStopAfterSevereUsbIoError(device, ioControl, "USB mass-storage probe"))
                {
                    return false;
                }

                if (!device.SupportsSmart && UsbVendorScsiSmartProbe.TryPopulateData(device, ioControl))
                {
                    any = true;
                }
                else if (!device.SupportsSmart && ShouldStopAfterSevereUsbIoError(device, ioControl, "USB vendor SCSI SMART probe"))
                {
                    return any;
                }

                if (ScsiInquiryProbe.TryPopulateData(device, ioControl))
                {
                    any = true;
                }
                else if (ShouldStopAfterSevereUsbIoError(device, ioControl, "USB SCSI inquiry probe"))
                {
                    return any;
                }

                if (ScsiCapacityProbe.TryPopulateData(device, ioControl))
                {
                    any = true;
                }
                else if (ShouldStopAfterSevereUsbIoError(device, ioControl, "USB SCSI capacity probe"))
                {
                    return any;
                }

                UsbBridgeClassifier.ApplyInquiryHeuristics(device);

                return any;
            }

            var vendorSmart = UsbVendorScsiSmartProbe.TryPopulateData(device, ioControl);

            if (!vendorSmart && ShouldStopAfterSevereUsbIoError(device, ioControl, "USB vendor SCSI SMART probe"))
            {
                return false;
            }

            var inquiry = ScsiInquiryProbe.TryPopulateData(device, ioControl);

            if (!inquiry && ShouldStopAfterSevereUsbIoError(device, ioControl, "USB SCSI inquiry probe"))
            {
                return vendorSmart;
            }

            var capacity = ScsiCapacityProbe.TryPopulateData(device, ioControl);

            if (!capacity && ShouldStopAfterSevereUsbIoError(device, ioControl, "USB SCSI capacity probe"))
            {
                return vendorSmart || inquiry;
            }

            UsbBridgeClassifier.ApplyInquiryHeuristics(device);

            return vendorSmart || inquiry || capacity;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes should stop after severe USB I/O error for the USB bridge component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="stage">The stage used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldStopAfterSevereUsbIoError(StorageDevice device, IStorageIoControl ioControl, string stage)
        {
            if (ioControl is WindowsStorageIoControl windowsIo && windowsIo.LastIoControlWasSevereDeviceError)
            {
                ProbeTraceRecorder.Add(device, $"USB path: stopping further probing after severe device I/O error during {stage}; ioControl=0x{windowsIo.LastIoControlCode:X8}, lastError={windowsIo.LastIoControlError}.");

                return true;
            }

            return false;
        }

        #endregion
    }
}
