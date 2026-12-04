// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Probes;

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Recognizes USB-backed disks before device I/O, including USB bridges exposing another storage protocol.
    /// </summary>
    internal static class UsbStorageDeviceIdentifier
    {
        #region Public

        /// <summary>
        /// Checks the disk's PnP identity and already resolved parent topology for USB evidence.
        /// </summary>
        /// <param name="node">The disk interface, or <see langword="null"/>.</param>
        /// <returns>Whether the interface belongs to a USB-backed disk.</returns>
        public static bool IsUsbDevice(PnpDiskNode node)
        {
            return node != null
                && (node.IsUsbConnected
                 || IsUsbInstanceID(node.DeviceInstanceID)
                 || IsUsbInstanceID(node.ParentInstanceID)
                 || IsUsbInstanceID(node.HardwareID)
                 || IsUsbInstanceID(node.ParentHardwareID)
                 || IsUsbService(node.ParentService)
                 || string.Equals(node.ParentClass, ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Checks topology, bus and probe metadata.
        /// </summary>
        /// <param name="device">The disk snapshot, or <see langword="null"/>.</param>
        /// <returns>Whether the disk is connected through USB, regardless of its exposed protocol.</returns>
        public static bool IsUsbDevice(StorageDevice device)
        {
            return device != null
                && (device.IsUsbConnected
                 || device.BusType == StorageBusType.Usb
                 || device.TransportKind == StorageTransportKind.Usb
                 || device.ProbeStrategy == ProbeStrategy.UsbProbe
                 || IsUsbInstanceID(device.DeviceInstanceID)
                 || IsUsbInstanceID(device.ParentInstanceID)
                 || (device.Controller != null
                  && (device.Controller.IsUsbStyleHardwareID
                   || IsUsbService(device.Controller.Service)
                   || string.Equals(device.Controller.Class, ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase))));
        }

        /// <summary>
        /// Recognizes Windows USB instance IDs and resolved Linux USB topology paths.
        /// </summary>
        /// <param name="instanceID">The instance ID or sysfs path.</param>
        /// <returns>Whether the identifier describes USB topology.</returns>
        public static bool IsUsbInstanceID(string instanceID)
        {
            return !string.IsNullOrWhiteSpace(instanceID)
                && (instanceID.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase)
                 || instanceID.StartsWith(@"USBSTOR\", StringComparison.OrdinalIgnoreCase)
                 || instanceID.StartsWith(@"UASPSTOR\", StringComparison.OrdinalIgnoreCase)
                 || instanceID.IndexOf("/usb", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Recognizes Windows and Linux USB mass-storage driver names.
        /// </summary>
        /// <param name="service">The controller service or driver name.</param>
        /// <returns>Whether the service transports storage commands over USB.</returns>
        public static bool IsUsbService(string service)
        {
            return ControllerServiceProbeRules.IsUsbMassStorageService(service)
                || string.Equals(service, "usb-storage", StringComparison.OrdinalIgnoreCase)
                || string.Equals(service, "uas", StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
