// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the controller service probe rules implementation used by the hardware monitoring system.
    /// </summary>
    public static class ControllerServiceProbeRules
    {
        #region Fields

        /// <summary>
        /// Stores the known rocket raid service prefixes entries used by this component.
        /// </summary>
        public static readonly string[] RocketRaidServicePrefixes =
        {
            "hpt",
            "rr"
        };

        /// <summary>
        /// Stores the known high point controller markers entries used by this component.
        /// </summary>
        public static readonly string[] HighPointControllerMarkers =
        {
            "HighPoint",
            "RocketRAID",
            "Rocket RAID",
            "VEN_1103",
            "PCI\\VEN_1103",
            "VEN_HPT",
            "HPT"
        };

        /// <summary>
        /// Stores the known mega raid controller markers entries used by this component.
        /// </summary>
        public static readonly string[] MegaRaidControllerMarkers =
        {
            "MegaRAID",
            "Mega RAID",
            "MegaSAS",
            "Mega SAS",
            "PERC",
            "PowerEdge RAID",
            "Dell PERC",
            "LSI MegaRAID",
            "AVAGO MegaRAID",
            "Broadcom MegaRAID",
            "VEN_1000",
            "PCI\\VEN_1000"
        };

        #endregion

        #region Public

        /// <summary>
        /// Determines whether USB mass storage service.
        /// </summary>
        /// <param name="controllerService">The controller service used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsUsbMassStorageService(string controllerService)
        {
            if (string.IsNullOrWhiteSpace(controllerService))
            {
                return false;
            }

            var service = StringUtilities.TrimNullPadding(controllerService);

            return service.Equals(ControllerServiceNames.UaspStor, StringComparison.OrdinalIgnoreCase)
                || service.Equals(ControllerServiceNames.UsbStor, StringComparison.OrdinalIgnoreCase)
                || service.Equals(ControllerServiceNames.UsbStorWithTrailingSpace, StringComparison.OrdinalIgnoreCase)
                || service.Equals(ControllerServiceNames.AsusStpt, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Determines whether mega raid service.
        /// </summary>
        /// <param name="controllerService">The controller service used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsMegaRaidService(string controllerService)
        {
            if (string.IsNullOrWhiteSpace(controllerService))
            {
                return false;
            }

            var service = StringUtilities.TrimNullPadding(controllerService);

            return service.Any(ControllerServiceGroups.MegaRaidControllerServices, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Determines whether mega raid controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsMegaRaidController(StorageDevice device)
        {
            return IsController(device, StorageControllerFamily.MegaRaid, IsMegaRaidService, MegaRaidControllerMarkers);
        }

        /// <summary>
        /// Determines whether high point rocket raid service.
        /// </summary>
        /// <param name="controllerService">The controller service used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsHighPointRocketRaidService(string controllerService)
        {
            if (string.IsNullOrWhiteSpace(controllerService))
            {
                return false;
            }

            var service = StringUtilities.TrimNullPadding(controllerService);

            if (service.Any(ControllerServiceGroups.RocketRaidControllerServices, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }

            return service.StartsWithAny(StringComparison.OrdinalIgnoreCase, RocketRaidServicePrefixes);
        }

        /// <summary>
        /// Determines whether high point rocket raid controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsHighPointRocketRaidController(StorageDevice device)
        {
            return IsController(
                device,
                StorageControllerFamily.RocketRaid,
                IsHighPointRocketRaidService,
                HighPointControllerMarkers);
        }

        /// <summary>
        /// Determines whether ATA like SCSI controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsAtaLikeScsiController(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var service         = StringUtilities.TrimNullPadding(device.Controller.Service);
            var controllerClass = StringUtilities.TrimNullPadding(device.Controller.Class);
            var deviceTypeLabel = StringUtilities.TrimNullPadding(device.DeviceTypeLabel);

            // Combine service, class, and reported device type because RAID drivers often expose ATA disks through SCSI devnodes.
            if (controllerClass.Equals(ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (IsHighPointRocketRaidController(device)
             || IsMegaRaidController(device))
            {
                return true;
            }

            if (service.Equals(ControllerServiceNames.AmdSata, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.AmdSataAlt, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.AsusStpt, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.Storahci, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.UaspStor, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if ((service.Equals(ControllerServiceNames.LsiSas, StringComparison.OrdinalIgnoreCase)
              || service.Equals(ControllerServiceNames.LsiSas2, StringComparison.OrdinalIgnoreCase)
              || service.Equals(ControllerServiceNames.LsiSas2i, StringComparison.OrdinalIgnoreCase)
              || service.Equals(ControllerServiceNames.LsiSas3, StringComparison.OrdinalIgnoreCase)
              || service.Equals(ControllerServiceNames.LsiSas3i, StringComparison.OrdinalIgnoreCase))
             && deviceTypeLabel.StartsWith("ATA ", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if ((service.Equals(ControllerServiceNames.ItSas35, StringComparison.OrdinalIgnoreCase)
              || service.Equals(ControllerServiceNames.ItSas35i, StringComparison.OrdinalIgnoreCase))
             && controllerClass.Equals(ControllerClassNames.Sas, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Determines whether SCSI raid controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsScsiRaidController(StorageDevice device)
        {
            // Combine controller class, service, and hardware identifiers because no single Windows property reliably identifies every RAID stack.
            if (device == null)
            {
                return false;
            }

            var service         = StringUtilities.TrimNullPadding(device.Controller.Service);
            var controllerClass = StringUtilities.TrimNullPadding(device.Controller.Class);

            if (IsMegaRaidController(device))
            {
                return true;
            }

            if (IsHighPointRocketRaidController(device))
            {
                return true;
            }

            if (service.Equals(ControllerServiceNames.LsiSas, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.LsiSas2, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.LsiSas2i, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.LsiSas3, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.LsiSas3i, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.ItSas35, StringComparison.OrdinalIgnoreCase)
             || service.Equals(ControllerServiceNames.ItSas35i, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (controllerClass.Equals(ControllerClassNames.Sas, StringComparison.OrdinalIgnoreCase)
             || controllerClass.Equals(ControllerClassNames.Raid, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Processes should filter no SMART support for the controller service probe rules component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool ShouldFilterNoSmartSupport(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var display = device.DisplayName ?? string.Empty;

            return display.StartsWith(StorageDetectionFilter.Drobo5D, StringComparison.OrdinalIgnoreCase)
                || display.StartsWith(StorageDetectionFilter.VirtualDisk, StringComparison.OrdinalIgnoreCase);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Identifies Intel RST or VROC evidence in a controller service name.
        /// </summary>
        /// <param name="controllerService">The reported service name.</param>
        /// <returns>Whether the service name identifies an Intel RAID driver.</returns>
        internal static bool IsIntelRaidService(string controllerService)
        {
            var service = StringUtilities.TrimNullPadding(controllerService);

            // The Intel VMD service is "iaStorAVC": the "V" sits between "iaStor" and "A", so a plain
            // "iaStor" prefix misses it. A controller reported with an unknown family then falls back
            // to the device protocol property query (PropertyID 50), which corrupts the pool on the
            // Intel RST VMD driver (bugcheck 0x139, INVALID_BALANCED_TREE).
            return service.StartsWith(ControllerServiceNames.IaStorPrefix, StringComparison.OrdinalIgnoreCase)
                || service.StartsWith(ControllerServiceNames.IaStorAV, StringComparison.OrdinalIgnoreCase)
                || service.Equals(ControllerServiceNames.IaVroc, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Determines whether the Windows storage query may use the device protocol property.
        /// </summary>
        /// <param name="device">The device with the detected controller metadata.</param>
        /// <returns>Whether the controller data lacks Intel RST or VROC evidence.</returns>
        internal static bool AllowsNvmeDeviceProtocolQuery(StorageDevice device)
        {
            var controller = device.Controller;

            return controller == null
                || (!controller.HasIntelRaidAncestor
                 && controller.Family != StorageControllerFamily.IntelRst
                 && controller.Family != StorageControllerFamily.IntelVroc
                 && !IsIntelRaidService(controller.Service));
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether controller.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="isService">The is service used by the operation.</param>
        /// <param name="markers">The markers used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsController(
            StorageDevice device,
            StorageControllerFamily family,
            Func<string, bool> isService,
            string[] markers)
        {
            if (device == null)
            {
                return false;
            }

            if (device.Controller.Family == family
             || isService(device.Controller.Service))
            {
                return true;
            }

            return ContainsMarker(markers,
                device.Controller.Name,
                device.Controller.Identifier,
                device.Controller.HardwareID,
                device.DevicePath,
                device.DeviceInstanceID,
                device.DeviceTypeLabel,
                device.DisplayName,
                device.ProductName);
        }

        /// <summary>
        /// Determines whether marker.
        /// </summary>
        /// <param name="markers">The markers used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ContainsMarker(string[] markers, params string[] values)
        {
            // Normalize null-padded PnP/service strings before matching any known controller marker;
            // firmware frequently pads fixed-width fields with NUL bytes.
            if (markers == null || values == null)
            {
                return false;
            }

            // Compare every non-empty identity value with every configured service marker.
            for (int valueIndex = 0; valueIndex < values.Length; ++valueIndex)
            {
                var value = StringUtilities.TrimNullPadding(values[valueIndex]);

                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                // Test all markers against the current normalized identity string.
                for (int markerIndex = 0; markerIndex < markers.Length; ++markerIndex)
                {
                    var marker = markers[markerIndex];

                    if (!string.IsNullOrWhiteSpace(marker)
                     && value.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        #endregion
    }
}
