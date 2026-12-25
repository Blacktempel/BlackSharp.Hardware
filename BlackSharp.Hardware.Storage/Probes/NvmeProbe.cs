// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Utilities;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers NVMe entries exposed by the system.
    /// </summary>
    public static class NvmeProbe
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of NVMe buffer length.
        /// </summary>
        private const int NvmeBufferLength = 4096;

        /// <summary>
        /// Defines the fixed storage adapter protocol specific property value used by this component.
        /// </summary>
        private const uint StorageAdapterProtocolSpecificProperty = 49;

        /// <summary>
        /// Defines the fixed storage device protocol specific property value used by this component.
        /// </summary>
        private const uint StorageDeviceProtocolSpecificProperty = 50;

        /// <summary>
        /// Defines the fixed property standard query value used by this component.
        /// </summary>
        private const uint PropertyStandardQuery = 0;

        /// <summary>
        /// Defines the fixed protocol type NVMe value used by this component.
        /// </summary>
        private const uint ProtocolTypeNvme = 3;

        /// <summary>
        /// Defines the fixed NVMe data type identify value used by this component.
        /// </summary>
        private const uint NvmeDataTypeIdentify = 1;

        /// <summary>
        /// Defines the fixed NVMe data type log page value used by this component.
        /// </summary>
        private const uint NvmeDataTypeLogPage = 2;

        /// <summary>
        /// Defines the fixed NVMe identify controller cns value used by this component.
        /// </summary>
        private const uint NvmeIdentifyControllerCns = 1;

        /// <summary>
        /// Defines the fixed NVMe identify namespace cns value used by this component.
        /// </summary>
        private const uint NvmeIdentifyNamespaceCns = 0;

        /// <summary>
        /// Defines the fixed NVMe namespace ID zero value used by this component.
        /// </summary>
        private const uint NvmeNamespaceIDZero = 0;

        /// <summary>
        /// Defines the fixed NVMe namespace ID one value used by this component.
        /// </summary>
        private const uint NvmeNamespaceIDOne = 1;

        /// <summary>
        /// Defines the fixed NVMe namespace ID all value used by this component.
        /// </summary>
        private const uint NvmeNamespaceIDAll = 0xFFFFFFFF;

        /// <summary>
        /// Defines the fixed NVMe log page SMART health information value used by this component.
        /// </summary>
        private const uint NvmeLogPageSmartHealthInformation = 2;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate standard NVMe data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateStandardNvmeData(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath)
             || device.ProbePlan?.IsDeferred(StorageProbeOperation.StandardNvme) == true)
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);

            var handle = OpenNvmeDevice(device, ioControl);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                var allowDeviceQuery = AllowsDeviceProtocolQuery(device, ioControl);

                var identifyControllerOk =
                    TryStorageQueryNvmeIdentifyController(ioControl, handle, allowDeviceQuery, out var identifyControllerData);

                bool identifyNamespaceOk =
                    TryStorageQueryNvmeIdentifyNamespace(ioControl, handle, allowDeviceQuery, NvmeNamespaceIDOne, out var identifyNamespaceData)
                 || TryStorageQueryNvmeIdentifyNamespace(ioControl, handle, allowDeviceQuery, NvmeNamespaceIDAll, out identifyNamespaceData)

                    // mtinvme.sys accepts namespace 0 only for the identify-namespace fallback.
                 || TryStorageQueryNvmeIdentifyNamespace(ioControl, handle, allowDeviceQuery, NvmeNamespaceIDZero, out identifyNamespaceData);

                var smartOk = TryStorageQueryNvmeSmartLog(device, ioControl, handle, allowDeviceQuery, out var smartLogData);

                if (identifyControllerOk)
                {
                    device.Nvme.IdentifyControllerData = identifyControllerData;

                    NvmeProbeUtil.ApplyIdentifyControllerStrings(device, identifyControllerData);

                    device.BusType       = StorageBusType.Nvme;
                    device.TransportKind = StorageTransportKind.Nvme;
                }

                if (identifyNamespaceOk)
                {
                    device.Nvme.IdentifyNamespaceData = identifyNamespaceData;

                    NvmeNamespaceParser.ApplyNamespaceData(device, identifyNamespaceData);

                    if (device.BusType == StorageBusType.Unknown)
                    {
                        device.BusType = StorageBusType.Nvme;
                    }

                    if (device.TransportKind == StorageTransportKind.Unknown)
                    {
                        device.TransportKind = StorageTransportKind.Nvme;
                    }
                }

                if (smartOk)
                {
                    device.Nvme.SmartLogData = smartLogData;

                    NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                    device.SupportsSmart = true;
                    device.BusType       = StorageBusType.Nvme;
                    device.TransportKind = StorageTransportKind.Nvme;
                }

                return identifyControllerOk || identifyNamespaceOk || smartOk;
            }
        }

        /// <summary>
        /// Attempts to refresh standard NVMe SMART log.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRefreshStandardNvmeSmartLog(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);

            var handle = OpenNvmeDevice(device, ioControl);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                if (!TryStorageQueryNvmeSmartLog(device, ioControl, handle, AllowsDeviceProtocolQuery(device, ioControl), out var smartLogData))
                {
                    return false;
                }

                device.Nvme.SmartLogData = smartLogData;

                NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                device.SupportsSmart = true;
                device.BusType       = StorageBusType.Nvme;
                device.TransportKind = StorageTransportKind.Nvme;

                return true;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks whether to include the device protocol property in the NVMe query sequence.
        /// </summary>
        /// <param name="device">The storage device being queried.</param>
        /// <param name="ioControl">The backend that submits the query.</param>
        /// <returns>Whether the sequence includes the device protocol property.</returns>
        private static bool AllowsDeviceProtocolQuery(StorageDevice device, IStorageIoControl ioControl)
        {
            if (ioControl is LinuxStorageIoControl || ControllerServiceProbeRules.AllowsNvmeDeviceProtocolQuery(device))
            {
                return true;
            }

            ProbeTraceRecorder.Add(device, "NVMe path: device protocol property skipped for Intel RST/VROC.");

            return false;
        }

        /// <summary>
        /// Opens NVMe device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns>The value produced by open NVMe device.</returns>
        private static SafeFileHandle OpenNvmeDevice(StorageDevice device, IStorageIoControl ioControl)
        {
            var path = OS.IsLinux() ? LinuxStorageIoControl.GetNvmeControllerDevicePath(device.DevicePath) : device.DevicePath;

            return ioControl.OpenDevice(
                path,
                DesiredAccess.GenericRead,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);
        }

        /// <summary>
        /// Attempts to storage query NVMe identify controller.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="allowDeviceQuery">Whether to include the device protocol property.</param>
        /// <param name="controllerData">When this method returns, contains the controller data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryStorageQueryNvmeIdentifyController(IStorageIoControl ioControl, SafeFileHandle handle, bool allowDeviceQuery, out byte[] controllerData)
        {
            return TryStorageQueryNvmeData(
                ioControl,
                handle,
                allowDeviceQuery,
                NvmeDataTypeIdentify,
                NvmeIdentifyControllerCns,
                0,
                out controllerData);
        }

        /// <summary>
        /// Attempts to storage query NVMe identify namespace.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="allowDeviceQuery">Whether to include the device protocol property.</param>
        /// <param name="namespaceID">The namespace ID used by the operation.</param>
        /// <param name="namespaceData">When this method returns, contains the namespace data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryStorageQueryNvmeIdentifyNamespace(IStorageIoControl ioControl, SafeFileHandle handle, bool allowDeviceQuery, uint namespaceID, out byte[] namespaceData)
        {
            return TryStorageQueryNvmeData(
                ioControl,
                handle,
                allowDeviceQuery,
                NvmeDataTypeIdentify,
                NvmeIdentifyNamespaceCns,
                namespaceID,
                out namespaceData);
        }

        /// <summary>
        /// Queries the SMART log with the supported request selectors.
        /// </summary>
        /// <param name="device">The disk being queried.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="allowDeviceQuery">Whether to include the device protocol property.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryStorageQueryNvmeSmartLog(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, bool allowDeviceQuery, out byte[] smartLogData)
        {
            var canDeferError = allowDeviceQuery
                             && ioControl is not LinuxStorageIoControl
                             && device.ProbeStrategy == ProbeStrategy.PciNvmeProbe
                             && !UsbStorageDeviceIdentifier.IsUsbDevice(device);

            using var deferredError = canDeferError
                ? StorageProbeIoScope.DeferError(ioControl, WindowsStorageIoControl.ErrorIoDevice)
                : null;

            // Windows passes ProtocolDataRequestSubValue as the log page offset for a Get Log Page
            // query, not as a namespace ID: it is the low 32 bits of the offset. The SMART/health
            // log starts at offset 0, and the offset has to be DWORD-aligned, so 0xFFFFFFFF and 1
            // are rejected and the driver reports a controller error for each one (solidnvm Event
            // ID 11, #2). Linux uses the sub-value as a namespace ID, so it keeps the fallback.
            var ok = ioControl is LinuxStorageIoControl
                ? TryStorageQueryNvmeData(ioControl, handle, allowDeviceQuery, NvmeDataTypeLogPage, NvmeLogPageSmartHealthInformation, NvmeNamespaceIDAll , out smartLogData)
               || TryStorageQueryNvmeData(ioControl, handle, allowDeviceQuery, NvmeDataTypeLogPage, NvmeLogPageSmartHealthInformation, NvmeNamespaceIDOne , out smartLogData)
               || TryStorageQueryNvmeData(ioControl, handle, allowDeviceQuery, NvmeDataTypeLogPage, NvmeLogPageSmartHealthInformation, NvmeNamespaceIDZero, out smartLogData)
                : TryStorageQueryNvmeData(ioControl, handle, allowDeviceQuery, NvmeDataTypeLogPage, NvmeLogPageSmartHealthInformation, NvmeNamespaceIDZero, out smartLogData);

            if (ok)
            {
                deferredError?.ResolveDeferredError();
            }

            return ok;
        }

        /// <summary>
        /// Queries NVMe data using the storage property query interface.
        /// </summary>
        /// <param name="ioControl">The backend that submits the query.</param>
        /// <param name="handle">The native storage handle.</param>
        /// <param name="allowDeviceQuery">Whether to include the device protocol property.</param>
        /// <param name="dataType">The NVMe protocol data type.</param>
        /// <param name="requestValue">The Identify selector or SMART log page ID.</param>
        /// <param name="requestSubValue">The NVMe namespace ID.</param>
        /// <param name="data">Receives the returned NVMe payload on success.</param>
        /// <returns>Whether either query returned payload data.</returns>
        private static bool TryStorageQueryNvmeData(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            bool allowDeviceQuery,
            uint dataType,
            uint requestValue,
            uint requestSubValue,
            out byte[] data)
        {
            data = null;

            if (StorageProbeIoScope.ShouldStop(ioControl))
            {
                return false;
            }

            if (TrySendNvmeProtocolQuery(ioControl, handle, StorageAdapterProtocolSpecificProperty, dataType, requestValue, requestSubValue, out data))
            {
                return true;
            }

            return allowDeviceQuery
                && !StorageProbeIoScope.ShouldStop(ioControl)
                && TrySendNvmeProtocolQuery(ioControl, handle, StorageDeviceProtocolSpecificProperty, dataType, requestValue, requestSubValue, out data);
        }

        /// <summary>
        /// Sends a storage property query for NVMe data.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="propertyID">The property identifier.</param>
        /// <param name="dataType">The data type used by the operation.</param>
        /// <param name="requestValue">The request value used by the operation.</param>
        /// <param name="requestSubValue">The request sub value used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TrySendNvmeProtocolQuery(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            uint propertyID,
            uint dataType,
            uint requestValue,
            uint requestSubValue,
            out byte[] data)
        {
            var query = NVME_STORAGE_QUERY_WITH_BUFFER.CreateDefault();

            query.Query.PropertyID                             = (int)propertyID;
            query.Query.QueryType                              = (int)PropertyStandardQuery;
            query.ProtocolSpecific.ProtocolType                = ProtocolTypeNvme;
            query.ProtocolSpecific.DataType                    = dataType;
            query.ProtocolSpecific.ProtocolDataRequestValue    = requestValue;
            query.ProtocolSpecific.ProtocolDataRequestSubValue = requestSubValue;
            query.ProtocolSpecific.ProtocolDataOffset          = (uint)Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();
            query.ProtocolSpecific.ProtocolDataLength          = NvmeBufferLength;

            return ExecuteNvmeStorageQuery(ioControl, handle, query, out data);
        }

        /// <summary>
        /// Executes NVMe storage query.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="query">The query used by the operation.</param>
        /// <param name="protocolData">When this method returns, contains the protocol data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ExecuteNvmeStorageQuery(IStorageIoControl ioControl, SafeFileHandle handle, NVME_STORAGE_QUERY_WITH_BUFFER query, out byte[] protocolData)
        {
            protocolData = null;

            var queryHeaderSize = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var protocolSize    = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();

            int totalSize = queryHeaderSize + protocolSize + query.Buffer.Length;
            var buffer    = new byte[totalSize];

            var queryBytes    = MarshalExtensions.GetBytes(query.Query);
            var protocolBytes = MarshalExtensions.GetBytes(query.ProtocolSpecific);

            Buffer.BlockCopy(queryBytes   , 0, buffer, 0                             , queryBytes.Length   );
            Buffer.BlockCopy(protocolBytes, 0, buffer, queryHeaderSize               , protocolBytes.Length);
            Buffer.BlockCopy(query.Buffer , 0, buffer, queryHeaderSize + protocolSize, query.Buffer.Length );

            if (!ioControl.SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_QUERY_PROPERTY, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < queryHeaderSize + protocolSize || bytesReturned > buffer.Length)
            {
                return false;
            }

            var responseProtocolBytes = new byte[protocolSize];

            Buffer.BlockCopy(buffer, queryHeaderSize, responseProtocolBytes, 0, protocolSize);

            var response = MarshalExtensions.FromBytes<STORAGE_PROTOCOL_SPECIFIC_DATA>(responseProtocolBytes);

            if (response.ProtocolType != query.ProtocolSpecific.ProtocolType
             || response.DataType     != query.ProtocolSpecific.DataType)
            {
                return false;
            }

            var dataOffset     = response.ProtocolDataOffset;
            var dataLength     = response.ProtocolDataLength;
            var availableBytes = (uint)(bytesReturned - queryHeaderSize);

            // The payload offset is relative to the protocol structure.
            if (dataOffset < (uint)protocolSize || dataOffset > availableBytes || dataLength > availableBytes - dataOffset
             || dataLength < GetMinimumPayloadLength(query.ProtocolSpecific))
            {
                return false;
            }

            int payloadOffset = queryHeaderSize + (int)dataOffset;

            protocolData = new byte[dataLength];

            Buffer.BlockCopy(buffer, payloadOffset, protocolData, 0, (int)dataLength);

            return NvmeProbeUtil.HasAnyNonZeroByte(protocolData);
        }

        /// <summary>
        /// Returns the minimum number of payload bytes used by the parser for the requested page.
        /// </summary>
        /// <param name="query">The protocol fields of the Identify or SMART request.</param>
        /// <returns>The minimum payload length in bytes.</returns>
        private static int GetMinimumPayloadLength(STORAGE_PROTOCOL_SPECIFIC_DATA query)
        {
            if (query.DataType == NvmeDataTypeLogPage)
            {
                return NvmeSmartLogParser.MinimumDataLength;
            }

            return query.ProtocolDataRequestValue == NvmeIdentifyControllerCns
                 ? NvmeProbeUtil.MinimumIdentifyControllerLength
                 : NvmeNamespaceParser.MinimumDataLength;
        }

        #endregion
    }
}
