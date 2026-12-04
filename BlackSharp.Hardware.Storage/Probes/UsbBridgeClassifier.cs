// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the USB bridge classifier implementation used by the hardware monitoring system.
    /// </summary>
    public static class UsbBridgeClassifier
    {
        #region Public

        /// <summary>
        /// Processes apply for the USB bridge classifier component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public static void Apply(StorageDevice device)
        {
            if (device == null)
            {
                return;
            }

            var vendorID  = device.Controller.VendorID.GetValueOrDefault();
            var productID = device.Controller.DeviceID.GetValueOrDefault();
            var service   = StringUtilities.TrimNullPadding(device.Controller.Service);

            // The Windows storage service identifies the transport protocol more reliably than inquiry text alone.
            device.Usb.IsMassStorageLike =
                ControllerServiceProbeRules.IsUsbMassStorageService(service)
             || string.Equals(device.Controller.Class, ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase);

            if (service.Equals(ControllerServiceNames.UaspStor, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.MassStorageProtocolName = UsbMassStorageProtocolNames.Uasp;
            }
            else if (service.Equals(ControllerServiceNames.UsbStor, StringComparison.OrdinalIgnoreCase) || service.Equals(ControllerServiceNames.UsbStorWithTrailingSpace, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.MassStorageProtocolName = UsbMassStorageProtocolNames.Bot;
            }
            else if (service.Equals(ControllerServiceNames.AsusStpt, StringComparison.OrdinalIgnoreCase))
            {
                device.Usb.MassStorageProtocolName = UsbMassStorageProtocolNames.Asus;
            }

            if (vendorID == VendorIDConstants.OtherWorldComputing
             && productID == UsbNvmeBridgeProductIDConstants.OtherWorldComputingExpress1M2)
            {
                device.Usb.BridgeFamily = UsbBridgeFamilyNames.Asmedia;
            }

            else switch (vendorID)
            {
                case VendorIDConstants.Asmedia:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Asmedia;
                } break;
                case VendorIDConstants.Realtek:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Realtek;
                } break;
                case VendorIDConstants.JMicron:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.JMicron;
                } break;
                case VendorIDConstants.Samsung:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Samsung;
                } break;
                case VendorIDConstants.Buffalo:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Buffalo;
                } break;
                case VendorIDConstants.IoData:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.IoData;
                } break;
                case VendorIDConstants.Sunplus:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Sunplus;
                } break;
                case VendorIDConstants.Logitec:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Logitec;
                } break;
                case VendorIDConstants.Initio:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Initio;
                } break;
                case VendorIDConstants.Cypress:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Cypress;
                } break;
                case VendorIDConstants.Oxford:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Oxford;
                } break;
                case VendorIDConstants.Prolific:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Prolific;
                } break;
                case VendorIDConstants.Genesys:
                {
                    device.Usb.BridgeFamily = UsbBridgeFamilyNames.Genesys;
                } break;
            }

            if (string.IsNullOrWhiteSpace(device.VendorName) && !string.IsNullOrWhiteSpace(device.Usb.BridgeFamily))
            {
                device.VendorName = device.Usb.BridgeFamily;
            }
        }

        /// <summary>
        /// Determines whether NVMe bridge.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsNvmeBridge(StorageDevice device)
        {
            return UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(device);
        }

        /// <summary>
        /// Determines whether USB sat capable bridge.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsUsbSatCapableBridge(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (IsNvmeBridge(device))
            {
                // NVMe bridge command sets are vendor-specific and must not receive ATA SAT commands merely because the
                // enclosure also uses a generic USB storage service.
                return false;
            }

            var family = device.Usb.BridgeFamily ?? string.Empty;

            // These bridge families are known to expose ATA devices through SAT-compatible pass-through variants.
            if (family.Equals(UsbBridgeFamilyNames.Asmedia, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.JMicron, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Realtek, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Buffalo, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.IoData, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Sunplus, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Logitec, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Initio, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Cypress, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Oxford, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Prolific, StringComparison.OrdinalIgnoreCase)
             || family.Equals(UsbBridgeFamilyNames.Genesys, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Unknown USB/UASP bridges remain eligible for the safe generic SAT probe; command failure is handled by the
            // fallback sequence without changing device identity.
            return ControllerServiceProbeRules.IsUsbMassStorageService(device.Controller.Service);
        }

        /// <summary>
        /// Applies inquiry heuristics.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public static void ApplyInquiryHeuristics(StorageDevice device)
        {
            if (device == null)
            {
                return;
            }

            // Promote a known bridge family only when the inquiry vendor is empty or contains a generic placeholder.
            if (!string.IsNullOrWhiteSpace(device.Usb.BridgeFamily))
            {
                if (string.IsNullOrWhiteSpace(device.VendorName)
                 || device.VendorName.StartsWith(StorageTextConstants.Standard, StringComparison.OrdinalIgnoreCase)
                 || device.VendorName.StartsWith(StorageTextConstants.Vendor, StringComparison.OrdinalIgnoreCase))
                {
                    device.VendorName = device.Usb.BridgeFamily;
                }
            }

            // Certain JMicron enclosures replace model characters with an X; the USB hardware ID retains the missing suffix.
            if (!string.IsNullOrWhiteSpace(device.ProductName)
             && device.Usb.BridgeFamily.Equals(UsbBridgeFamilyNames.JMicron, StringComparison.OrdinalIgnoreCase)
             && device.ProductName.StartsWith(UsbBridgeFamilyNames.JMicronJmb3Prefix, StringComparison.OrdinalIgnoreCase)
             && device.Controller.HardwareID.Length >= 21)
            {
                char c1 = device.Controller.HardwareID[19];
                char c2 = device.Controller.HardwareID[20];

                if (device.ProductName.Length >= 14 && device.ProductName[13] == 'X')
                {
                    var chars = device.ProductName.ToCharArray();

                    chars[12]          = c1;
                    chars[13]          = c2;
                    device.ProductName = new string(chars);
                }
            }

            if (string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                var protocol = string.IsNullOrWhiteSpace(device.Usb.MassStorageProtocolName) ? StorageTextConstants.Usb : (StorageTextConstants.UsbPrefix + device.Usb.MassStorageProtocolName);

                if (!string.IsNullOrWhiteSpace(device.Usb.BridgeFamily))
                {
                    device.Controller.Kind = protocol + " " + device.Usb.BridgeFamily;
                }
                else
                {
                    device.Controller.Kind = protocol;
                }
            }
        }

        #endregion
    }
}
