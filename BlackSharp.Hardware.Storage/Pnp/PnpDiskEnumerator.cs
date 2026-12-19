// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Utilities;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using AdvApi32 = BlackSharp.Core.Interop.Windows.Native.AdvApi32;
using CfgMgr32 = BlackSharp.Core.Interop.Windows.Native.CfgMgr32;
using OS = BlackSharp.Core.Platform.OperatingSystem;
using SetupApi = BlackSharp.Core.Interop.Windows.Native.SetupApi;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;
using WindowsKernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Storage.Pnp
{
    /// <summary>
    /// Discovers PnP disk entries exposed by the system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public static class PnpDiskEnumerator
    {
        #region Fields

        /// <summary>
        /// Maximum number of device-tree nodes inspected for storage connection metadata.
        /// </summary>
        private const int MaximumStorageAncestorDepth = 32;

        /// <summary>
        /// Stores the shared disk interface guid state used across component instances.
        /// </summary>
        private static Guid DiskInterfaceGuid = new("53f56307-b6bf-11d0-94f2-00a0c91efb8b");

        #endregion

        #region Public

        /// <summary>
        /// Enumerates disk interfaces.
        /// </summary>
        /// <returns>The enumerate disk interfaces entries.</returns>
        /// <exception cref="Win32Exception">Thrown when the operation cannot be completed.</exception>
        public static List<PnpDiskNode> EnumerateDiskInterfaces()
        {
            return EnumerateDiskInterfaces(Storage.ExcludeUsbDevices);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Enumerates disk topology using the USB-exclusion value captured for one scan.
        /// </summary>
        /// <param name="excludeUsbDevices">Whether USB-backed disk interfaces should be omitted.</param>
        /// <returns>The disk interfaces permitted by the captured setting.</returns>
        /// <exception cref="Win32Exception">Thrown when Windows interface enumeration fails.</exception>
        internal static List<PnpDiskNode> EnumerateDiskInterfaces(bool excludeUsbDevices)
        {
            // Keep platform enumeration separate because Linux sysfs and Windows SetupAPI expose different topology primitives.
            if (OS.IsLinux())
            {
                var nodes = LinuxSysfsDiskEnumerator.EnumerateDiskInterfaces();

                return excludeUsbDevices
                     ? nodes.Where(node => !UsbStorageDeviceIdentifier.IsUsbDevice(node)).ToList()
                     : nodes;
            }

            if (!OS.IsWindows())
            {
                return new List<PnpDiskNode>();
            }

            var result = new List<PnpDiskNode>();

            var flags = SetupApi.DigcfPresent | SetupApi.DigcfDeviceInterface;
            var infoSet = SetupApi.SetupDiGetClassDevs(ref DiskInterfaceGuid, null, IntPtr.Zero, flags);

            if (infoSet == WindowsKernel32.InvalidHandle)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    $"{nameof(SetupApi.SetupDiGetClassDevs)} failed.");
            }

            try
            {
                uint index = 0;

                // Enumerate disk interfaces until SetupAPI reports that the device set is exhausted.
                while (true)
                {
                    var interfaceData = new DeviceInterfaceData();

                    interfaceData.Size = Marshal.SizeOf<DeviceInterfaceData>();

                    var ok = SetupApi.SetupDiEnumDeviceInterfaces(
                        infoSet,
                        IntPtr.Zero,
                        ref DiskInterfaceGuid,
                        index,
                        ref interfaceData);

                    if (!ok)
                    {
                        var error = Marshal.GetLastWin32Error();

                        if (error == Win32ErrorCodes.NoMoreItems)
                        {
                            break;
                        }

                        throw new Win32Exception(
                            error,
                            $"{nameof(SetupApi.SetupDiEnumDeviceInterfaces)} failed.");
                    }

                    var node = ReadInterface(infoSet, ref interfaceData);

                    if (!excludeUsbDevices || !UsbStorageDeviceIdentifier.IsUsbDevice(node))
                    {
                        result.Add(node);
                    }

                    ++index;
                }
            }
            finally
            {
                SetupApi.SetupDiDestroyDeviceInfoList(infoSet);
            }

            return result;
        }

        /// <summary>
        /// Retrieves setup di instance ID.
        /// </summary>
        /// <param name="infoSet">The info set used by the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <returns>The requested setup di instance ID.</returns>
        internal static string GetSetupDiInstanceID(IntPtr infoSet, ref DeviceInfoData deviceInfoData)
        {
            var buffer = new char[512];

            if (!SetupApi.SetupDiGetDeviceInstanceId(infoSet, ref deviceInfoData, buffer, buffer.Length, out _))
            {
                return string.Empty;
            }

            return StringUtilities.TrimNullPadding(new string(buffer));
        }

        /// <summary>
        /// Reads and decodes a SetupAPI device registry property.
        /// </summary>
        /// <param name="infoSet">The handle of the SetupAPI device information set.</param>
        /// <param name="deviceInfoData">The SetupAPI record for the requested device.</param>
        /// <param name="property">The SetupAPI registry property selector.</param>
        /// <returns>The decoded property text, or an empty string when the property is empty or unavailable.</returns>
        internal static string GetSetupDiPropertyString(
            IntPtr infoSet,
            ref DeviceInfoData deviceInfoData,
            uint property)
        {
            SetupApi.SetupDiGetDeviceRegistryProperty(
                infoSet,
                ref deviceInfoData,
                property,
                out var propertyType,
                null,
                0,
                out var requiredSize);

            if (requiredSize <= 2)
            {
                return string.Empty;
            }

            var buffer       = new byte[requiredSize];

            if (!SetupApi.SetupDiGetDeviceRegistryProperty(
                infoSet,
                ref deviceInfoData,
                property,
                out propertyType,
                buffer,
                (uint)buffer.Length,
                out requiredSize))
            {
                return string.Empty;
            }

            return DecodeRegistryPropertyString(buffer, (int)requiredSize, propertyType);
        }

        /// <summary>
        /// Retrieves device ID.
        /// </summary>
        /// <param name="devInst">The dev inst used by the operation.</param>
        /// <returns>The requested device ID.</returns>
        internal static string GetDeviceID(uint devInst)
        {
            var buffer = new char[512];

            if (CfgMgr32.CM_Get_Device_ID(devInst, buffer, buffer.Length, 0) != 0)
            {
                return string.Empty;
            }

            return StringUtilities.TrimNullPadding(new string(buffer));
        }

        /// <summary>
        /// Reads and decodes a Configuration Manager device node registry property.
        /// </summary>
        /// <param name="devInst">The Configuration Manager device instance handle.</param>
        /// <param name="property">The Configuration Manager registry property selector.</param>
        /// <returns>The decoded property text, or an empty string when the native read fails.</returns>
        internal static string GetDevNodeRegistryPropertyString(uint devInst, uint property)
        {
            int requiredSize = 1024;
            var buffer       = new byte[requiredSize];

            if (CfgMgr32.CM_Get_DevNode_Registry_Property(devInst, property, out var propertyType, buffer, ref requiredSize, 0) != 0)
            {
                return string.Empty;
            }

            return DecodeRegistryPropertyString(buffer, requiredSize, (uint)propertyType);
        }

        /// <summary>
        /// Reads and decodes a Configuration Manager device node registry property by numeric ID.
        /// </summary>
        /// <param name="devInst">The Configuration Manager device instance handle.</param>
        /// <param name="propertyID">The native registry property ID.</param>
        /// <returns>The decoded property text, or an empty string when the native read fails.</returns>
        internal static string GetRawDevNodeRegistryPropertyString(uint devInst, uint propertyID)
        {
            int requiredSize = 1024;
            var buffer = new byte[requiredSize];

            if (CfgMgr32.CM_Get_DevNode_Registry_Property(devInst, propertyID, out var propertyType, buffer, ref requiredSize, 0) != 0)
            {
                return string.Empty;
            }

            return DecodeRegistryPropertyString(buffer, requiredSize, (uint)propertyType);
        }

        /// <summary>
        /// Decodes a UTF-16LE registry property as trimmed text or a comma-separated list.
        /// </summary>
        /// <param name="buffer">The buffer containing the UTF-16LE property data.</param>
        /// <param name="size">The number of property bytes in the buffer.</param>
        /// <param name="propertyType">The Windows registry type of the property.</param>
        /// <returns>The trimmed text or the nonempty list entries joined in registry order.</returns>
        internal static string DecodeRegistryPropertyString(byte[] buffer, int size, uint propertyType)
        {
            var value = Encoding.Unicode.GetString(buffer, 0, size);

            if (propertyType == AdvApi32.RegMultiSz)
            {
                // Split the NUL-delimited entries and join the populated entries in their original order.
                return string.Join(", ", value.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries));
            }

            return StringUtilities.TrimNullPadding(value);
        }

        /// <summary>
        /// Retrieves parent display name.
        /// </summary>
        /// <param name="parentDevInst">The parent dev inst used by the operation.</param>
        /// <returns>The requested parent display name.</returns>
        internal static string GetParentDisplayName(uint parentDevInst)
        {
            var display = GetRawDevNodeRegistryPropertyString(parentDevInst, CmDeviceRegistryPropertyRaw.FriendlyName);

            if (!string.IsNullOrWhiteSpace(display))
            {
                return StringUtilities.TrimNullPadding(display);
            }

            display = GetRawDevNodeRegistryPropertyString(parentDevInst, CmDeviceRegistryPropertyRaw.DeviceDescription);

            if (!string.IsNullOrWhiteSpace(display))
            {
                return StringUtilities.TrimNullPadding(display);
            }

            display = GetRawDevNodeRegistryPropertyString(parentDevInst, CmDeviceRegistryPropertyRaw.Driver);

            if (!string.IsNullOrWhiteSpace(display))
            {
                return StringUtilities.TrimNullPadding(display);
            }

            return string.Empty;
        }

        /// <summary>
        /// Builds controller identifier.
        /// </summary>
        /// <param name="diskDevInst">The disk dev inst used by the operation.</param>
        /// <param name="controllerService">The controller service used by the operation.</param>
        /// <returns>The constructed controller identifier value.</returns>
        internal static string BuildControllerIdentifier(uint diskDevInst, string controllerService)
        {
            var physicalDeviceObjectName = GetRawDevNodeRegistryPropertyString(diskDevInst, CmDeviceRegistryPropertyRaw.PhysicalDeviceObjectName);

            if (string.IsNullOrWhiteSpace(physicalDeviceObjectName))
            {
                return string.Empty;
            }

            if (!physicalDeviceObjectName.StartsWith("\\Device\\0000", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            var left = string.IsNullOrWhiteSpace(controllerService)
                ? StorageTextConstants.GenericControllerIdentifierPrefix
                : controllerService.Substring(0, Math.Min(3, controllerService.Length)).ToUpperInvariant();

            var right = physicalDeviceObjectName.Length >= 16
                ? physicalDeviceObjectName.Substring(12, Math.Min(4, physicalDeviceObjectName.Length - 12)).ToUpperInvariant()
                : string.Empty;

            return left + StorageTextConstants.ControllerIdentifierSeparator + right;
        }

        #endregion

        #region Private

        /// <summary>
        /// Records USB and Intel RAID ancestry from the Windows device tree.
        /// </summary>
        /// <param name="diskDeviceInstance">The disk's Windows device-tree node.</param>
        /// <param name="disk">The disk node that receives the topology flags.</param>
        private static void ReadStorageAncestry(uint diskDeviceInstance, PnpDiskNode disk)
        {
            var currentDeviceInstance = diskDeviceInstance;

            // Inspect the service and instance ID at each level to resolve storage behind an intermediate SCSI node.
            for (int depth = 0; depth < MaximumStorageAncestorDepth; ++depth)
            {
                var service = GetDevNodeRegistryPropertyString(currentDeviceInstance, CfgMgr32.CrpService);

                if (UsbStorageDeviceIdentifier.IsUsbService(service)
                 || UsbStorageDeviceIdentifier.IsUsbInstanceID(GetDeviceID(currentDeviceInstance)))
                {
                    disk.IsUsbConnected       = true;
                    disk.HasIntelRaidAncestor = false;

                    return;
                }

                if (depth > 0 && ControllerServiceProbeRules.IsIntelRaidService(service))
                {
                    disk.HasIntelRaidAncestor = true;
                }

                if (CfgMgr32.CM_Get_Parent(out var parentDeviceInstance, currentDeviceInstance, 0) != 0)
                {
                    break;
                }

                currentDeviceInstance = parentDeviceInstance;
            }
        }

        /// <summary>
        /// Reads interface from the underlying device or platform.
        /// </summary>
        /// <param name="infoSet">The info set used by the operation.</param>
        /// <param name="interfaceData">The interface data used by the operation.</param>
        /// <returns>The interface value read from the underlying device or platform.</returns>
        /// <exception cref="Win32Exception">Thrown when the operation cannot be completed.</exception>
        private static PnpDiskNode ReadInterface(IntPtr infoSet, ref DeviceInterfaceData interfaceData)
        {
            // Ask SetupAPI for the variable-size interface detail before allocating the path buffer.
            SetupApi.SetupDiGetDeviceInterfaceDetail(
                infoSet,
                ref interfaceData,
                IntPtr.Zero,
                0,
                out var requiredSize,
                IntPtr.Zero);

            var detailBuffer = Marshal.AllocHGlobal((int)requiredSize);

            try
            {
                Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);

                var deviceInfoData = new DeviceInfoData();

                deviceInfoData.Size = Marshal.SizeOf<DeviceInfoData>();

                if (!SetupApi.SetupDiGetDeviceInterfaceDetail(
                    infoSet,
                    ref interfaceData,
                    detailBuffer,
                    requiredSize,
                    out requiredSize,
                    ref deviceInfoData))
                {
                    throw new Win32Exception(
                        Marshal.GetLastWin32Error(),
                        $"{nameof(SetupApi.SetupDiGetDeviceInterfaceDetail)} failed.");
                }

                var node = new PnpDiskNode();

                node.DevicePath        = Marshal.PtrToStringUni(new IntPtr(detailBuffer.ToInt64() + 4)) ?? string.Empty;
                node.DeviceInstanceID  = GetSetupDiInstanceID(infoSet, ref deviceInfoData);
                node.DeviceDescription = GetSetupDiPropertyString(infoSet, ref deviceInfoData, SetupApi.SpdrpDeviceDescription);
                node.FriendlyName      = GetSetupDiPropertyString(infoSet, ref deviceInfoData, SetupApi.SpdrpFriendlyName);
                node.HardwareID        = GetSetupDiPropertyString(infoSet, ref deviceInfoData, SetupApi.SpdrpHardwareId);

                if (CfgMgr32.CM_Get_Parent(out var parentDevInst, deviceInfoData.DeviceInstance, 0) == 0)
                {
                    node.ParentInstanceID     = GetDeviceID(parentDevInst);
                    node.ParentHardwareID     = GetDevNodeRegistryPropertyString(parentDevInst, CfgMgr32.CrpHardwareId);
                    node.ParentClass          = GetDevNodeRegistryPropertyString(parentDevInst, CfgMgr32.CrpClass);
                    node.ParentService        = GetDevNodeRegistryPropertyString(parentDevInst, CfgMgr32.CrpService);
                    node.ParentDisplayName    = GetParentDisplayName(parentDevInst);
                    node.ControllerIdentifier = BuildControllerIdentifier(deviceInfoData.DeviceInstance, node.ParentService);
                }
                else
                {
                    node.ControllerIdentifier = BuildControllerIdentifier(deviceInfoData.DeviceInstance, string.Empty);
                }

                ReadStorageAncestry(deviceInfoData.DeviceInstance, node);

                return node;
            }
            finally
            {
                Marshal.FreeHGlobal(detailBuffer);
            }
        }

        #endregion
    }
}
