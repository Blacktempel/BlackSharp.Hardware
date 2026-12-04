// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage high point probe.
    /// </summary>
    [TestClass]
    public sealed class StorageHighPointProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that high point decoders controller mapping and identity rules are deterministic.
        /// </summary>
        [TestMethod]
        public void HighPointDecodersControllerMappingAndIdentityRulesAreDeterministic()
        {
            // Arrange
            var buffer = new byte[8];

            // Act
            buffer.WriteUInt32LittleEndian(2, 0x12345678U);

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0x78, 0x56, 0x34, 0x12, 0, 0 }, buffer);

            Assert.AreEqual(string.Empty, HighPointMiniportProbe.HighPointMiniportSession.DecodeSwappedWords(null));
            Assert.AreEqual(
                "ABCD",
                HighPointMiniportProbe.HighPointMiniportSession.DecodeSwappedWords(
                    new ushort[] { 0x4142, 0x4344 }));
            Assert.AreEqual(string.Empty, HighPointMiniportProbe.HighPointMiniportSession.DecodeAscii(null));
            Assert.AreEqual(
                "ABC",
                HighPointMiniportProbe.HighPointMiniportSession.DecodeAscii(Encoding.ASCII.GetBytes(" ABC\0ZZ")));
            Assert.AreEqual(string.Empty, HighPointMiniportProbe.HighPointMiniportSession.NormalizeIdentityString(null)     );
            Assert.AreEqual("ABCD"      , HighPointMiniportProbe.HighPointMiniportSession.NormalizeIdentityString(" AB CD "));

            Assert.IsFalse(HighPointMiniportProbe.HighPointMiniportSession.HasUsefulDeviceIdentity(new StorageDevice()));

            Assert.IsTrue(HighPointMiniportProbe.HighPointMiniportSession.HasUsefulDeviceIdentity(
                new StorageDevice { ProductName = "Disk" }));
            Assert.IsTrue(HighPointMiniportProbe.HighPointMiniportSession.HasUsefulDeviceIdentity(
                new StorageDevice { SerialNumber = "S" }));
            Assert.IsTrue(HighPointMiniportProbe.HighPointMiniportSession.HasUsefulDeviceIdentity(
                new StorageDevice { DiskSizeBytes = 1 }));

            var session = CreateSession(new StorageProbeTestIoControl());
            var device  = new StorageDevice();

            session.ApplyControllerInfo(
                device,
                Encoding.ASCII.GetBytes("RocketRAID\0"),
                Encoding.ASCII.GetBytes("HighPoint\0"),
                (byte)4);

            Assert.AreEqual("RocketRAID", device.Controller.Name);
            Assert.AreEqual("RocketRAID", device.Controller.Kind);
            Assert.AreEqual("HighPoint" , device.VendorName     );

            Assert.IsTrue(device.ProbeTrace.Single().Contains("buses=4", StringComparison.Ordinal));

            device.Controller.Kind = "Preserved";
            device.VendorName      = "Preserved Vendor";

            session.ApplyControllerInfo(
                device,
                Encoding.ASCII.GetBytes("Other\0"),
                Encoding.ASCII.GetBytes("Other Vendor\0"),
                (byte)1);

            Assert.AreEqual("Preserved"       , device.Controller.Kind);
            Assert.AreEqual("Preserved Vendor", device.VendorName     );
        }

        /// <summary>
        /// Verifies that high point snapshot factories and logical mapping populate device.
        /// </summary>
        [TestMethod]
        public void HighPointSnapshotFactoriesAndLogicalMappingPopulateDevice()
        {
            // Arrange
            var session  = CreateSession(new StorageProbeTestIoControl());
            var identify = CreateIdentifyData("MODEL", "SERIAL", "F1");

            var info = new HPT_DEVICE_INFO
            {
                ControllerID = 2,
                PathID       = 3,
                TargetID     = 4,
                IdentifyData = identify
            };

            // Act
            var snapshot =
                HighPointMiniportProbe.HighPointMiniportSession.CreateDeviceInfoSnapshot(7U, (byte)8, 4096UL, info);

            // Assert
            Assert.AreEqual(7U      , snapshot.DeviceID);
            Assert.AreEqual("MODEL" , snapshot.Model   );
            Assert.AreEqual("SERIAL", snapshot.Serial  );

            snapshot.HasLogicalAddress = true;
            snapshot.VBusID            = 5;
            snapshot.LogicalTargetID   = 6;

            var device = new StorageDevice { DisplayName = StorageTextConstants.UnknownDisk };

            session.ApplyLogicalDeviceInfo(device, snapshot);

            Assert.AreEqual("MODEL"                           , device.ProductName      );
            Assert.AreEqual("MODEL"                           , device.DisplayName      );
            Assert.AreEqual("SERIAL"                          , device.SerialNumber     );
            Assert.AreEqual("F1"                              , device.ProductRevision  );
            Assert.AreEqual(4096UL                            , device.DiskSizeBytes    );
            Assert.AreEqual(StorageTransportKind.Raid         , device.TransportKind    );
            Assert.AreEqual(StorageControllerFamily.RocketRaid, device.Controller.Family);
            Assert.AreEqual(StorageTextConstants.HighPoint    , device.Controller.Kind  );

            var infoV2 = new HPT_DEVICE_INFO_V2
            {
                ControllerID = 9,
                PathID       = 10,
                TargetID     = 11,
                IdentifyData = identify,
                ParentArrays = new uint[8]
            };

            var snapshotV2 =
                HighPointMiniportProbe.HighPointMiniportSession.CreateDeviceInfoSnapshot(12U, (byte)13, 8192UL, infoV2);

            Assert.AreEqual((byte)10, snapshotV2.PathID  );
            Assert.AreEqual(8192UL  , snapshotV2.Capacity);
        }

        /// <summary>
        /// Verifies that high point unavailable native session exercises all pass through failure routes.
        /// </summary>
        [TestMethod]
        public void HighPointUnavailableNativeSessionExercisesAllPassThroughFailureRoutes()
        {
            // Arrange
            var io = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Act
            var session = CreateSession(io);
            var device  = new StorageDevice();

            device.Scsi.PortNumber = 3;

            // Assert
            Assert.IsFalse(session.TryFindDeviceIDForStorageDevice(device, null, 0, out _));

            Assert.IsTrue(session.TryFindDeviceIDForStorageDevice(
                device,
                new uint[] { 44 },
                1,
                out var deviceID));

            Assert.AreEqual(44U, deviceID);

            Assert.IsFalse(session.TryGetDeviceInfoSnapshot(5U, out _));
            Assert.IsFalse(session.TryPopulateControllerInfo(device, 0));
            Assert.IsFalse(session.TryPopulateDeviceInfo(device, 5U));

            session.ProbePassThrough(device, new uint[] { 0, 5 }, 2);

            Assert.IsFalse(device.SupportsSmart);

            Assert.IsTrue(io.OpenDeviceCallCount > 1000);

            Assert.AreEqual(-1, session.DirectGetPhysicalDevices(null, 0)                      );
            Assert.AreEqual(-1, session.DirectScsiPassThrough(IntPtr.Zero, 0U, IntPtr.Zero, 0U));
            Assert.AreEqual(-1, session.DirectNvmePassThrough(IntPtr.Zero, 0U, IntPtr.Zero, 0U));
            Assert.AreEqual(-1, session.DirectIdePassThroughCore(IntPtr.Zero, false)           );

            session.Dispose();
        }

        /// <summary>
        /// Verifies that a wrapped HighPoint miniport session can discover controller and disk metadata.
        /// </summary>
        [TestMethod]
        public void HighPointWrappedMiniportSessionDiscoversControllerAndDiskMetadata()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                RawIoControlHandler = HandleHighPointMiniportCommand
            };

            var device = new StorageDevice
            {
                DevicePath = @"\\.\PhysicalDrive7"
            };

            // Act
            using var session = CreateSession(io);

            var success = session.TryPopulate(device);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual("RocketRAID Test"                 , device.Controller.Name  );
            Assert.AreEqual("HighPoint"                       , device.VendorName       );
            Assert.AreEqual("TEST DISK"                       , device.ProductName      );
            Assert.AreEqual("TEST-SERIAL"                     , device.SerialNumber     );
            Assert.AreEqual(4096UL                            , device.DiskSizeBytes    );
            Assert.AreEqual(StorageTransportKind.Raid         , device.TransportKind    );
            Assert.AreEqual(StorageControllerFamily.RocketRaid, device.Controller.Family);

            Assert.IsTrue(device.ProbeTrace.Count > 3);
        }

        /// <summary>
        /// Verifies that the RAID probe uses the serial number and capacity from a responding HighPoint miniport on Windows.
        /// Verifies that the probe attempts SCSI pass-through when the miniport is unavailable.
        /// </summary>
        /// <param name="miniportResponds">Whether the fake I/O backend responds to HighPoint commands.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void RaidDispatchUsesTheHighPointMiniportWhenAvailable(bool miniportResponds)
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                RawIoControlHandler = miniportResponds ? HandleHighPointMiniportCommand : null
            };

            var device = new StorageDevice
            {
                DevicePath    = "synthetic-raid-disk",
                ProbeStrategy = ProbeStrategy.RaidProbe
            };

            device.Controller.Family = StorageControllerFamily.RocketRaid;

            // Act
            StorageProbeDispatcher.Probe(device, io);

            // Assert
            if (!miniportResponds || !PlatformOperatingSystem.IsWindows())
            {
                Assert.AreEqual(string.Empty, device.SerialNumber);
                Assert.IsFalse(device.ProbePlan.Contains(StorageProbeOperation.HighPointMiniport));
                Assert.IsTrue(io.ScsiPassThroughCallCount > 0);

                return;
            }

            Assert.AreEqual("TEST-SERIAL", device.SerialNumber);
            Assert.AreEqual(4096ul, device.DiskSizeBytes);
            Assert.IsTrue(device.ProbePlan.Contains(StorageProbeOperation.HighPointMiniport));
            Assert.IsFalse(device.ProbePlan.Contains(StorageProbeOperation.ScsiInquiry));
            Assert.IsFalse(device.ProbePlan.Contains(StorageProbeOperation.ScsiCapacity));
        }

        /// <summary>
        /// Verifies multiple HighPoint disk snapshots match by address or uniquely identifying text.
        /// </summary>
        /// <param name="path">The SCSI path, or negative when unavailable.</param>
        /// <param name="target">The SCSI target, or negative when unavailable.</param>
        /// <param name="serial">The serial to use as identity fallback.</param>
        /// <param name="model">The model to use when no serial matches.</param>
        /// <param name="expectedDeviceID">The matched identifier, or zero for an ambiguous inventory.</param>
        [TestMethod]
        [DataRow( 1,  3, "",       "",        7u)]
        [DataRow( 5,  7, "",       "",        8u)]
        [DataRow(99,  4, "",       "",        8u)]
        [DataRow(-1,  9, "",       "",        9u)]
        [DataRow(-1,  7, "id 8",   "",        8u)]
        [DataRow(-1, -1, "",       "unique",  9u)]
        [DataRow(-1, -1, "",       "shared",  0u)]
        public void HighPointMatchesOnlyOneDiskAcrossInventoryRevisions(int path, int target, string serial, string model, uint expectedDeviceID)
        {
            // Arrange
            var io = new StorageProbeTestIoControl { RawIoControlHandler = HandleHighPointInventoryCommand };
            var device = new StorageDevice { SerialNumber = serial, ProductName = model };
            device.Scsi.PathID   = path   >= 0 ? (byte?)path   : null;
            device.Scsi.TargetID = target >= 0 ? (byte?)target : null;

            using var session = CreateSession(io);

            // Act
            var matched = session.TryFindDeviceIDForStorageDevice(device, new[] { 0u, 7u, 8u, 9u }, 4, out var deviceID);

            // Assert
            Assert.AreEqual(expectedDeviceID != 0, matched);
            Assert.AreEqual(expectedDeviceID, deviceID);
        }

        /// <summary>
        /// Verifies successful HighPoint IDE and SCSI pass-through decoding through the wrapped miniport protocol.
        /// </summary>
        [TestMethod]
        public void HighPointWrappedPassThroughPopulatesAtaSmartInquiryAndCapacityData()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                RawIoControlHandler = HandleHighPointPassThroughCommand
            };

            var device = new StorageDevice
            {
                DevicePath  = @"\\.\PhysicalDrive9",
                DisplayName = StorageTextConstants.UnknownDisk
            };

            // Act
            using var session = CreateSession(io);

            session.ProbePassThrough(device, new uint[] { 9 }, 1);

            // Assert
            Assert.AreEqual("HPT SCSI MODEL"                  , device.ProductName      );
            Assert.AreEqual("HPT-SERIAL"                      , device.SerialNumber     );
            Assert.AreEqual("HS1"                             , device.ProductRevision  );
            Assert.AreEqual(StorageTransportKind.Raid         , device.TransportKind    );
            Assert.AreEqual(StorageControllerFamily.RocketRaid, device.Controller.Family);

            Assert.IsTrue(device.SupportsSmart);
            Assert.IsTrue(device.SmartAttributes.Count > 0);

            Assert.AreEqual(5120UL, device.DiskSizeBytes);

            Assert.IsTrue(device.ProbeTrace.Any(entry => entry.Contains("passthrough probing succeeded", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies fallback to the legacy HighPoint IDE envelope when the V2 command is rejected.
        /// </summary>
        [TestMethod]
        public void HighPointWrappedPassThroughFallsBackToLegacyIdeEnvelope()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                RawIoControlHandler = HandleHighPointLegacyPassThroughCommand
            };

            var device = new StorageDevice { DevicePath = @"\\.\PhysicalDrive10" };

            // Act
            using var session = CreateSession(io);

            session.ProbePassThrough(device, new uint[] { 10 }, 1);

            // Assert
            Assert.AreEqual("HPT-SERIAL", device.SerialNumber);

            Assert.IsTrue(device.SupportsSmart);
            Assert.IsTrue(device.SmartAttributes.Count > 0);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create session.
        /// </summary>
        /// <param name="io">The I/O used by the operation.</param>
        /// <returns>A new session instance.</returns>
        private static HighPointMiniportProbe.HighPointMiniportSession CreateSession(StorageProbeTestIoControl io)
        {
            return new HighPointMiniportProbe.HighPointMiniportSession(io);
        }

        /// <summary>
        /// Verifies that create identify data.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="serial">The serial used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <returns>A new identify data instance.</returns>
        private static HPT_IDENTIFY_DATA2 CreateIdentifyData(string model, string serial, string firmware)
        {
            return new HPT_IDENTIFY_DATA2
            {
                SasAddress       = new byte[8],
                SerialNumber     = ToSwappedWords(serial, 10),
                FirmwareRevision = ToSwappedWords(firmware, 4),
                ModelNumber      = ToSwappedWords(model, 20),
                Reserved5        = new ushort[2]
            };
        }

        /// <summary>
        /// Emulates the wrapped HighPoint controller protocol used by the production miniport session.
        /// </summary>
        private static bool HandleHighPointMiniportCommand(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            const uint hptIoctlBase = 0x03702400U;

            Buffer.BlockCopy(requestBuffer, 0, responseBuffer, 0, Math.Min(requestBuffer.Length, responseBuffer.Length));

            var command      = BitConverter.ToUInt32(requestBuffer, 16);
            var inputLength  = BitConverter.ToInt32(requestBuffer, 28);
            var outputLength = BitConverter.ToInt32(requestBuffer, 32);
            var payload      = Array.Empty<byte>();
            int returnCode   = 0;

            switch (command)
            {
                case hptIoctlBase:
                    payload = BitConverter.GetBytes(0x01020304U);
                    break;
                case hptIoctlBase + 4U:
                    payload = BitConverter.GetBytes(1);
                    break;
                case hptIoctlBase + 8U:
                    payload = StructureToBytes(new HPT_CONTROLLER_INFO
                    {
                        NumBuses  = 2,
                        ProductID = ToFixedAscii("RocketRAID Test", 36),
                        VendorID  = ToFixedAscii("HighPoint", 36)
                    });
                    break;
                case hptIoctlBase + 20U:
                    payload = StructureToBytes(new HPT_LOGICAL_DEVICE_INFO
                    {
                        Reserved = new byte[3],
                        Capacity = 4096,
                        Device = new HPT_DEVICE_INFO
                        {
                            ControllerID = 0,
                            PathID       = 1,
                            TargetID     = 2,
                            IdentifyData = CreateIdentifyData("TEST DISK", "TEST-SERIAL", "F1")
                        }
                    });
                    break;
                case hptIoctlBase + 240U:
                    payload = new byte[8];
                    Buffer.BlockCopy(BitConverter.GetBytes(1), 0, payload, 0, 4);
                    Buffer.BlockCopy(BitConverter.GetBytes(7U), 0, payload, 4, 4);
                    break;
                case hptIoctlBase + 132U:
                case hptIoctlBase + 184U:
                case hptIoctlBase + 188U:
                case hptIoctlBase + 216U:
                case hptIoctlBase + 220U:
                    returnCode = -1;
                    break;
                default:
                    returnCode = -1;
                    break;
            }

            Buffer.BlockCopy(BitConverter.GetBytes(returnCode), 0, responseBuffer, 20, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(outputLength + 8), 0, responseBuffer, 24, 4);

            if (returnCode == 0 && payload.Length > 0)
            {
                Buffer.BlockCopy(payload, 0, responseBuffer, 36 + inputLength, Math.Min(payload.Length, outputLength));
            }

            bytesReturned = responseBuffer.Length;

            return true;
        }

        /// <summary>
        /// Supplies three device records from controllers that expose different inventory revisions.
        /// </summary>
        /// <param name="handle">The synthetic controller handle.</param>
        /// <param name="request">The wrapped miniport request.</param>
        /// <param name="response">The output buffer that receives the wrapped reply.</param>
        /// <param name="bytesReturned">Receives the reply size.</param>
        /// <returns>Whether the simulated miniport exchanged the request.</returns>
        private static bool HandleHighPointInventoryCommand(SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned)
        {
            const uint commandBase = 0x03702400u;
            var command = BitConverter.ToUInt32(request, 16);

            if (command != commandBase + 220 && command != commandBase + 184 && command != commandBase + 132)
            {
                return HandleHighPointMiniportCommand(handle, request, response, out bytesReturned);
            }

            Assert.IsGreaterThanOrEqualTo(sizeof(uint), BitConverter.ToInt32(request, 28));
            var id = BitConverter.ToUInt32(request, 36);
            byte[] payload = null;

            // Associate each candidate with a different response layout so the inventory fallback must run.
            if (id == 7 && command == commandBase + 220)
            {
                payload = StructureToBytes(new HPT_LOGICAL_DEVICE_INFO_V4
                {
                    Reserved = new byte[7],
                    VBusID   = 1,
                    TargetID = 3,
                    Device = new HPT_DEVICE_INFO_V2
                    {
                        PathID       = 4,
                        TargetID     = 7,
                        ParentArrays = new uint[8],
                        IdentifyData = CreateIdentifyData("SHARED", "ID7", "F1"),
                    },
                });
            }
            else if (id == 8 && command == commandBase + 184)
            {
                payload = StructureToBytes(new HPT_LOGICAL_DEVICE_INFO_V3
                {
                    VBusID   = 1,
                    TargetID = 4,
                    Device = new HPT_DEVICE_INFO_V2
                    {
                        PathID       = 5,
                        TargetID     = 7,
                        ParentArrays = new uint[8],
                        IdentifyData = CreateIdentifyData("SHARED", "ID8", "F1"),
                    },
                });
            }
            else if (id == 9 && command == commandBase + 132)
            {
                payload = StructureToBytes(new HPT_LOGICAL_DEVICE_INFO_V2
                {
                    Reserved = new byte[3],
                    Device = new HPT_DEVICE_INFO
                    {
                        PathID       = 6,
                        TargetID     = 9,
                        IdentifyData = CreateIdentifyData("UNIQUE", "ID9", "F1"),
                    },
                });
            }

            Buffer.BlockCopy(request, 0, response, 0, Math.Min(request.Length, response.Length));
            var inputLength  = BitConverter.ToInt32(request, 28);
            var outputLength = BitConverter.ToInt32(request, 32);
            BitConverter.GetBytes(payload == null ? -1 : 0).CopyTo(response, 20);
            BitConverter.GetBytes(outputLength + 8).CopyTo(response, 24);

            if (payload != null)
            {
                Buffer.BlockCopy(payload, 0, response, 36 + inputLength, Math.Min(payload.Length, outputLength));
            }

            bytesReturned = response.Length;

            return true;
        }

        /// <summary>
        /// Emulates successful HighPoint IDE and SCSI pass-through commands.
        /// </summary>
        private static bool HandleHighPointPassThroughCommand(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            const uint hptIoctlBase = 0x03702400U;

            Buffer.BlockCopy(requestBuffer, 0, responseBuffer, 0, Math.Min(requestBuffer.Length, responseBuffer.Length));

            var command      = BitConverter.ToUInt32(requestBuffer, 16);
            var inputLength  = BitConverter.ToInt32(requestBuffer, 28);
            var outputLength = BitConverter.ToInt32(requestBuffer, 32);
            var input        = new byte[Math.Max(0, inputLength)];

            if (input.Length > 0)
            {
                Buffer.BlockCopy(requestBuffer, 36, input, 0, input.Length);
            }

            byte[] payload;

            if (command == hptIoctlBase)
            {
                payload = BitConverter.GetBytes(0x01020304U);
            }
            else if (command == hptIoctlBase + 96U || command == hptIoctlBase + 264U)
            {
                payload = CreateHighPointIdeResponse(command == hptIoctlBase + 264U, input, outputLength);
            }
            else if (command == hptIoctlBase + 236U)
            {
                payload = CreateHighPointScsiResponse(input, outputLength);
            }
            else
            {
                payload = new byte[Math.Max(0, outputLength)];
            }

            Buffer.BlockCopy(BitConverter.GetBytes(0), 0, responseBuffer, 20, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(outputLength + 8), 0, responseBuffer, 24, 4);

            if (payload.Length > 0)
            {
                Buffer.BlockCopy(payload, 0, responseBuffer, 36 + inputLength, Math.Min(payload.Length, outputLength));
            }

            bytesReturned = responseBuffer.Length;

            return true;
        }

        /// <summary>
        /// Rejects V2 IDE commands and delegates all other HighPoint commands to the successful emulator.
        /// </summary>
        private static bool HandleHighPointLegacyPassThroughCommand(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            const uint hptIoctlIdePassThroughV2 = 0x03702400U + 264U;

            if (BitConverter.ToUInt32(requestBuffer, 16) != hptIoctlIdePassThroughV2)
            {
                return HandleHighPointPassThroughCommand(handle, requestBuffer, responseBuffer, out bytesReturned);
            }

            Buffer.BlockCopy(requestBuffer, 0, responseBuffer, 0, Math.Min(requestBuffer.Length, responseBuffer.Length));
            Buffer.BlockCopy(BitConverter.GetBytes(-1), 0, responseBuffer, 20, 4);

            bytesReturned = responseBuffer.Length;

            return true;
        }

        /// <summary>
        /// Creates a wrapped IDE pass-through response containing identify or SMART data.
        /// </summary>
        private static byte[] CreateHighPointIdeResponse(bool version2, byte[] input, int outputLength)
        {
            var output = new byte[Math.Max(0, outputLength)];

            Buffer.BlockCopy(input, 0, output, 0, Math.Min(input.Length, output.Length));

            int headerSize    = version2 ? Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER_V2>() : Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER>();
            int commandOffset = version2 ? 15 : 10;
            int featureOffset = 4;

            if (output.Length < headerSize + 512 || input.Length <= commandOffset)
            {
                return output;
            }

            byte[] data;

            if (input[commandOffset] == 0xEC)
            {
                data = StorageTestData.CreateAtaIdentify("HPT-SERIAL", "HS1", "HPT ATA MODEL");
            }
            else if (input[commandOffset] == 0xB0 && input[featureOffset] == 0xD1)
            {
                data    = StorageTestData.CreateSmartDataPage(0xC2, 0);
                data[3] = 30;
            }
            else
            {
                data = StorageTestData.CreateSmartDataPage(0xC2, 40);
            }

            Buffer.BlockCopy(data, 0, output, headerSize, Math.Min(512, data.Length));

            return output;
        }

        /// <summary>
        /// Creates a wrapped SCSI pass-through response for inquiry and capacity commands.
        /// </summary>
        private static byte[] CreateHighPointScsiResponse(byte[] input, int outputLength)
        {
            var output = new byte[Math.Max(0, outputLength)];
            var offset = Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>();

            if (input.Length < 24 || output.Length <= offset)
            {
                return output;
            }

            var command = input[8];
            var data    = new byte[output.Length - offset];

            if (command == 0x12 && (input[9] & 0x01) == 0)
            {
                WriteFixedAscii(data, 8, 8, "HPT");
                WriteFixedAscii(data, 16, 16, "HPT SCSI MODEL");
                WriteFixedAscii(data, 32, 4, "S1");
            }
            else if (command == 0x12 && input[10] == 0x80)
            {
                var serial = Encoding.ASCII.GetBytes("SCSI-SERIAL");

                data[1] = 0x80;
                data[3] = (byte)serial.Length;
                Buffer.BlockCopy(serial, 0, data, 4, Math.Min(serial.Length, data.Length - 4));
            }
            else if (command == 0x12 && input[10] == 0x83)
            {
                data[1]  = 0x83;
                data[3]  = 12;
                data[4]  = 1;
                data[5]  = 3;
                data[7]  = 8;
                data[8]  = 0x50;
                data[15] = 1;
            }
            else if (command == 0x9E)
            {
                WriteUInt64BigEndian(data, 0, 9);
                WriteUInt32BigEndian(data, 8, 512);
            }

            Buffer.BlockCopy(data, 0, output, offset, data.Length);

            return output;
        }

        /// <summary>
        /// Writes a fixed-width ASCII value into a response buffer.
        /// </summary>
        private static void WriteFixedAscii(byte[] buffer, int offset, int length, string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value.PadRight(length));

            Buffer.BlockCopy(bytes, 0, buffer, offset, Math.Min(length, buffer.Length - offset));
        }

        /// <summary>
        /// Writes an unsigned 32-bit value in big-endian byte order.
        /// </summary>
        private static void WriteUInt32BigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset    ] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8 );
            buffer[offset + 3] = (byte)value;
        }

        /// <summary>
        /// Writes an unsigned 64-bit value in big-endian byte order.
        /// </summary>
        private static void WriteUInt64BigEndian(byte[] buffer, int offset, ulong value)
        {
            for (int index = 0; index < sizeof(ulong); index++)
            {
                buffer[offset + index] = (byte)(value >> ((sizeof(ulong) - index - 1) * 8));
            }
        }

        /// <summary>
        /// Marshals a native HighPoint response structure into its wire representation.
        /// </summary>
        private static byte[] StructureToBytes<T>(T value)
            where T : struct
        {
            var size    = Marshal.SizeOf<T>();
            var buffer  = new byte[size];
            var pointer = Marshal.AllocHGlobal(size);

            try
            {
                Marshal.StructureToPtr(value, pointer, false);
                Marshal.Copy(pointer, buffer, 0, size);

                return buffer;
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        /// <summary>
        /// Creates a fixed-width, zero-terminated ASCII field.
        /// </summary>
        private static byte[] ToFixedAscii(string value, int length)
        {
            var result  = new byte[length];
            var encoded = Encoding.ASCII.GetBytes(value);

            Buffer.BlockCopy(encoded, 0, result, 0, Math.Min(encoded.Length, result.Length - 1));

            return result;
        }

        /// <summary>
        /// Verifies that to swapped words.
        /// </summary>
        /// <param name="value">The value to use for to swapped words.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The to swapped words entries.</returns>
        private static ushort[] ToSwappedWords(string value, int count)
        {
            var bytes = Encoding.ASCII.GetBytes((value ?? string.Empty).PadRight(count * 2));
            var words = new ushort[count];

            for (int index = 0; index < count; index++)
            {
                words[index] = ByteArrayExtensions.ToUInt16BigEndian(bytes, index * 2);
            }

            return words;
        }

        #endregion
    }
}
