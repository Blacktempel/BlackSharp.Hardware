// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using System.Text;

namespace BlackSharp.Hardware.Memory.Tests.Access
{
    /// <summary>
    /// Verifies DDR3, DDR4 and DDR5 detection over a simulated SMBus.
    /// Checks DDR4 page selection during discovery and paged transfers.
    /// </summary>
    [TestClass]
    public sealed class MemorySMBusDiscoveryTests
    {
        #region Public

        /// <summary>
        /// Verifies that a DDR4-family header on page zero is detected as DDR4.
        /// Checks that discovery issues no writes.
        /// </summary>
        /// <param name="type">The memory type code written to SPD page zero at offset 0x02.</param>
        [TestMethod]
        [DataRow(0x0C)]
        [DataRow(0x0E)]
        [DataRow(0x10)]
        [DataRow(0x11)]
        public void DDR4PageZeroIsDetectedThroughReads(int type)
        {
            // Arrange
            var bus = TestBus.CreateDDR4();
            bus.PageZero[2] = (byte)type;
            var transport = new TestTransport(bus);

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR4, memoryType);

            Assert.IsEmpty(transport.Writes);
        }

        /// <summary>
        /// Verifies DDR4 detection when page-one bytes resemble a memory type code or hub identifier.
        /// Checks that one write to 0x36 selects page zero, including when the write returns a NACK.
        /// </summary>
        /// <param name="capacityLow">The byte at offset 0x00 on SPD page one.</param>
        /// <param name="capacityHigh">The byte at offset 0x01 on SPD page one.</param>
        /// <param name="readTiming">The byte at offset 0x02 on SPD page one.</param>
        /// <param name="nackAfterSwitch">Whether the write to 0x36 returns a NACK after changing the page.</param>
        [TestMethod]
        [DataRow(0x00, 0x00, 0x00, true)]
        [DataRow(0x11, 0x10, 0x0B, false)]
        [DataRow(0x11, 0x10, 0x0F, false)]
        [DataRow(0x11, 0x10, 0x10, false)]
        [DataRow(0x51, 0x18, 0x0C, false)]
        [DataRow(0x51, 0x08, 0x0C, false)]
        public void DDR4UpperPageIsRecoveredWhenItsBytesResembleAHeader(
            int capacityLow, int capacityHigh, int readTiming, bool nackAfterSwitch)
        {
            // Arrange
            var bus = TestBus.CreateDDR4();
            bus.ActivePage = 1;
            bus.PageOne[0] = (byte)capacityLow;
            bus.PageOne[1] = (byte)capacityHigh;
            bus.PageOne[2] = (byte)readTiming;
            bus.PageSelectReturnsNack = nackAfterSwitch;

            var transport = new TestTransport(bus);

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR4, memoryType);
            Assert.AreEqual(0, bus.ActivePage);

            Assert.HasCount(1, transport.Writes);

            var write = transport.Writes[0];
            Assert.AreEqual(0u, write.ControllerIndex);
            Assert.AreEqual((ushort)0x36, write.Address);
            Assert.AreEqual((ushort)0, write.Command);
        }

        /// <summary>
        /// Verifies that discovery returns <see cref="MemoryType.Other"/> and leaves page one active when page zero cannot be selected.
        /// Checks that a NACK on receive byte at 0x36 leads to one write attempt. A timeout leads to zero writes.
        /// </summary>
        /// <param name="capacityLow">The byte at offset 0x00 on SPD page one.</param>
        /// <param name="capacityHigh">The byte at offset 0x01 on SPD page one.</param>
        /// <param name="readTiming">The byte at offset 0x02 on SPD page one.</param>
        /// <param name="timeout">Whether receive byte at 0x36 times out or returns a NACK.</param>
        [TestMethod]
        [DataRow(0x11, 0x10, 0x0B, true)]
        [DataRow(0x11, 0x10, 0x0F, false)]
        [DataRow(0x11, 0x10, 0x10, true)]
        [DataRow(0x11, 0x10, 0x10, false)]
        [DataRow(0x51, 0x18, 0x0C, true)]
        [DataRow(0x51, 0x18, 0x0C, false)]
        public void DDR4UpperPageWithFailedRecoveryLeavesTypeInconclusive(
            int capacityLow, int capacityHigh, int readTiming, bool timeout)
        {
            // Arrange
            var bus = TestBus.CreateDDR4();
            bus.ActivePage = 1;
            bus.PageOne[0] = (byte)capacityLow;
            bus.PageOne[1] = (byte)capacityHigh;
            bus.PageOne[2] = (byte)readTiming;
            bus.PageSelectTakesEffect = false;
            bus.PageAddressTimesOut   = timeout;

            var transport = new TestTransport(bus);

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);
            Assert.AreEqual(1, bus.ActivePage);

            Assert.HasCount(timeout ? 0 : 1, transport.Writes);
        }

        /// <summary>
        /// Verifies that discovery returns <see cref="MemoryType.Other"/> and issues no writes when either page-recovery prerequisite fails.
        /// </summary>
        /// <param name="acknowledgeProtectionRead">Whether receive byte at 0x30 is acknowledged.</param>
        /// <param name="hasManufacturerData">Whether page one contains a manufacturer code and part number.</param>
        [TestMethod]
        [DataRow(false, true)]
        [DataRow(true, false)]
        public void DDR4PageSelectRequiresBothProtectionReadAndManufacturingData(
            bool acknowledgeProtectionRead, bool hasManufacturerData)
        {
            // Arrange
            var bus = hasManufacturerData ? TestBus.CreateDDR4() : new TestBus();
            bus.ActivePage                 = 1;
            bus.AcknowledgesProtectionRead = acknowledgeProtectionRead;

            var transport = new TestTransport(bus);

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);

            Assert.IsEmpty(transport.Writes);
        }

        /// <summary>
        /// Verifies that a zero-filled SPD response on one controller and an absent SPD device on another leave the type unresolved.
        /// Checks that discovery issues no writes, including to address 0x36.
        /// </summary>
        [TestMethod]
        public void TRX50ScanLeavesTheUnrelatedSelectorAddressUntouched()
        {
            // Arrange
            var transport = new TestTransport(new TestBus(), new TestBus { PresentAtSPDAddress = false });

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);

            Assert.IsEmpty(transport.Writes);
        }

        /// <summary>
        /// Verifies that DDR3 and LPDDR3 headers both return DDR3 when receive byte at 0x30 is acknowledged.
        /// Checks that discovery issues no writes.
        /// </summary>
        /// <param name="type">The memory type code written to SPD page zero at offset 0x02.</param>
        [TestMethod]
        [DataRow(0x0B)]
        [DataRow(0x0F)]
        public void DDR3IsDetectedThroughReads(int type)
        {
            // Arrange
            var bus = new TestBus { AcknowledgesProtectionRead = true };
            bus.PageZero[0] = 0x92;
            bus.PageZero[1] = 0x11;
            bus.PageZero[2] = (byte)type;
            var transport = new TestTransport(bus);

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR3, memoryType);

            Assert.IsEmpty(transport.Writes);
        }

        /// <summary>
        /// Verifies DDR5 detection when the SPD5118 revision byte matches a DDR3 or DDR4 memory type code.
        /// Checks for the absence of writes to the DDR4 selectors at 0x36 and 0x37.
        /// </summary>
        /// <param name="revision">The value returned from the SPD5118 revision register at 0x02.</param>
        [TestMethod]
        [DataRow(0x0B)]
        [DataRow(0x0C)]
        public void DDR5HubRevisionLeavesTheDDR4SelectorUntouched(int revision)
        {
            // Arrange
            var bus = new TestBus { AcknowledgesProtectionRead = true };
            bus.PageZero[0]    = 0x51;
            bus.PageZero[1]    = 0x18;
            bus.PageZero[2]    = (byte)revision;
            bus.PageZero[0x82] = 0x12;

            var transport = new TestTransport(bus);

            // Act
            var memoryType = new MemorySMBusAccess(transport).GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR5, memoryType);

            Assert.IsFalse(transport.Writes.Any(write => write.Address is 0x36 or 0x37));
        }

        /// <summary>
        /// Verifies that DDR4 transfers beyond page zero fail at an unverified controller or address.
        /// Checks that the read returns no data and the transport observes no writes.
        /// </summary>
        /// <param name="controller">The controller index passed to both transfers.</param>
        /// <param name="address">The SPD address passed to both transfers.</param>
        [TestMethod]
        [DataRow(1, 0x50)]
        [DataRow(0, 0x51)]
        public void DDR4DetectionOnlyAuthorizesPagedTransfersToVerifiedAddresses(int controller, int address)
        {
            // Arrange
            var transport = new TestTransport(TestBus.CreateDDR4(), new TestBus());
            var access    = new MemorySMBusAccess(transport);

            Assert.AreEqual(MemoryType.DDR4, access.GetSystemMemoryType());

            // Act
            var read = access.TryReadSMBus((uint)controller, (ushort)address, 0x100, 1, MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None, out var data, out _);

            var write = access.TryWriteSMBus((uint)controller, (ushort)address, 0x100, new byte[] { 0xA5 },
                MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _);

            // Assert
            Assert.IsFalse(read);
            Assert.IsFalse(write);

            Assert.IsEmpty(data);
            Assert.IsEmpty(transport.Writes);
        }

        /// <summary>
        /// Verifies that a read at offset 0xFF returns bytes from both pages when the selector changes the page despite a NACK.
        /// If the page stays unchanged, the read fails with TransportFailure after reading only offset 0xFF.
        /// </summary>
        /// <param name="switchesPage">Whether the selector write changes the active page despite the NACK.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void DDR4TransferAfterSelectorNackRequiresTheRequestedPage(bool switchesPage)
        {
            // Arrange
            var bus = TestBus.CreateDDR4();
            bus.PageZero[0xFF] = 0x5A;
            bus.PageOne[0]     = 0xA5;

            var transport = new TestTransport(bus);
            var access    = new MemorySMBusAccess(transport);

            Assert.AreEqual(MemoryType.DDR4, access.GetSystemMemoryType());

            bus.PageSelectReturnsNack = true;
            bus.PageSelectTakesEffect = switchesPage;

            transport.Reads.Clear();
            transport.Writes.Clear();

            // Act
            var read = access.TryReadSMBus(0, 0x50, 0xFF, 2, MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None, out var data, out var error);

            // Assert
            Assert.AreEqual(switchesPage, read);
            if (switchesPage)
            {
                CollectionAssert.AreEqual(new byte[] { 0x5A, 0xA5 }, data);
                CollectionAssert.AreEqual(new ushort[] { 0xFF, 0 }, transport.Reads);
            }
            else
            {
                Assert.IsEmpty(data);

                CollectionAssert.AreEqual(new ushort[] { 0xFF }, transport.Reads);
                Assert.AreEqual(MemoryAccessErrorKind.TransportFailure, error.Kind);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the SPD pages and response settings for one simulated controller.
        /// </summary>
        private sealed class TestBus
        {
            #region Properties

            /// <summary>
            /// Gets the 256 SPD bytes for page zero.
            /// </summary>
            public byte[] PageZero { get; } = new byte[256];

            /// <summary>
            /// Gets the 256 SPD bytes for page one.
            /// </summary>
            public byte[] PageOne { get; } = new byte[256];

            /// <summary>
            /// Gets or sets the SPD page used by data reads at address 0x50.
            /// </summary>
            public int ActivePage { get; set; }

            /// <summary>
            /// Gets or sets whether the SPD device at 0x50 responds to data reads.
            /// </summary>
            public bool PresentAtSPDAddress { get; set; } = true;

            /// <summary>
            /// Gets or sets whether receive byte at 0x30 is acknowledged.
            /// Receive byte at 0x36 also requires this flag when page zero is active.
            /// A write to 0x37 requires this flag to be acknowledged.
            /// </summary>
            public bool AcknowledgesProtectionRead { get; set; }

            /// <summary>
            /// Gets or sets whether writes to SPA0 or SPA1 return a NACK.
            /// </summary>
            public bool PageSelectReturnsNack { get; set; }

            /// <summary>
            /// Gets or sets whether writes to 0x36 and 0x37 change the active page.
            /// </summary>
            public bool PageSelectTakesEffect { get; set; }

            /// <summary>
            /// Gets or sets whether receive byte at 0x36 times out.
            /// </summary>
            public bool PageAddressTimesOut { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Creates a bus with a DDR4 header on page zero.
            /// Populates the manufacturer bytes and part number on page one.
            /// </summary>
            /// <returns>The simulated DDR4 bus.</returns>
            public static TestBus CreateDDR4()
            {
                var bus = new TestBus { AcknowledgesProtectionRead = true, PageSelectTakesEffect = true };
                bus.PageZero[0]    = 0x23;
                bus.PageZero[1]    = 0x12;
                bus.PageZero[2]    = 0x0C;
                bus.PageOne[0x40]  = 0x80;
                bus.PageOne[0x41]  = 0x2C;

                Encoding.ASCII.GetBytes("MTA18ASF2G72PDZ      ").CopyTo(bus.PageOne, 0x49);
                return bus;
            }

            #endregion
        }

        /// <summary>
        /// Stores the controller index, address and command of a simulated write attempt.
        /// </summary>
        private readonly struct SMBusWriteRequest
        {
            #region Constructor

            /// <summary>
            /// Creates a record of a write attempt.
            /// </summary>
            /// <param name="controllerIndex">The controller that received the request.</param>
            /// <param name="address">The requested device address.</param>
            /// <param name="command">The command supplied with the write.</param>
            public SMBusWriteRequest(uint controllerIndex, ushort address, ushort command)
            {
                ControllerIndex = controllerIndex;
                Address         = address;
                Command         = command;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the controller index.
            /// </summary>
            public uint ControllerIndex { get; }

            /// <summary>
            /// Gets the requested device address.
            /// </summary>
            public ushort Address { get; }

            /// <summary>
            /// Gets the command supplied with the write.
            /// </summary>
            public ushort Command { get; }

            #endregion
        }

        /// <summary>
        /// Simulates SMBus transactions using the supplied SPD pages and response settings.
        /// </summary>
        private sealed class TestTransport : IMemorySMBusTransport, IMemorySMBusReceiveByteTransport
        {
            #region Constructor

            /// <summary>
            /// Stores the simulated controller states for subsequent transfers.
            /// </summary>
            /// <param name="buses">The simulated states in controller index order.</param>
            public TestTransport(params TestBus[] buses)
            {
                _buses = buses;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the simulated controller states in controller index order.
            /// </summary>
            private readonly TestBus[] _buses;

            /// <summary>
            /// Stores the device-missing error returned for simulated NACKs.
            /// </summary>
            private static readonly MemoryAccessError _deviceMissing = new(MemoryAccessErrorKind.DeviceMissing);

            #endregion

            #region Properties

            /// <summary>
            /// Gets the starting offsets of successful data reads at address 0x50.
            /// </summary>
            public List<ushort> Reads { get; } = new();

            /// <summary>
            /// Gets the controller index, address and command of each write attempt.
            /// </summary>
            public List<SMBusWriteRequest> Writes { get; } = new();

            #endregion

            #region Public

            /// <summary>
            /// Creates a disposable token for simulated exclusive access.
            /// </summary>
            /// <returns>The token whose disposal is a no-op.</returns>
            public IDisposable AcquireExclusiveAccess() => new AccessScope();

            /// <summary>
            /// Creates one enabled AMD PIIX4 controller entry for each simulated bus.
            /// </summary>
            /// <param name="controllers">Receives the controller entries in bus index order.</param>
            /// <param name="failure">Receives null.</param>
            /// <returns>Always returns true.</returns>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                controllers = _buses.Select((_, index) => new MemorySMBusController
                {
                    Index     = (uint)index,
                    IsEnabled = true,
                    Type      = MemorySMBusControllerType.AmdPiix4,
                }).ToArray();

                failure = null;
                return true;
            }

            /// <summary>
            /// Copies bytes from the active SPD page at address 0x50.
            /// Records the starting offset of each successful read.
            /// </summary>
            /// <param name="controllerIndex">The index of the simulated controller.</param>
            /// <param name="address">The requested device address.</param>
            /// <param name="command">The starting offset within the active SPD page.</param>
            /// <param name="length">The number of bytes to copy.</param>
            /// <param name="flags">The caller's transfer flags.</param>
            /// <param name="data">Receives the copied bytes or an empty array on a rejected read.</param>
            /// <param name="error">Receives a device-missing error on a rejected read.</param>
            /// <returns>Whether the requested range is readable at the SPD device.</returns>
            public bool TryRead(
                uint controllerIndex,
                ushort address,
                ushort command,
                ushort length,
                MemorySMBusTransferFlags flags,
                out byte[] data,
                out MemoryAccessError error)
            {
                var bus  = _buses[controllerIndex];
                var page = bus.ActivePage == 0 ? bus.PageZero : bus.PageOne;

                if (address != 0x50 || !bus.PresentAtSPDAddress || command + length > page.Length)
                {
                    data  = Array.Empty<byte>();
                    error = _deviceMissing;
                    return false;
                }

                Reads.Add(command);
                data = new byte[length];

                Array.Copy(page, command, data, 0, length);

                error = MemoryAccessError.None;
                return true;
            }

            /// <summary>
            /// Simulates receive byte acknowledgements at 0x30 and 0x36.
            /// </summary>
            /// <param name="controllerIndex">The index of the simulated controller.</param>
            /// <param name="address">The requested device address.</param>
            /// <param name="value">Receives 0xFF for every request.</param>
            /// <param name="error">Receives a timeout or device-missing error on failure.</param>
            /// <returns>Whether the address acknowledges the request.</returns>
            public bool TryReceiveByte(uint controllerIndex, ushort address, out byte value, out MemoryAccessError error)
            {
                var bus = _buses[controllerIndex];
                value = 0xFF;
                if (address == 0x36 && bus.PageAddressTimesOut)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.Timeout);
                    return false;
                }

                // Address 0x36 acknowledges receive byte only when page zero is active.
                var acknowledged = bus.AcknowledgesProtectionRead
                    && (address == 0x30 || (address == 0x36 && bus.ActivePage == 0));
                error = acknowledged ? MemoryAccessError.None : _deviceMissing;
                return acknowledged;
            }

            /// <summary>
            /// Records each write attempt.
            /// Changes the active page for MR11 writes at 0x50 or for enabled SPA0 and SPA1 writes.
            /// </summary>
            /// <param name="controllerIndex">The index of the simulated controller.</param>
            /// <param name="address">The requested device address.</param>
            /// <param name="command">The register or selector command.</param>
            /// <param name="data">The payload. MR11 writes use its first byte as the page number.</param>
            /// <param name="accessKind">The caller's transaction variant.</param>
            /// <param name="flags">The caller's transfer flags.</param>
            /// <param name="error">Receives a device-missing error when the write returns a NACK.</param>
            /// <returns>Whether the write is acknowledged.</returns>
            public bool TryWrite(
                uint controllerIndex,
                ushort address,
                ushort command,
                byte[] data,
                MemorySMBusTransferAccessKind accessKind,
                MemorySMBusTransferFlags flags,
                out MemoryAccessError error)
            {
                var bus = _buses[controllerIndex];
                Writes.Add(new SMBusWriteRequest(controllerIndex, address, command));

                if (address == 0x50 && command == 0x0B)
                {
                    bus.ActivePage = data[0];
                    error = MemoryAccessError.None;
                    return true;
                }

                if (bus.PageSelectTakesEffect && address is 0x36 or 0x37)
                {
                    bus.ActivePage = address - 0x36;
                }

                // A forced NACK overrides both selector acknowledgements.
                // SPA1 also requires the protection-read flag.
                var acknowledged = !bus.PageSelectReturnsNack
                    && (address == 0x36 || (address == 0x37 && bus.AcknowledgesProtectionRead));

                error = acknowledged ? MemoryAccessError.None : _deviceMissing;
                return acknowledged;
            }

            #endregion

            #region Nested Types

            /// <summary>
            /// Serves as the disposable token returned by the simulated transport.
            /// </summary>
            private sealed class AccessScope : IDisposable
            {
                #region Public

                /// <summary>
                /// Implements disposal as a no-op.
                /// </summary>
                public void Dispose()
                {
                }

                #endregion
            }

            #endregion
        }

        #endregion
    }
}
