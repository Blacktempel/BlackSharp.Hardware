// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Linux;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Utilities;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Pnp
{
    /// <summary>
    /// Discovers Linux sysfs disk entries exposed by the system.
    /// </summary>
    internal static class LinuxSysfsDiskEnumerator
    {
        #region Fields

        /// <summary>
        /// Defines the fixed sys block path value used by this component.
        /// </summary>
        private const string SysBlockPath = "/sys/block";

        /// <summary>
        /// Defines the fixed dev path value used by this component.
        /// </summary>
        private const string DevPath = "/dev";

        #endregion

        #region Public

        /// <summary>
        /// Enumerates available devices from the Linux sysfs block entries.
        /// </summary>
        /// <returns>The disk interfaces with existing device nodes.</returns>
        public static List<PnpDiskNode> EnumerateDiskInterfaces()
        {
            return EnumerateDiskInterfaces(SysBlockPath, DevPath);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Enumerates block entries with matching nodes in the supplied device directory.
        /// </summary>
        /// <param name="sysBlockPath">The directory containing block entries.</param>
        /// <param name="deviceDirectory">The directory containing device nodes.</param>
        /// <returns>The physical disk interfaces that have matching device nodes.</returns>
        internal static List<PnpDiskNode> EnumerateDiskInterfaces(string sysBlockPath, string deviceDirectory)
        {
            var result = new List<PnpDiskNode>();

            if (!Directory.Exists(sysBlockPath))
            {
                return result;
            }

            // /sys/block contains physical disks as well as virtual and composite devices filtered below.
            foreach (var blockDirectory in Directory.EnumerateDirectories(sysBlockPath))
            {
                var name = Path.GetFileName(blockDirectory);

                if (ShouldSkipBlockDevice(name))
                {
                    continue;
                }

                var devicePath = Path.Combine(deviceDirectory, name);

                // Publish only sysfs entries backed by an accessible block node under /dev.
                if (!File.Exists(devicePath))
                {
                    continue;
                }

                result.Add(CreateNode(blockDirectory, name, devicePath));
            }

            return result;
        }

        /// <summary>
        /// Processes should skip block device for the Linux sysfs disk component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldSkipBlockDevice(string name)
        {
            return LinuxStoragePathUtilities.ShouldSkipBlockDevice(name);
        }

        /// <summary>
        /// Creates node.
        /// </summary>
        /// <param name="blockDirectory">The block directory used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>A new node instance.</returns>
        internal static PnpDiskNode CreateNode(string blockDirectory, string name, string devicePath)
        {
            // Linux spreads disk identity across the block node and its device symlink. Resolve
            // both before constructing the platform-neutral PnP snapshot.
            var deviceDirectory = Path.Combine(blockDirectory, "device");
            var model           = ReadSysfsString(deviceDirectory, "model" );
            var vendor          = ReadSysfsString(deviceDirectory, "vendor");
            var revision        = ReadSysfsString(deviceDirectory, "rev"   );
            var serial          = ReadSysfsString(deviceDirectory, "serial");
            var driver          = ResolveDriverName(deviceDirectory);
            var subsystem       = ResolveSubsystemName(deviceDirectory);
            var hardwareID      = BuildHardwareID(deviceDirectory);
            var controllerName  = ResolveControllerName(deviceDirectory, driver, subsystem);

            var node = new PnpDiskNode();

            node.DevicePath           = devicePath;
            node.DeviceInstanceID     = LinuxPathUtilities.ResolveRealPath(blockDirectory);
            node.ParentInstanceID     = LinuxPathUtilities.ResolveRealPath(deviceDirectory);
            node.DeviceDescription    = StringUtilities.FirstNonEmpty(model, name);
            node.FriendlyName         = StringUtilities.FirstNonEmpty(model, name);
            node.HardwareID           = hardwareID;
            node.ParentHardwareID     = hardwareID;
            node.ParentClass          = ResolveControllerClass(driver, subsystem, name);
            node.ParentService        = driver;
            node.ParentDisplayName    = controllerName;
            node.ControllerIdentifier = BuildControllerIdentifier(driver, hardwareID, deviceDirectory);

            node.IsUsbConnected       = UsbStorageDeviceIdentifier.IsUsbInstanceID(node.ParentInstanceID)
                                     || UsbStorageDeviceIdentifier.IsUsbService(driver);

            if (!string.IsNullOrWhiteSpace(vendor) && string.IsNullOrWhiteSpace(node.ParentDisplayName))
            {
                node.ParentDisplayName = vendor;
            }

            if (!string.IsNullOrWhiteSpace(serial) && string.IsNullOrWhiteSpace(node.DeviceInstanceID))
            {
                // A serial is only a fallback; a canonical sysfs path is stable across rescans.
                node.DeviceInstanceID = serial;
            }

            if (!string.IsNullOrWhiteSpace(revision) && node.DeviceDescription.IndexOf(revision, StringComparison.OrdinalIgnoreCase) < 0)
            {
                node.DeviceDescription = StringUtilities.TrimNullPadding(node.DeviceDescription + " " + revision);
            }

            return node;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves controller class.
        /// </summary>
        /// <param name="driver">The driver used by the operation.</param>
        /// <param name="subsystem">The subsystem used by the operation.</param>
        /// <param name="blockName">The block name used by the operation.</param>
        /// <returns>The resolved controller class value.</returns>
        private static string ResolveControllerClass(string driver, string subsystem, string blockName)
        {
            if (blockName.StartsWith("nvme", StringComparison.OrdinalIgnoreCase) || string.Equals(driver, "nvme", StringComparison.OrdinalIgnoreCase))
            {
                return ControllerClassNames.ScsiAdapter;
            }

            if (string.Equals(driver, "usb-storage", StringComparison.OrdinalIgnoreCase) || string.Equals(driver, "uas", StringComparison.OrdinalIgnoreCase))
            {
                return ControllerClassNames.Usb;
            }

            if (string.Equals(subsystem, "scsi", StringComparison.OrdinalIgnoreCase) || string.Equals(subsystem, "block", StringComparison.OrdinalIgnoreCase))
            {
                return ControllerClassNames.ScsiAdapter;
            }

            return ControllerClassNames.ScsiAdapter;
        }

        /// <summary>
        /// Resolves controller name.
        /// </summary>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <param name="driver">The driver used by the operation.</param>
        /// <param name="subsystem">The subsystem used by the operation.</param>
        /// <returns>The resolved controller name value.</returns>
        private static string ResolveControllerName(string deviceDirectory, string driver, string subsystem)
        {
            var pciName = FindFirstParentFileValue(deviceDirectory, "label");

            if (!string.IsNullOrWhiteSpace(pciName))
            {
                return pciName;
            }

            if (!string.IsNullOrWhiteSpace(driver))
            {
                return driver;
            }

            return subsystem ?? string.Empty;
        }

        /// <summary>
        /// Builds hardware ID.
        /// </summary>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <returns>The constructed hardware ID value.</returns>
        private static string BuildHardwareID(string deviceDirectory)
        {
            var vendor   = FindFirstParentFileValue(deviceDirectory, "vendor"  );
            var device   = FindFirstParentFileValue(deviceDirectory, "device"  );
            var revision = FindFirstParentFileValue(deviceDirectory, "revision");

            if (TryParseLinuxHex(vendor, out var vendorID) && TryParseLinuxHex(device, out var deviceID))
            {
                var hardwareID = string.Format(CultureInfo.InvariantCulture, @"PCI\VEN_{0:X4}&DEV_{1:X4}", vendorID, deviceID);

                if (TryParseLinuxHex(revision, out var revisionID))
                {
                    hardwareID += string.Format(CultureInfo.InvariantCulture, "&REV_{0:X2}", revisionID & 0xFF);
                }

                return hardwareID;
            }

            return string.Empty;
        }

        /// <summary>
        /// Builds controller identifier.
        /// </summary>
        /// <param name="driver">The driver used by the operation.</param>
        /// <param name="hardwareID">The hardware ID used by the operation.</param>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <returns>The constructed controller identifier value.</returns>
        private static string BuildControllerIdentifier(string driver, string hardwareID, string deviceDirectory)
        {
            var left = string.IsNullOrWhiteSpace(driver)
                ? StorageTextConstants.GenericControllerIdentifierPrefix
                : driver.Substring(0, Math.Min(3, driver.Length)).ToUpperInvariant();

            var right = string.Empty;

            if (!string.IsNullOrWhiteSpace(hardwareID))
            {
                right = hardwareID.Length >= 21 ? hardwareID.Substring(17, 4).ToUpperInvariant() : hardwareID.ToUpperInvariant();
            }
            else
            {
                var realPath = LinuxPathUtilities.ResolveRealPath(deviceDirectory);

                right = Math.Abs(realPath.GetHashCode()).ToString("X4", CultureInfo.InvariantCulture);

                if (right.Length > 4)
                {
                    right = right.Substring(0, 4);
                }
            }

            return left + StorageTextConstants.ControllerIdentifierSeparator + right;
        }

        /// <summary>
        /// Resolves link name.
        /// </summary>
        /// <param name="linkPath">The link path used by the operation.</param>
        /// <returns>The resolved link name value.</returns>
        private static string ResolveLinkName(string linkPath)
        {
            var target = LinuxPathUtilities.ResolveRealPath(linkPath);

            return string.IsNullOrWhiteSpace(target) ? string.Empty : Path.GetFileName(target);
        }

        /// <summary>
        /// Processes find first parent file value for the Linux sysfs disk component.
        /// </summary>
        /// <param name="startDirectory">The start directory used by the operation.</param>
        /// <param name="fileName">The file name used by the operation.</param>
        /// <returns>The value produced by find first parent file value.</returns>
        private static string FindFirstParentFileValue(string startDirectory, string fileName)
        {
            var current = LinuxPathUtilities.ResolveRealPath(startDirectory);

            // Inspect the starting directory and up to seven parents for the requested sysfs property.
            for (int i = 0; i < 8 && !string.IsNullOrWhiteSpace(current); ++i)
            {
                var candidate = Path.Combine(current, fileName);
                var value     = ReadFileString(candidate);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }

                current = Directory.GetParent(current)?.FullName;
            }

            return string.Empty;
        }

        /// <summary>
        /// Reads sysfs string from the underlying device or platform.
        /// </summary>
        /// <param name="directory">The directory used by the operation.</param>
        /// <param name="fileName">The file name used by the operation.</param>
        /// <returns>The sysfs string value read from the underlying device or platform.</returns>
        private static string ReadSysfsString(string directory, string fileName)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return string.Empty;
            }

            return ReadFileString(Path.Combine(directory, fileName));
        }

        /// <summary>
        /// Reads file string from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The file string value read from the underlying device or platform.</returns>
        private static string ReadFileString(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return string.Empty;
                }

                return StringUtilities.TrimNullPadding(File.ReadAllText(path));
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Attempts to parse Linux hex.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseLinuxHex(string text, out int value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            text = text.Trim();

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(2);
            }

            return int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Resolves driver name.
        /// </summary>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <returns>The resolved driver name value.</returns>
        private static string ResolveDriverName(string deviceDirectory)
        {
            return ResolveAncestorLinkName(deviceDirectory, "driver");
        }

        /// <summary>
        /// Resolves subsystem name.
        /// </summary>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <returns>The resolved subsystem name value.</returns>
        private static string ResolveSubsystemName(string deviceDirectory)
        {
            return ResolveAncestorLinkName(deviceDirectory, "subsystem");
        }

        /// <summary>
        /// Resolves ancestor link name.
        /// </summary>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <param name="entryName">The entry name used by the operation.</param>
        /// <returns>The resolved ancestor link name value.</returns>
        private static string ResolveAncestorLinkName(string deviceDirectory, string entryName)
        {
            return ResolveLinkName(LinuxPathUtilities.SearchUpwardsForEntry(LinuxPathUtilities.ResolveRealPath(deviceDirectory), entryName));
        }

        #endregion
    }
}
