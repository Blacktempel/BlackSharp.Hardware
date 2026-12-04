// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage SCSI sat probe.
    /// </summary>
    [TestClass]
    public sealed class StorageScsiSatProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that sat identify builds and executes every vendor flavor.
        /// </summary>
        [TestMethod]
        public void SatIdentifyBuildsAndExecutesEveryVendorFlavor()
        {
            // Act and assert
            foreach (var mapping in GetVendorOpcodes())
            {
                byte observedOpcode = 0;
                byte observedTarget = 0;
                var io              = new StorageProbeTestIoControl();

                io.ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet =
                        MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    observedOpcode = packet.Spt.Cdb[0];
                    observedTarget = FindAtaTarget(packet.Spt.Cdb);

                    var identify = StorageTestData.CreateAtaIdentify("SAT-SN", "S1", "SAT MODEL " + mapping.Key.ToString("X4"));

                    Buffer.BlockCopy(identify, 0, packet.DataBuf, 0, identify.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                };

                var device = CreateDevice(mapping.Key);

                using var handle = new SafeFileHandle(new IntPtr(1), false);

                Assert.IsTrue(
                    ScsiSatProbe.TryPopulateIdentifyDataFromHandle(device, io, handle),
                    mapping.Key.ToString("X4"));

                Assert.AreEqual(mapping.Value, observedOpcode, mapping.Key.ToString("X4"));
                Assert.AreEqual((byte)0xA0   , observedTarget, mapping.Key.ToString("X4"));

                StringAssert.StartsWith(device.ProductName, "SAT MODEL");

                Assert.AreEqual("SAT-SN", device.SerialNumber);
            }
        }

        /// <summary>
        /// Verifies that sat SMART read builds every flavor and caches successful coordinates.
        /// </summary>
        [TestMethod]
        public void SatSmartReadBuildsEveryFlavorAndCachesSuccessfulCoordinates()
        {
            // Act and assert
            foreach (var mapping in GetVendorOpcodes())
            {
                int call            = 0;
                var observedOpcodes = new List<byte>();
                var io              = new StorageProbeTestIoControl();

                io.ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    call++;
                    var packet =
                        MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    observedOpcodes.Add(packet.Spt.Cdb[0]);

                    var page = call == 1
                        ? StorageTestData.CreateSmartDataPage(0xC2, 41)
                        : StorageTestData.CreateThresholdPage(0xC2, 50);

                    Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                };

                var device = CreateDevice(mapping.Key);

                using var handle = new SafeFileHandle(new IntPtr(1), false);

                Assert.IsTrue(ScsiSatProbe.TryPopulateSmartDataFromHandle(device, io, handle), mapping.Key.ToString("X4"));

                Assert.AreEqual(2, call);

                Assert.IsTrue(observedOpcodes.All(value => value == mapping.Value));

                Assert.AreEqual((byte)0xA0, device.ProbePlan.SatSmartTarget);

                Assert.IsTrue(device.ProbePlan.SatSmartFlavor.HasValue);

                Assert.AreEqual((ulong)41, device.SmartAttributes.Single().RawValue      );
                Assert.AreEqual((byte)50 , device.SmartAttributes.Single().ThresholdValue);
            }
        }

        /// <summary>
        /// Verifies that sat SMART enable builds every flavor before retrying reads.
        /// </summary>
        [TestMethod]
        public void SatSmartEnableBuildsEveryFlavorBeforeRetryingReads()
        {
            // Act and assert
            foreach (var mapping in GetVendorOpcodes())
            {
                bool enabled      = false;
                int failedReads   = 0;
                byte enableOpcode = 0;
                var io            = new StorageProbeTestIoControl();

                io.ScsiPassThroughHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var packet =
                        MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

                    if (packet.Spt.DataTransferLength == 0)
                    {
                        enableOpcode  = packet.Spt.Cdb[0];
                        enabled       = true;
                        bytesReturned = response.Length;

                        return true;
                    }

                    if (!enabled)
                    {
                        failedReads++;
                        bytesReturned = 0;

                        return false;
                    }

                    var page = packet.Spt.DataIn == 1 && io.ScsiPassThroughCallCount % 2 == 0
                        ? StorageTestData.CreateSmartDataPage(0x05, 4)
                        : StorageTestData.CreateThresholdPage(0x05, 10);

                    if (io.ScsiPassThroughCallCount == failedReads + 2)
                    {
                        page = StorageTestData.CreateSmartDataPage(0x05, 4);
                    }
                    else if (io.ScsiPassThroughCallCount == failedReads + 3)
                    {
                        page = StorageTestData.CreateThresholdPage(0x05, 10);
                    }

                    Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);

                    bytesReturned = StorageTestData.CopyStructure(packet, response);

                    return true;
                };

                var device = CreateDevice(mapping.Key);

                using var handle = new SafeFileHandle(new IntPtr(1), false);

                Assert.IsTrue(ScsiSatProbe.TryPopulateSmartDataFromHandle(device, io, handle), mapping.Key.ToString("X4"));
                Assert.IsTrue(enabled);

                Assert.AreEqual(4, failedReads);
                Assert.AreEqual(mapping.Value, enableOpcode, mapping.Key.ToString("X4"));
                Assert.AreEqual((ulong)4, device.SmartAttributes.Single().RawValue      );
                Assert.AreEqual((byte)10, device.SmartAttributes.Single().ThresholdValue);
            }
        }

        /// <summary>
        /// Verifies that SAT SMART refresh reuses the cached protocol flavor and target.
        /// </summary>
        [TestMethod]
        public void SatSmartRefreshReusesCachedFlavorAndTargetWithoutThresholdRead()
        {
            // Arrange
            int call = 0;
            var io   = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                call++;
                var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                byte[] page;

                if (call == 1)
                {
                    page = StorageTestData.CreateSmartDataPage(0x09, 1);
                }
                else if (call == 2)
                {
                    page = StorageTestData.CreateThresholdPage(0x09, 2);
                }
                else
                {
                    page = StorageTestData.CreateSmartDataPage(0x09, 999);
                }

                Buffer.BlockCopy(page, 0, packet.DataBuf, 0, page.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice(VendorIDConstants.JMicron);

            // Assert
            Assert.IsTrue(ScsiSatProbe.TryPopulateSmartData(device, io));
            Assert.IsTrue(ScsiSatProbe.TryRefreshSmartData(device, io));

            Assert.AreEqual(3         , call                                          );
            Assert.AreEqual((ulong)999, device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)2   , device.SmartAttributes.Single().ThresholdValue);
        }

        /// <summary>
        /// Verifies that sat identify falls back across target and generic flavor.
        /// </summary>
        [TestMethod]
        public void SatIdentifyFallsBackAcrossTargetAndGenericFlavor()
        {
            // Arrange
            int call = 0;
            var io   = new StorageProbeTestIoControl();

            io.ScsiPassThroughHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                call++;
                if (call < 4)
                {
                    bytesReturned = 0;

                    return false;
                }

                var packet =
                    MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
                var identify = StorageTestData.CreateAtaIdentify("FALLBACK", "F1", "FALLBACK MODEL");

                Buffer.BlockCopy(identify, 0, packet.DataBuf, 0, identify.Length);

                bytesReturned = StorageTestData.CopyStructure(packet, response);

                return true;
            };

            // Act
            var device = CreateDevice(VendorIDConstants.Cypress);

            // Assert
            Assert.IsTrue(ScsiSatProbe.TryPopulateIdentifyData(device, io));

            Assert.AreEqual(4               , call                  );
            Assert.AreEqual(4               , io.OpenDeviceCallCount);
            Assert.AreEqual("FALLBACK MODEL", device.ProductName    );
        }

        /// <summary>
        /// Verifies that sat probe rejects invalid input open failures zero data and invalid handles.
        /// </summary>
        [TestMethod]
        public void SatProbeRejectsInvalidInputOpenFailuresZeroDataAndInvalidHandles()
        {
            // Act
            var device     = CreateDevice(0);
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Assert
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(null, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(device, null));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(new StorageDevice(), failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(device, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(null, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(device, null));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(new StorageDevice(), failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartData(device, failedOpen));
            Assert.IsFalse(ScsiSatProbe.TryRefreshSmartData(device, failedOpen));

            var zeroIo = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = CopyUnchangedAndSucceed,
            };

            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyData(device, zeroIo));

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyDataFromHandle(device, zeroIo, invalid));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartDataFromHandle(device, zeroIo, invalid));
            Assert.IsFalse(ScsiSatProbe.TryPopulateIdentifyDataFromHandle(null, zeroIo, invalid));
            Assert.IsFalse(ScsiSatProbe.TryPopulateSmartDataFromHandle(null, zeroIo, invalid));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that get vendor opcodes.
        /// </summary>
        /// <returns>The requested vendor opcodes.</returns>
        private static Dictionary<ushort, byte> GetVendorOpcodes()
        {
            return new Dictionary<ushort, byte>
            {
                [0]                          = 0xA1,
                [VendorIDConstants.Asmedia]  = 0xA1,
                [VendorIDConstants.Realtek]  = 0xA1,
                [VendorIDConstants.Sunplus]  = 0xF8,
                [VendorIDConstants.IoData]   = 0xE3,
                [VendorIDConstants.Logitec]  = 0xE0,
                [VendorIDConstants.Prolific] = 0xD8,
                [VendorIDConstants.JMicron]  = 0xDF,
                [VendorIDConstants.Cypress]  = 0x24,
            };
        }

        /// <summary>
        /// Verifies that create device.
        /// </summary>
        /// <param name="vendorID">The vendor ID used by the operation.</param>
        /// <returns>A new device instance.</returns>
        private static StorageDevice CreateDevice(ushort vendorID)
        {
            var device = new StorageDevice
            {
                DevicePath = @"\\.\PhysicalDrive3",
            };

            device.Controller.VendorID = vendorID;

            return device;
        }

        /// <summary>
        /// Verifies that find ATA target.
        /// </summary>
        /// <param name="cdb">The cdb used by the operation.</param>
        /// <returns>The first ATA target byte found, or zero if neither target appears.</returns>
        private static byte FindAtaTarget(byte[] cdb)
        {
            for (int index = 0; index < cdb.Length; index++)
            {
                if (cdb[index] == 0xA0 || cdb[index] == 0xB0)
                {
                    return cdb[index];
                }
            }

            return 0;
        }

        /// <summary>
        /// Verifies that copy unchanged and succeed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool CopyUnchangedAndSucceed(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            bytesReturned = response.Length;

            return true;
        }

        #endregion
    }
}
