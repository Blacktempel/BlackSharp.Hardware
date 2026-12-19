// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies validation of the payload returned by standard NVMe queries.
    /// </summary>
    [TestClass]
    public sealed class StorageNvmeResponseTests
    {
        #region Fields

        /// <summary>
        /// Identifies the NVMe protocol in a storage query.
        /// </summary>
        private const uint NvmeProtocol = 3;

        /// <summary>
        /// Identifies the Identify data type in a protocol query.
        /// </summary>
        private const uint IdentifyDataType = 1;

        /// <summary>
        /// Identifies the log page data type in a protocol query.
        /// </summary>
        private const uint LogPageDataType = 2;

        /// <summary>
        /// Selects the Identify Controller page.
        /// </summary>
        private const uint IdentifyController = 1;

        /// <summary>
        /// Selects the Identify Namespace page.
        /// </summary>
        private const uint IdentifyNamespace = 0;

        #endregion

        #region Public

        /// <summary>
        /// Verifies that an undersized health log does not replace the current SMART data.
        /// </summary>
        /// <param name="refresh">Whether to run a SMART refresh.</param>
        /// <param name="length">The declared and returned payload length in bytes.</param>
        [TestMethod]
        [DataRow(false, 1)]
        [DataRow(false, 191)]
        [DataRow(true, 1)]
        [DataRow(true, 191)]
        public void StandardProbeRejectsUndersizedSmartPage(bool refresh, int length)
        {
            // Arrange
            var device        = new StorageDevice { DevicePath = "synthetic-nvme" };
            var previousLog   = StorageTestData.CreateNvmeSmartLog();
            var shortLog      = new byte[length];
            var io            = new StorageProbeTestIoControl();
            var oldAttributes = device.SmartAttributes;

            shortLog[0]              = 1;
            device.Nvme.SmartLogData = previousLog;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                var protocol = ReadProtocol(request);

                if (protocol.DataType != LogPageDataType)
                {
                    returned = 0;
                    return false;
                }

                returned = WriteReply(response, protocol, shortLog);
                return true;
            };

            // Act
            var probeSucceeded = refresh
                ? NvmeProbe.TryRefreshStandardNvmeSmartLog(device, io)
                : NvmeProbe.TryPopulateStandardNvmeData(device, io);

            // Assert
            Assert.IsFalse(probeSucceeded);
            Assert.IsFalse(device.SupportsSmart);

            Assert.AreSame(previousLog, device.Nvme.SmartLogData);
            Assert.AreSame(oldAttributes, device.SmartAttributes);
        }

        /// <summary>
        /// Verifies that an undersized Identify page does not replace previously read data.
        /// </summary>
        /// <param name="selector">The requested Identify selector.</param>
        /// <param name="length">The declared and returned payload length in bytes.</param>
        [TestMethod]
        [DataRow(IdentifyController, 71)]
        [DataRow(IdentifyNamespace, 127)]
        public void StandardProbeRejectsUndersizedIdentifyPage(uint selector, int length)
        {
            // Arrange
            var device       = new StorageDevice { DevicePath = "synthetic-nvme" };
            var previousPage = StorageTestData.CreateIdentifyController();
            var shortPage    = new byte[length];
            var io           = new StorageProbeTestIoControl();

            shortPage[0]                       = 1;
            device.Nvme.IdentifyControllerData = previousPage;
            device.Nvme.IdentifyNamespaceData  = previousPage;

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                var protocol = ReadProtocol(request);

                if (protocol.DataType != IdentifyDataType || protocol.ProtocolDataRequestValue != selector)
                {
                    returned = 0;
                    return false;
                }

                returned = WriteReply(response, protocol, shortPage);
                return true;
            };

            // Act
            var probeSucceeded = NvmeProbe.TryPopulateStandardNvmeData(device, io);

            // Assert
            Assert.IsFalse(probeSucceeded);

            Assert.AreSame(previousPage, device.Nvme.IdentifyControllerData);
            Assert.AreSame(previousPage, device.Nvme.IdentifyNamespaceData);
        }

        /// <summary>
        /// Verifies that the SMART refresh accepts a base log with the requested protocol and data type.
        /// </summary>
        /// <param name="responseProtocol">The returned protocol type.</param>
        /// <param name="responseDataType">The returned data type.</param>
        /// <param name="expectedSuccess">Whether the reply matches the query.</param>
        [TestMethod]
        [DataRow(NvmeProtocol, LogPageDataType, true)]
        [DataRow(2u, LogPageDataType, false)]
        [DataRow(NvmeProtocol, IdentifyDataType, false)]
        public void StandardSmartRefreshRequiresTheRequestedProtocolAndDataType(uint responseProtocol, uint responseDataType, bool expectedSuccess)
        {
            // Arrange
            var device     = new StorageDevice { DevicePath = "synthetic-nvme" };
            var minimumLog = new byte[192];

            var completeLog = StorageTestData.CreateNvmeSmartLog(percentageUsed: 44);
            var io          = new StorageProbeTestIoControl();

            Buffer.BlockCopy(completeLog, 0, minimumLog, 0, minimumLog.Length);

            io.RawIoControlHandler = (SafeFileHandle handle, byte[] request, byte[] response, out int returned) =>
            {
                var protocol = ReadProtocol(request);

                protocol.ProtocolType = responseProtocol;
                protocol.DataType     = responseDataType;
                returned              = WriteReply(response, protocol, minimumLog);

                return true;
            };

            // Act
            var probeSucceeded = NvmeProbe.TryRefreshStandardNvmeSmartLog(device, io);

            // Assert
            Assert.AreEqual(expectedSuccess, probeSucceeded);
            Assert.AreEqual(expectedSuccess, device.SupportsSmart);

            if (expectedSuccess)
            {
                Assert.AreEqual(56, device.Health);
                CollectionAssert.AreEqual(minimumLog, device.Nvme.SmartLogData);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the protocol header following the storage property query.
        /// </summary>
        /// <param name="request">The storage property query buffer.</param>
        /// <returns>The protocol header in the request.</returns>
        private static STORAGE_PROTOCOL_SPECIFIC_DATA ReadProtocol(byte[] request)
        {
            var querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();
            var header       = new byte[protocolSize];

            Buffer.BlockCopy(request, querySize, header, 0, protocolSize);

            return MarshalExtensions.FromBytes<STORAGE_PROTOCOL_SPECIFIC_DATA>(header);
        }

        /// <summary>
        /// Writes the protocol header and its payload to the response buffer.
        /// </summary>
        /// <param name="response">The response buffer.</param>
        /// <param name="protocol">The returned protocol header.</param>
        /// <param name="payload">The data represented by the header.</param>
        /// <returns>The number of bytes returned by the mock I/O operation.</returns>
        private static int WriteReply(byte[] response, STORAGE_PROTOCOL_SPECIFIC_DATA protocol, byte[] payload)
        {
            var querySize    = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var protocolSize = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();

            protocol.ProtocolDataOffset = (uint)protocolSize;
            protocol.ProtocolDataLength = (uint)payload.Length;

            var bytes         = MarshalExtensions.GetBytes(protocol);
            var payloadOffset = querySize + protocolSize;

            Buffer.BlockCopy(bytes  , 0, response, querySize    , bytes.Length  );
            Buffer.BlockCopy(payload, 0, response, payloadOffset, payload.Length);

            return payloadOffset + payload.Length;
        }

        #endregion
    }
}
