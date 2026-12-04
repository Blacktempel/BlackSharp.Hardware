// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the USB NVMe setup mode detector implementation used by the hardware monitoring system.
    /// </summary>
    public static class UsbNvmeSetupModeDetector
    {
        #region Public

        /// <summary>
        /// Determines whether USB NVMe candidate.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsUsbNvmeCandidate(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var service = StringUtilities.TrimNullPadding(device.Controller.Service);

            // Prefer explicit driver and PCI/USB identity evidence before falling back to model-string markers, which can
            // be copied or customized by enclosure firmware.
            if (service.Equals(ControllerServiceNames.SecNvme, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (IsKnownUsbNvmeController(device))
            {
                return true;
            }

            return HasUsbNvmeTextMarker(device);
        }

        /// <summary>
        /// Processes apply for the USB NVMe setup mode detector component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public static void Apply(StorageDevice device)
        {
            if (device == null)
            {
                return;
            }

            device.Usb.NvmeSetupMode = string.Empty;

            var service      = StringUtilities.TrimNullPadding(device.Controller.Service);
            var vendorID     = device.Controller.VendorID.GetValueOrDefault();
            var bridgeFamily = StringUtilities.TrimNullPadding(device.Usb.BridgeFamily);

            // Samsung's dedicated service uses its vendor-SCSI command set and also proves the bridge family when USB
            // descriptors did not identify it.
            if (service.Equals(ControllerServiceNames.SecNvme, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.NvmeSetupMode = UsbNvmeSetupModeNames.SamsungVendorScsi;

                if (string.IsNullOrWhiteSpace(device.Usb.BridgeFamily))
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Samsung;
                }

                return;
            }

            if (!IsUsbNvmeCandidate(device))
            {
                return;
            }

            // Once the enclosure is known to contain NVMe, select the command set from the strongest available vendor or
            // bridge-family identity.
            if (vendorID == VendorIDConstants.JMicron
             || bridgeFamily.Equals(UsbBridgeFamilyNames.JMicron, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.NvmeSetupMode = UsbNvmeSetupModeNames.JMicronPassThrough;

                return;
            }

            if (vendorID == VendorIDConstants.Realtek
             || bridgeFamily.Equals(UsbBridgeFamilyNames.Realtek, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.NvmeSetupMode = UsbNvmeSetupModeNames.RealtekPassThrough;

                return;
            }

            if (vendorID == VendorIDConstants.Asmedia
             || bridgeFamily.Equals(UsbBridgeFamilyNames.Asmedia, StringComparison.OrdinalIgnoreCase)
             || IsOtherWorldComputingExpress1M2(device))
            {
                device.Usb.NvmeSetupMode = UsbNvmeSetupModeNames.ASMediaPassThrough;

                return;
            }

            if (vendorID == VendorIDConstants.Samsung
             || bridgeFamily.Equals(UsbBridgeFamilyNames.Samsung, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.NvmeSetupMode = UsbNvmeSetupModeNames.SamsungVendorScsi;

                return;
            }

            if (ControllerServiceProbeRules.IsUsbMassStorageService(service))
            {
                device.Usb.NvmeSetupMode = UsbNvmeSetupModeNames.StandardStorageQuery;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether the device is an OWC Express 1M2 enclosure.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsOtherWorldComputingExpress1M2(StorageDevice device)
        {
            return device != null
                && device.Controller.VendorID.GetValueOrDefault() == VendorIDConstants.OtherWorldComputing
                && device.Controller.DeviceID.GetValueOrDefault() == UsbNvmeBridgeProductIDConstants.OtherWorldComputingExpress1M2;
        }

        /// <summary>
        /// Determines whether known USB NVMe controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsKnownUsbNvmeController(StorageDevice device)
        {
            // Match bridge identifiers together with protocol hints to distinguish NVMe setup mode from ordinary USB mass-storage devices.
            if (device == null || !device.Controller.VendorID.HasValue || !device.Controller.DeviceID.HasValue)
            {
                return false;
            }

            var vendorID  = device.Controller.VendorID.Value;
            var productID = device.Controller.DeviceID.Value;

            if (vendorID == VendorIDConstants.Asmedia)
            {
                return productID == UsbNvmeBridgeProductIDConstants.AsmediaAsm2362
                    || productID == UsbNvmeBridgeProductIDConstants.AsmediaAsm2364;
            }

            if (vendorID == VendorIDConstants.Realtek)
            {
                return productID == UsbNvmeBridgeProductIDConstants.RealtekRtl9210
                    || productID == UsbNvmeBridgeProductIDConstants.RealtekRtl9211
                    || productID == UsbNvmeBridgeProductIDConstants.RealtekRtl9220
                    || productID == UsbNvmeBridgeProductIDConstants.RealtekRtl9221;
            }

            if (vendorID == VendorIDConstants.JMicron)
            {
                return productID == UsbNvmeBridgeProductIDConstants.JMicronJms583
                    || productID == UsbNvmeBridgeProductIDConstants.JMicronJms586;
            }

            if (vendorID == VendorIDConstants.OtherWorldComputing)
            {
                return IsOtherWorldComputingExpress1M2(device);
            }

            return false;
        }

        /// <summary>
        /// Determines whether USB NVMe text marker.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasUsbNvmeTextMarker(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var text = string.Join(" ", new[]
            {
                device.DisplayName ?? string.Empty,
                device.DeviceDescription ?? string.Empty,
                device.ProductName ?? string.Empty,
                device.VendorName ?? string.Empty,
                device.Controller.Name ?? string.Empty,
                device.Controller.DeviceName ?? string.Empty,
                device.Controller.HardwareID ?? string.Empty,
                device.Controller.Identifier ?? string.Empty,
                device.DeviceInstanceID ?? string.Empty
            });

            return text.ContainsAny(
                StringComparison.OrdinalIgnoreCase,
                "NVME",
                "NVM EXPRESS",
                "ASM236",
                "ASM246",
                "JMS583",
                "JMS586",
                "RTL921",
                "RTL922");
        }

        #endregion
    }
}
