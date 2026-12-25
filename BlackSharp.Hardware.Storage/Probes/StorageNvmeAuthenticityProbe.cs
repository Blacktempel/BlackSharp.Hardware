// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Smart;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Checks selected retail NVMe drive identities against their PCI controller and known firmware signatures.
    /// </summary>
    internal static class StorageNvmeAuthenticityProbe
    {
        #region Fields

        /// <summary>
        /// Matches Samsung retail families documented to use Samsung controllers, optionally with a capacity suffix.
        /// </summary>
        private static readonly Regex s_samsungRetailModel = new(
            @"\ASamsung SSD (970 EVO Plus|970 EVO|970 PRO|980 PRO|980|990 EVO Plus|990 EVO|990 PRO|9100 PRO)(?: with Heatsink)?(?: [1-9][0-9]* ?(?:GB|TB))?\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// Matches a Linux NVMe controller immediately below its PCI endpoint in the resolved sysfs hierarchy.
        /// </summary>
        private static readonly Regex s_linuxPciControllerPath = new(
            @"\A/sys/devices/(?:[^/]+/)*[0-9a-f]{4}:[0-9a-f]{2}:[0-9a-f]{2}\.[0-7]/nvme/nvme[0-9]+\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// Identifies the reported firmware from a documented Samsung 990 PRO counterfeit sample.
        /// </summary>
        private const string Known990ProFirmware = "8888888";

        /// <summary>
        /// Identifies the retail model associated with the reported counterfeit firmware signature.
        /// </summary>
        private const string Samsung990Pro = "990 PRO";

        #endregion

        #region Internal

        /// <summary>
        /// Evaluates the recorded identity of a directly attached retail Samsung NVMe drive.
        /// </summary>
        /// <param name="device">The storage snapshot containing the PCI parent and the NVMe Identify Controller response.</param>
        /// <returns>A comparison when both the retail model and PCI endpoint are known; otherwise <see langword="null"/>.</returns>
        internal static StorageAuthenticityValidation Evaluate(StorageDevice device)
        {
            if (device == null
             || device.BusType != StorageBusType.Nvme
             || device.TransportKind != StorageTransportKind.Nvme
             || device.ProbeStrategy != ProbeStrategy.PciNvmeProbe
             || device.IsUsbConnected
             || !TryGetDirectPciVendorID(device, out var vendorID))
            {
                return null;
            }

            // Skip virtual or unrecognized endpoints even when their Identify payload matches a known signature.
            if (!IsKnownControllerVendor(vendorID))
            {
                return null;
            }

            var data = device.Nvme?.IdentifyControllerData;

            if (!NvmeProbeUtil.HasIdentifyControllerStrings(data))
            {
                return null;
            }

            var model = NvmeProbeUtil.ReadIdentifyControllerModel(data);
            var match = s_samsungRetailModel.Match(model);

            if (!match.Success)
            {
                return null;
            }

            // The OS PCI identity is independent of the model and firmware strings returned by NVMe Identify Controller.
            var firmware       = NvmeProbeUtil.ReadIdentifyControllerFirmware(data);
            bool knownFirmware = string.Equals(match.Groups[1].Value, Samsung990Pro, StringComparison.OrdinalIgnoreCase)
                              && string.Equals(firmware, Known990ProFirmware, StringComparison.Ordinal);

            return new StorageAuthenticityValidation(
                reportedFirmware          : knownFirmware ? firmware : null,
                controllerVendorID        : vendorID,
                expectedControllerVendorID: VendorIDConstants.Samsung,
                knownFirmware             : knownFirmware);
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads a vendor ID only from a PCI parent of a native NVMe controller.
        /// </summary>
        /// <param name="device">The storage snapshot containing the controller topology.</param>
        /// <param name="vendorID">The PCI endpoint vendor ID when its provenance is available.</param>
        /// <returns><see langword="true"/> when the controller uses a native NVMe service and has a direct PCI parent.</returns>
        private static bool TryGetDirectPciVendorID(StorageDevice device, out ushort vendorID)
        {
            vendorID = 0;

            var controller = device.Controller;
            var parent     = device.ParentInstanceID ?? string.Empty;

            if (controller == null || controller.IsUsbStyleHardwareID
             || !VendorIDParser.HasPciPrefix(controller.HardwareID)
             || !VendorIDParser.TryParse(controller.HardwareID, out var observed, out var observedDevice, out _, out _)
             || !observed.HasValue || !observedDevice.HasValue
             || observed.Value == 0 || observed.Value == ushort.MaxValue
             || observedDevice.Value == 0 || observedDevice.Value == ushort.MaxValue)
            {
                return false;
            }

            if (VendorIDParser.HasPciPrefix(parent))
            {
                // The Windows parent devnode and its hardware ID must identify the same endpoint.
                if ((!string.Equals(controller.Service, ControllerServiceNames.StorNvme, StringComparison.OrdinalIgnoreCase)
                  && !string.Equals(controller.Service, ControllerServiceNames.SecNvme , StringComparison.OrdinalIgnoreCase)
                  && !string.Equals(controller.Service, ControllerServiceNames.Solidnvm, StringComparison.OrdinalIgnoreCase))
                 || !VendorIDParser.TryParse(parent, out var parentVendor, out var parentDevice, out _, out _)
                 || parentVendor != observed || parentDevice != observedDevice)
                {
                    return false;
                }
            }
            else if (!string.Equals(controller.Service, ControllerServiceNames.Nvme, StringComparison.OrdinalIgnoreCase)
                  || !s_linuxPciControllerPath.IsMatch(parent))
            {
                return false;
            }

            vendorID = observed.Value;

            return true;
        }

        /// <summary>
        /// Recognizes Samsung and known third-party NVMe controller manufacturers.
        /// </summary>
        /// <param name="vendorID">The directly attached controller's PCI vendor ID.</param>
        /// <returns>Whether the ID is from a recognized SSD controller manufacturer.</returns>
        private static bool IsKnownControllerVendor(ushort vendorID)
        {
            return vendorID == VendorIDConstants.Samsung
                || vendorID == VendorIDConstants.InnogritPci
                || vendorID == VendorIDConstants.MaxioPci
                || vendorID == VendorIDConstants.PhisonPci
                || vendorID == VendorIDConstants.RealtekPci
                || vendorID == VendorIDConstants.SiliconMotionPci;
        }

        #endregion
    }
}
