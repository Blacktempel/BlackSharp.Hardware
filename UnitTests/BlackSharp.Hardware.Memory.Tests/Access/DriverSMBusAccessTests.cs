// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Driver.Synchronization;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;
using System.Runtime.InteropServices;
using DriverSMBusTransferAccessKind = BlackSharp.Driver.Interop.Enums.SMBusTransferAccessKind;
using DriverSMBusType = BlackSharp.Driver.Interop.Enums.SMBusType;

namespace BlackSharp.Hardware.Memory.Tests.Access
{
    /// <summary>
    /// Verifies the behavior of driver SMBus access.
    /// </summary>
    [TestClass]
    public sealed class DriverSMBusAccessTests
    {
        #region Public

        /// <summary>
        /// Verifies that a memory-type detection timeout prevents unprotected raw SPD reads or writes.
        /// </summary>
        [TestMethod]
        public void MemoryTypeLockTimeoutDoesNotFallBackToRawSPDTransfers()
        {
            // Arrange
            var transport = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelSkylakeIMC)
            {
                FailExclusiveAccess = true,
            };
            var access = new MemorySMBusAccess(transport);

            // Act and assert
            Assert.AreEqual(MemoryType.Other, access.GetSystemMemoryType());

            Assert.IsFalse(access.TryReadSMBus(0, 0x50, 0, 1, MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None, out var data, out var readError));

            Assert.IsEmpty(data);

            Assert.AreEqual(MemoryAccessErrorKind.Timeout, readError.Kind);

            // Arrange
            var writeData = new byte[]
            {
                1,
            };

            // Act and assert
            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 0, writeData, MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None, out var writeError));

            Assert.AreEqual(MemoryAccessErrorKind.Timeout, writeError.Kind);

            Assert.IsEmpty(transport.SPDReadCommands);
            Assert.IsEmpty(transport.SPDWriteCommands);
        }

        /// <summary>
        /// Verifies that a transfer lock timeout returns no data and performs no hub or page-selection operations.
        /// </summary>
        [TestMethod]
        public void SPDTransferLockTimeoutReturnsNoPartialDataOrWrites()
        {
            // Arrange
            var transport = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelSkylakeIMC);
            var access    = new MemorySMBusAccess(transport);

            Assert.AreEqual(MemoryType.DDR4, access.GetSystemMemoryType());

            transport.FailExclusiveAccess = true;
            transport.SPDReadCommands.Clear();

            // Act and assert
            Assert.IsFalse(access.TryReadSPDBlock(0, 0x50, 0, 32, MemorySMBusTransferFlags.None,
                32, 0, out var data, out var error));

            Assert.IsEmpty(data);

            Assert.AreEqual(MemoryAccessErrorKind.Timeout, error.Kind);

            Assert.IsFalse(((IMemorySPDHubIdentityAccess)access).TryReadDDR5HubDeviceType(0, 0x50,
                out var isHub, out var identityError));
            Assert.IsFalse(isHub);

            Assert.AreEqual(MemoryAccessErrorKind.Timeout, identityError.Kind);

            Assert.IsEmpty(transport.SPDReadCommands);
            Assert.IsEmpty(transport.PageSelectAddresses);
        }

        /// <summary>
        /// Verifies that a DDR4 page-select NACK leaves discovery incomplete.
        /// </summary>
        [TestMethod]
        public void DDR4PageSelectNackDoesNotMarkSlotMissing()
        {
            // Arrange
            var transport = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelSkylakeIMC)
            {
                NackDDR4PageSelect = true,
            };

            var access = new MemorySMBusAccess(transport);
            var reader = new MemoryReader(access);

            // Act
            var result = reader.DiscoverModuleLocations();

            // Assert
            Assert.IsFalse(result.IsComplete);

            Assert.IsEmpty(result.Locations);
            Assert.IsEmpty(transport.SPDReadCommands);
        }

        /// <summary>
        /// Verifies that DDR4 read selects each page and splits at page boundary.
        /// </summary>
        [TestMethod]
        public void DDR4ReadSelectsEachPageAndSplitsAtPageBoundary()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelSkylakeIMC);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR4, access.GetSystemMemoryType());

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0,
                0x50,
                0xFF,
                2,
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None,
                out var data, out _));

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0xFF, 0x00 }  , data                                   );
            CollectionAssert.AreEqual(new ushort[] { 0x36, 0x37 }, rawAccess.PageSelectAddresses.ToArray());
            CollectionAssert.AreEqual(new ushort[] { 0xFF, 0x00 }, rawAccess.SPDReadCommands.ToArray()    );
            CollectionAssert.AreEqual(new ushort[] { 1, 1 }      , rawAccess.SPDReadLengths.ToArray()     );
        }

        /// <summary>
        /// Verifies that DDR4 word swap is applied after page boundary split.
        /// </summary>
        [TestMethod]
        public void TryReadSMBus_DDR4WordSwapIsAppliedAfterPageBoundarySplit()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelSkylakeIMC);
            var access    = new MemorySMBusAccess(rawAccess);

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0,
                0x50,
                0xFF,
                2,
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.WordSwap,
                out var data, out _));

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0x00, 0xFF }  , data                                   );
            CollectionAssert.AreEqual(new ushort[] { 0x36, 0x37 }, rawAccess.PageSelectAddresses.ToArray());
        }

        /// <summary>
        /// Verifies that DDR4 block read keeps page selection across thirty two byte transfers.
        /// </summary>
        [TestMethod]
        public void DDR4BlockReadKeepsPageSelectionAcrossThirtyTwoByteTransfers()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelSkylakeIMC);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR4, access.GetSystemMemoryType());

            rawAccess.ClearHistory();

            // Act
            Assert.IsTrue(access.TryReadSPDBlock(0, 0x50, 0, 512, MemorySMBusTransferFlags.None, 32, 0, out var data, out _));

            // Assert
            Assert.AreEqual(512, data.Length);
            CollectionAssert.AreEqual(
                new ushort[] { 0x36, 0x37 },
                rawAccess.PageSelectAddresses.ToArray());
            Assert.AreEqual(16, rawAccess.SPDReadLengths.Count);

            Assert.IsTrue(rawAccess.SPDReadLengths.All(length => length <= 32));
        }

        /// <summary>
        /// Verifies that the generic policy honors a transport's smaller transaction capability.
        /// </summary>
        [TestMethod]
        public void SPDBlockRead_HonorsTransportMaximumTransferLength()
        {
            // Arrange
            var rawAccess = new TestRawAccess(
                MemoryType.DDR4,
                MemorySMBusControllerType.IntelI801,
                maximumTransferLength: 2);

            var access = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR4, access.GetSystemMemoryType());
            rawAccess.ClearHistory();

            // Act
            var succeeded = access.TryReadSPDBlock(
                0,
                0x50,
                0,
                8,
                MemorySMBusTransferFlags.None,
                32,
                0,
                out var data,
                out _);

            // Assert
            Assert.IsTrue(succeeded);
            Assert.AreEqual(8, data.Length);
            CollectionAssert.AreEqual(new ushort[] { 2, 2, 2, 2 }, rawAccess.SPDReadLengths.ToArray());
        }

        /// <summary>
        /// Verifies that one diagnostic measurement describes a complete SPD dump assembled from smaller transfers.
        /// </summary>
        [TestMethod]
        public void SPDDumpRecordsOneMeasurementForTheCompleteTransfer()
        {
            // Arrange
            var transport = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(transport);
            var collector = new HardwarePerformanceMeasurementCollector();
            var location  = new MemoryModuleLocation(0, 3, 0x50, null, null);
            var reader    = new SPDDumpReader(access, new MemoryReaderOptions
            {
                MaximumSMBusReadLength = 16,
            }, collector);

            access.GetSystemMemoryType();
            transport.ClearHistory();

            // Act
            var succeeded    = reader.TryDumpSPD(location, 40, out var data);
            var measurements = collector.Snapshot();

            // Assert
            Assert.IsTrue(succeeded);
            Assert.AreEqual(40, data.Length);
            Assert.AreEqual((byte)0x0C, data[2]);
            Assert.AreEqual((byte)39, data[39]);
            CollectionAssert.AreEqual(new ushort[] { 16, 16, 8 }, transport.SPDReadLengths);
            Assert.HasCount(1, measurements);
            Assert.AreEqual("Controller 0 Slot 3 SPD Block Read Length 40", measurements[0].Name);
        }

        /// <summary>
        /// Verifies that DDR5 read uses process call for write protected controller and splits at page boundary.
        /// </summary>
        [TestMethod]
        public void DDR5Read_ProcessCallSplitsAtPageBoundary()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, true);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ClearHistory();

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0,
                0x50,
                0x7F,
                2,
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None,
                out var data, out _));

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0x7F, 0x80 }  , data                                );
            CollectionAssert.AreEqual(new byte[] { 0, 1 }        , rawAccess.ProcessCallPages.ToArray());
            CollectionAssert.AreEqual(new ushort[] { 0xFF, 0x80 }, rawAccess.SPDReadCommands.ToArray() );
            CollectionAssert.AreEqual(new ushort[] { 1, 1 }      , rawAccess.SPDReadLengths.ToArray()  );

            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);
        }

        /// <summary>
        /// Verifies that a DDR5 hub revision matching an older SPD type code cannot determine the memory generation.
        /// </summary>
        /// <param name="revision">The hub revision that overlaps an SPD memory-type code.</param>
        [TestMethod]
        [DataRow(0x0B)]
        [DataRow(0x10)]
        [DataRow(0x11)]
        public void DDR5HubRevisionCannotBeMisidentifiedAsOlderMemory(int revision)
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801)
            {
                HubRevision              = (byte)revision,
                AckDDR4PageSelectForDDR5 = true,
            };

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR5, memoryType);
            Assert.IsEmpty(rawAccess.PageSelectAddresses);
        }

        /// <summary>
        /// Verifies that a DDR5 hub with a nonzero selected page can still be identified.
        /// </summary>
        [TestMethod]
        public void DDR5HubIdentityIsRecoveredFromNonzeroPage()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, initialSelectedPage: 3, SPDAddress: 0x51);
            var access    = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR5, memoryType);
            Assert.AreEqual(0, rawAccess.SelectedPage);
            Assert.AreEqual(2, rawAccess.NormalDDR5PageWriteCount);
        }

        /// <summary>
        /// Verifies that reading MR11 can make the hub identity accessible.
        /// </summary>
        [TestMethod]
        public void DDR5HubIdentityIsRetriedAfterReadingPageRegister()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801)
            {
                FailHubIdentityReadUntilPageRead = true,
            };

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR5, memoryType);
            Assert.AreEqual(1, rawAccess.NormalDDR5PageWriteCount);
        }

        /// <summary>
        /// Verifies that identity read errors on a nonzero page do not prevent safe page-zero recovery.
        /// </summary>
        [TestMethod]
        public void DDR5HubIdentityReadErrorsAreRecoveredFromNonzeroPage()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, initialSelectedPage: 3)
            {
                FailHubIdentityReadOnNonzeroPage = true,
            };

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.DDR5, memoryType);
            Assert.AreEqual(0, rawAccess.SelectedPage);
            Assert.AreEqual(2, rawAccess.NormalDDR5PageWriteCount);
        }

        /// <summary>
        /// Verifies that an unsuccessful identity check restores the page that was selected before probing.
        /// </summary>
        [TestMethod]
        public void DDR5HubIdentityFailureRestoresOriginalPage()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, initialSelectedPage: 3)
            {
                ExposeHubIdentity                = false,
                FailHubIdentityReadOnNonzeroPage = true,
            };

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);
            Assert.AreEqual(3, rawAccess.SelectedPage);
            Assert.AreEqual(2, rawAccess.NormalDDR5PageWriteCount);
        }

        /// <summary>
        /// Verifies that a DDR4 type byte with a zero header leaves discovery inconclusive.
        /// </summary>
        [TestMethod]
        public void DDR4SPDWithZeroHubSignatureRemainsInconclusive()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelI801);
            rawAccess.SetSPDByte(0, 0);
            rawAccess.SetSPDByte(1, 0);
            rawAccess.SetSPDByte(3, 0);
            rawAccess.SetSPDByte(4, 0);
            rawAccess.SetSPDByte(0x0B, 3);

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);
            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);

            Assert.IsEmpty(rawAccess.ProcessCallPages);
            Assert.IsEmpty(rawAccess.PageSelectAddresses);
        }

        /// <summary>
        /// Verifies that a DDR4 type byte with unreadable header bytes leaves discovery inconclusive.
        /// </summary>
        [TestMethod]
        public void DDR4SPDWithIdentityReadErrorsRemainsInconclusive()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelI801)
            {
                FailSPDIdentityReads = true,
            };

            rawAccess.SetSPDByte(0x0B, 3);

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);
            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);

            Assert.IsEmpty(rawAccess.ProcessCallPages);
            Assert.IsEmpty(rawAccess.PageSelectAddresses);
        }

        /// <summary>
        /// Verifies that an unrecognized SPD device is not sent a DDR5 page-selection command.
        /// </summary>
        [TestMethod]
        public void NonDDR5SPDDoesNotReceiveDDR5PageSelection()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR4, MemorySMBusControllerType.IntelI801)
            {
                SPDTypeCode = 0,
            };

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var memoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, memoryType);
            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);

            Assert.IsEmpty(rawAccess.ProcessCallPages);
        }

        /// <summary>
        /// Verifies retry behavior after a failed hub-identity read.
        /// </summary>
        [TestMethod]
        public void FailedDDR5HubIdentityReadRemainsInconclusive()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801)
            {
                HubRevision              = 0x10,
                AckDDR4PageSelectForDDR5 = true,
                FailHubIdentityRead      = true,
            };

            var access = new MemorySMBusAccess(rawAccess);

            // Act
            var initialMemoryType = access.GetSystemMemoryType();

            rawAccess.FailHubIdentityRead = false;

            var retriedMemoryType = access.GetSystemMemoryType();

            // Assert
            Assert.AreEqual(MemoryType.Other, initialMemoryType);
            Assert.IsEmpty(rawAccess.PageSelectAddresses);
            Assert.AreEqual(MemoryType.DDR5, retriedMemoryType);
        }

        /// <summary>
        /// Verifies that slot discovery rejects a non-DDR5 device before selecting a DDR5 page.
        /// </summary>
        [TestMethod]
        public void DDR5SlotDiscoveryChecksHubIdentityBeforePageSelection()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ExposeHubIdentity = false;
            rawAccess.ClearHistory();

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                IOReadDelayMilliseconds = 0,
            });

            // Act
            var discovery = reader.DiscoverModuleLocations();

            // Assert
            Assert.IsFalse(discovery.IsComplete);
            Assert.IsEmpty(discovery.Locations);

            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);

            Assert.IsEmpty(rawAccess.ProcessCallPages);
        }

        /// <summary>
        /// Verifies that a throwing hub-identity probe leaves discovery incomplete.
        /// </summary>
        [TestMethod]
        public void DDR5SlotDiscoverySurvivesHubIdentityReadException()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ThrowOnHubIdentityRead = true;
            rawAccess.ClearHistory();

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                IOReadDelayMilliseconds = 0,
            });

            // Act
            var discovery = reader.DiscoverModuleLocations();

            // Assert
            Assert.IsFalse(discovery.IsComplete);

            Assert.IsEmpty(discovery.Locations);

            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);
        }

        /// <summary>
        /// Verifies that a responding page register prevents identity-read errors from removing an existing DIMM.
        /// </summary>
        [TestMethod]
        public void DDR5SlotDiscoveryKeepsReadErrorsInconclusiveWhenPageRegisterResponds()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.FailHubIdentityRead = true;
            rawAccess.IdentityReadFailure = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                SPDDataRetries          = 1,
                IOReadDelayMilliseconds = 0,
            });

            // Act
            var discovery = reader.DiscoverModuleLocations();

            // Assert
            Assert.IsFalse(discovery.IsComplete);

            Assert.IsEmpty(discovery.Locations);
        }

        /// <summary>
        /// Verifies that slot discovery retries a transient hub-identity read failure.
        /// </summary>
        [TestMethod]
        public void DDR5SlotDiscoveryRetriesHubIdentityRead()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.HubIdentityFailuresRemaining = 1;

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                SPDDataRetries          = 2,
                IOReadDelayMilliseconds = 0,
            });

            // Act
            var discovery = reader.DiscoverModuleLocations();

            // Assert
            Assert.IsTrue(discovery.IsComplete);

            Assert.HasCount(1, discovery.Locations);
        }

        /// <summary>
        /// Verifies that DDR5 read uses byte writes for unprotected controller.
        /// </summary>
        [TestMethod]
        public void DDR5ReadUsesByteWritesForUnprotectedController()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ClearHistory();

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0,
                0x50,
                0x7F,
                2,
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None,
                out _, out _));

            // Assert
            Assert.AreEqual(2, rawAccess.NormalDDR5PageWriteCount);
            Assert.AreEqual(0, rawAccess.ProcessCallPages.Count  );
        }

        /// <summary>
        /// Verifies that DDR5 hub register read restores page zero before reading.
        /// </summary>
        [TestMethod]
        public void DDR5HubRegisterReadRestoresPageZeroBeforeReading()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, true);
            var access    = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            Assert.IsTrue(access.TryReadSMBus(
                0,
                0x50,
                0x180,
                1,
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None,
                out _, out _));

            rawAccess.ClearHistory();

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0,
                0x50,
                0,
                2,
                MemorySMBusAccessKind.SPDHubRegister,
                MemorySMBusTransferFlags.None,
                out var data, out _));

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0x51, 0x18 }, data);

            CollectionAssert.AreEqual(new byte[] { 0 }, rawAccess.ProcessCallPages.ToArray());
            Assert.AreEqual(0, rawAccess.SelectedPage);
        }

        /// <summary>
        /// Verifies that invalid SPD5118 ranges are rejected before selecting a page or transferring data.
        /// </summary>
        /// <param name="hasSPDWriteProtection">Whether normal page writes are blocked by the controller.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DDR5Transfers_RejectRangesBeyondEightPages(bool hasSPDWriteProtection)
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, hasSPDWriteProtection);
            var access = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ClearHistory();

            // Act
            Assert.IsFalse(access.TryReadSMBus(0, 0x50, 1024, 1, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out _));

            Assert.IsFalse(access.TryReadSPDBlock(0, 0x50, 1023, 2, MemorySMBusTransferFlags.None, 32, 0, out _, out _));
            Assert.IsFalse(access.TryReadSPDBlock(0, 0x50, 0, 2048, MemorySMBusTransferFlags.None, 32, 0, out _, out _));

            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 1024, new byte[] { 1 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 1023, new byte[] { 1, 2 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));

            // Assert
            Assert.AreEqual(0, rawAccess.NormalDDR5PageWriteCount);
            Assert.AreEqual(0, rawAccess.ProcessCallPages.Count);
            Assert.AreEqual(0, rawAccess.SPDReadCommands.Count);
            Assert.AreEqual(0, rawAccess.SPDWriteCommands.Count);
        }

        /// <summary>
        /// Verifies that each independent SPD or hub request selects its page again after another request.
        /// </summary>
        /// <param name="hasSPDWriteProtection">Whether normal page writes are blocked by the controller.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DDR5Transfers_ReselectPagesBetweenSPDAndHubReads(bool hasSPDWriteProtection)
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, hasSPDWriteProtection);
            var access = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            foreach (var offset in new ushort[] { 0x180, 0x3FF, 0x180 })
            {
                // Act
                Assert.IsTrue(access.TryReadSMBus(
                    0, 0x50, offset, 1, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out var SPD, out _));

                // Assert
                Assert.AreEqual((byte)offset, SPD[0]);
                Assert.AreEqual(offset / 128, rawAccess.SelectedPage);

                // Act
                Assert.IsTrue(access.TryReadSMBus(
                    0, 0x50, 0x05, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out var capability, out _));

                // Assert
                Assert.AreEqual(0x02, capability[0]);
                Assert.AreEqual(0, rawAccess.SelectedPage);
            }
        }

        /// <summary>
        /// Verifies that a page-selection failure prevents reading stale registers and the next request can recover.
        /// </summary>
        [TestMethod]
        public void DDR5HubRegisterRead_FailedPageSelectionDoesNotReadStaleRegisters()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access = new MemorySMBusAccess(rawAccess);

            Assert.IsTrue(access.TryReadSMBus(
                0, 0x50, 0x180, 1, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out _));

            rawAccess.ClearHistory();

            rawAccess.RejectNormalDDR5PageWrite  = true;
            rawAccess.RejectProcessCallPageWrite = true;

            // Act
            Assert.IsFalse(access.TryReadSMBus(
                0, 0x50, 0x05, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out var data, out _));

            // Assert
            Assert.AreEqual(0, data.Length);
            Assert.AreEqual(0, rawAccess.HubRegisterReadCount);

            // Act
            rawAccess.RejectNormalDDR5PageWrite = false;
            Assert.IsTrue(access.TryReadSMBus(
                0, 0x50, 0x05, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out data, out _));

            // Assert
            Assert.AreEqual(0x02, data[0]);
            Assert.AreEqual(0, rawAccess.SelectedPage);
        }

        /// <summary>
        /// Verifies that writes crossing an SPD page boundary select both pages and subsequent hub reads restore zero.
        /// </summary>
        [TestMethod]
        public void DDR5Write_SplitsAtPageBoundaryAndHubReadRestoresPageZero()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ClearHistory();

            // Act
            Assert.IsTrue(access.TryWriteSMBus(
                0, 0x50, 127, new byte[] { 1, 2 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));

            // Assert
            CollectionAssert.AreEqual(new ushort[] { 0xFF, 0x80 }, rawAccess.SPDWriteCommands.ToArray());
            Assert.AreEqual(2, rawAccess.NormalDDR5PageWriteCount);
            Assert.AreEqual(1, rawAccess.SelectedPage);

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0, 0x50, 0x05, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out var capability, out _));

            // Assert
            Assert.AreEqual(0x02, capability[0]);
            Assert.AreEqual(0, rawAccess.SelectedPage);
        }

        /// <summary>
        /// Verifies the process-call fallback when ordinary page writes are rejected after discovery.
        /// </summary>
        [TestMethod]
        public void DDR5PageSelection_RejectedByteWriteFallsBackToProcessCall()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.ClearHistory();
            rawAccess.RejectNormalDDR5PageWrite = true;

            // Act
            Assert.IsTrue(access.TryReadSMBus(
                0, 0x50, 0x380, 1, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out _));
            Assert.IsTrue(access.TryReadSMBus(
                0, 0x50, 0x05, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out var capability, out _));

            // Assert
            CollectionAssert.AreEqual(new byte[] { 7, 0 }, rawAccess.ProcessCallPages.ToArray());
            Assert.AreEqual(0x02, capability[0]);
        }

        /// <summary>
        /// Verifies that an interrupted full dump restores page zero before subsequent thermal probing.
        /// </summary>
        /// <param name="throwOnFailure">Whether the simulated SPD read reports failure through an exception.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DDR5DumpSPD_FailedReadRestoresPageZero(bool throwOnFailure)
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var access = new MemorySMBusAccess(rawAccess);

            Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());

            rawAccess.SPDReadFailurePage = 3;
            rawAccess.ThrowOnSPDReadFailure = throwOnFailure;

            var reader = new DDR5MemoryModuleReader(access, new MemoryReaderOptions
            {
                IOReadDelayMilliseconds = 0,
                SPDDataRetries          = 1,
                SPDConfigurationRetries = 1,
            });

            var location = new MemoryModuleLocation(0, 0, 0x50, null, 0x50);

            // Act
            if (throwOnFailure)
            {
                Assert.ThrowsExactly<IOException>(() => reader.DumpSPD(location));
            }
            else
            {
                Assert.AreEqual(0, reader.DumpSPD(location).Length);
            }

            // Assert
            Assert.AreEqual(0, rawAccess.SelectedPage);

            Assert.IsTrue(reader.ProbeThermalSensor(location).HasThermalSensor == true);
        }

        /// <summary>
        /// Verifies that separate readers cannot interleave page selection and data transfers.
        /// </summary>
        [TestMethod]
        public void DDR5_ConcurrentSPDAndHubReadsUseCorrectPages()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, true);
            var accesses = new[] { new MemorySMBusAccess(rawAccess), new MemorySMBusAccess(rawAccess) };

            foreach (var access in accesses)
            {
                Assert.AreEqual(MemoryType.DDR5, access.GetSystemMemoryType());
            }

            // Act
            Parallel.For(0, 64, iteration =>
            {
                var access = accesses[iteration % accesses.Length];
                var offset = (ushort)(0x170 + iteration);

                // Assert each read during concurrent page selection.
                Assert.IsTrue(access.TryReadSPDBlock(
                    0, 0x50, offset, 64, MemorySMBusTransferFlags.None, 32, 0, out var SPD, out _));

                CollectionAssert.AreEqual(
                    Enumerable.Range(offset, 64).Select(value => (byte)value).ToArray(), SPD);

                Assert.IsTrue(access.TryReadSMBus(
                    0, 0x50, 0x05, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out var capability, out _));

                Assert.AreEqual(0x02, capability[0]);
            });
        }

        /// <summary>
        /// Verifies transfer validation and direct peripheral routing.
        /// </summary>
        [TestMethod]
        public void InvalidAndPeripheralTransfers_AreHandledWithoutPartialResults()
        {
            // Arrange
            var rawAccess = new TestRawAccess(MemoryType.DDR3, MemorySMBusControllerType.IntelI801);
            var access    = new MemorySMBusAccess(rawAccess);

            // Act
            Assert.IsFalse(access.TryReadSMBus(0, 0x50, 0, 0, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out _));
            Assert.IsFalse(access.TryReadSMBus(0, 0x50, 0, 33, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out _));
            Assert.IsFalse(access.TryReadSMBus(0, 0x50, 0, 1, (MemorySMBusAccessKind)99, MemorySMBusTransferFlags.None, out _, out _));
            Assert.IsFalse(access.TryReadSMBus(0, 0x50, 0, 1, MemorySMBusAccessKind.SPDHubRegister, MemorySMBusTransferFlags.None, out _, out _));

            Assert.IsFalse(access.TryReadSPDBlock(0, 0x40, 0, 1, MemorySMBusTransferFlags.None, 32, 0, out _, out _));
            Assert.IsFalse(access.TryReadSPDBlock(0, 0x50, 255, 2, MemorySMBusTransferFlags.None, 32, 0, out _, out _));
            Assert.IsFalse(access.TryReadSPDBlock(0, 0x50, 0, 3, MemorySMBusTransferFlags.WordSwap, 32, 0, out _, out _));

            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 0, null, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 0, Array.Empty<byte>(), MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 0, new byte[33], MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 0, new byte[] { 1 }, (MemorySMBusAccessKind)99, MemorySMBusTransferFlags.None, out _));
            Assert.IsFalse(access.TryWriteSMBus(0, 0x50, 255, new byte[] { 1, 2 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));

            Assert.IsTrue(access.TryReadSMBus(0, 0x50, 0, 2, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.WordSwap, out var word, out _));

            // Assert
            CollectionAssert.AreEqual(new byte[] { 1, 0 }, word);

            Assert.IsTrue(access.TryWriteSMBus(0, 0x50, 4, new byte[] { 1, 2 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.WordSwap, out _));
            Assert.IsTrue(access.TryReadSMBus(0, 0x40, 0, 1, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out _));
            Assert.IsTrue(access.TryWriteSMBus(0, 0x40, 0, new byte[] { 1 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
        }

        /// <summary>
        /// Verifies every supported SPD layout and failed page or chunk transfer behavior.
        /// </summary>
        [TestMethod]
        public void SPDTransfers_AllLayoutsAndFailures_AreHandled()
        {
            // Arrange
            var memoryTypes = new[] { MemoryType.DDR3, MemoryType.DDR4, MemoryType.DDR5 };

            // Act
            foreach (var memoryType in memoryTypes)
            {
                var rawAccess = new TestRawAccess(memoryType, MemorySMBusControllerType.IntelI801);
                var access    = new MemorySMBusAccess(rawAccess);

                // Assert
                Assert.AreEqual(memoryType, access.GetSystemMemoryType());

                Assert.IsTrue(access.TryReadSPDBlock(0, 0x50, 0, 2, MemorySMBusTransferFlags.None, 0, -1, out var data, out _));
                Assert.AreEqual(2, data.Length);

                Assert.IsTrue(access.TryWriteSMBus(0, 0x50, 0, new byte[] { 0xAA }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
            }

            var failingRaw    = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801);
            var failingAccess = new MemorySMBusAccess(failingRaw);

            Assert.AreEqual(MemoryType.DDR5, failingAccess.GetSystemMemoryType());

            failingRaw.RejectNormalDDR5PageWrite  = true;
            failingRaw.RejectProcessCallPageWrite = true;

            Assert.IsFalse(failingAccess.TryReadSPDBlock(0, 0x50, 128, 1, MemorySMBusTransferFlags.None, 32, 0, out _, out _));
            Assert.IsFalse(failingAccess.TryWriteSMBus(0, 0x50, 128, new byte[] { 1 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));
        }

        /// <summary>
        /// Verifies the concrete driver-backed raw adapter for enumeration, reads, writes, and input validation.
        /// </summary>
        [TestMethod]
        public void DriverBackedRawAccess_RoutesTransfersToDriverDevice()
        {
            // Arrange
            using var exclusiveAccess = AcquireDriverBackedTestAccess();

            using var backend = new SMBusBackend();

            using var device = new DriverDevice(backend);

            var access = new DriverSMBusAccess(device);

            // Act
            var enumerated = access.TryGetSMBusControllers(out var controllers, out var discoveryFailure);

            // Assert
            Assert.IsTrue(enumerated, discoveryFailure?.ToString());

            Assert.AreEqual(0, controllers.Count);

            Assert.IsTrue(access.TryReadSMBus(0, 0x40, 2, 2, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out var data, out _));
            CollectionAssert.AreEqual(new byte[] { 0xA5, 0x5A }, data);

            Assert.IsTrue(access.TryWriteSMBus(0, 0x40, 2, new byte[] { 1, 2 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));

            Assert.IsFalse(access.TryWriteSMBus(0, 0x40, 2, null, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _));

            backend.Succeed = false;

            Assert.IsFalse(access.TryReadSMBus(0, 0x40, 2, 2, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out _, out var readError));
            Assert.IsFalse(access.TryWriteSMBus(0, 0x40, 2, new byte[] { 1 }, MemorySMBusAccessKind.Default, MemorySMBusTransferFlags.None, out var writeError));

            // Assert
            Assert.AreEqual(5, readError .IoctlFailure?.NativeErrorCode);
            Assert.AreEqual(5, writeError.IoctlFailure?.NativeErrorCode);
        }

        /// <summary>
        /// Verifies that the driver transport submits a one-byte receive byte packet.
        /// </summary>
        [TestMethod]
        public void DriverBackedReceiveByteUsesItsOwnReadProtocol()
        {
            // Arrange
            using var exclusiveAccess = AcquireDriverBackedTestAccess();
            using var backend = new SMBusBackend();
            using var device  = new DriverDevice(backend);

            var transport = (IMemorySMBusReceiveByteTransport)new DriverMemorySMBusTransport(device);

            // Act
            var received = transport.TryReceiveByte(0, 0x36, out var value, out var error);

            // Assert
            Assert.IsTrue(received);

            Assert.AreEqual((byte)0xA5, value);
            Assert.AreEqual(MemoryAccessErrorKind.None, error.Kind);
        }

        /// <summary>
        /// Verifies that the concrete driver transport restores the hub register page after a full SPD dump.
        /// </summary>
        /// <param name="hasSPDWriteProtection">Whether normal page writes are blocked by the controller.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DriverBackedDDR5_PagedSPDDumpPreservesTemperatureAccess(bool hasSPDWriteProtection)
        {
            // Arrange
            using var exclusiveAccess = AcquireDriverBackedTestAccess();

            var rawAccess = new TestRawAccess(MemoryType.DDR5, MemorySMBusControllerType.IntelI801, hasSPDWriteProtection);

            using var device = new DriverDevice(new PagedDDR5Backend(rawAccess));

            var access = new DriverSMBusAccess(device);

            var reader = new DDR5MemoryModuleReader(access, new MemoryReaderOptions
            {
                IOReadDelayMilliseconds = 0,
                SPDConfigurationRetries = 1,
                SPDThermalSensorRetries = 1,
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.Disabled,
            });

            var location = new MemoryModuleLocation(0, 0, 0x50, null, 0x50);

            // Act
            var SPD = reader.DumpSPD(location);
            var probe = reader.ProbeThermalSensor(location);
            var telemetry = reader.ReadVolatileData(location.WithThermalSensorProbe(probe));

            // Assert
            Assert.AreEqual(1024, SPD.Length);

            Assert.IsTrue(probe.HasThermalSensor == true);
            Assert.IsTrue(probe.ThermalSensorEnabled == true);

            Assert.AreEqual(32.0, telemetry.TemperatureCelsius);
            Assert.AreEqual(0, rawAccess.SelectedPage);
        }

        #endregion

        #region Private

        /// <summary>
        /// Acquires the shared SMBus lock for a test that uses the real driver adapter.
        /// </summary>
        /// <returns>The guard that releases the test's outer SMBus lock.</returns>
        /// <exception cref="TimeoutException">The shared lock was unavailable across the acquisition attempts.</exception>
        private static IDisposable AcquireDriverBackedTestAccess()
        {
            const int maximumAttempts = 5;

            // Allow another process's short SMBus lock fixture to finish; nested adapter calls reuse this thread's ownership.
            for (int attempt = 1; ; ++attempt)
            {
                try
                {
                    return DriverHardwareAccessMutexes.AcquireSMBusAccess();
                }
                catch (TimeoutException) when (attempt < maximumAttempts)
                {
                }
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test raw access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestRawAccess : IMemorySMBusTransport
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestRawAccess"/> class.
            /// </summary>
            /// <param name="memoryType">The memory type used by the operation.</param>
            /// <param name="controllerType">The controller type used by the operation.</param>
            /// <param name="hasSPDWriteProtection">The has SPD write protection used by the operation.</param>
            /// <param name="maximumTransferLength">The maximum transfer length used by the operation.</param>
            /// <param name="initialSelectedPage">The page selected before the first simulated access.</param>
            /// <param name="SPDAddress">The address of the simulated SPD device.</param>
            public TestRawAccess(
                MemoryType memoryType,
                MemorySMBusControllerType controllerType,
                bool hasSPDWriteProtection = false,
                ushort maximumTransferLength = 32,
                byte initialSelectedPage = 0,
                ushort SPDAddress = 0x50)
            {
                _memoryType            = memoryType;
                _hasSPDWriteProtection = hasSPDWriteProtection;
                _SPDAddress            = SPDAddress;
                SelectedPage           = initialSelectedPage;

                _controllers = new[]
                {
                    new MemorySMBusController
                    {
                        Type                   = controllerType,
                        Index                  = 0,
                        IsEnabled              = true,
                        HasSPDWriteProtection  = hasSPDWriteProtection,
                        MaximumTransferLength  = maximumTransferLength,
                    },
                };

                var spdLength = memoryType switch
                {
                    MemoryType.DDR5 => 1024,
                    MemoryType.DDR4 => 512,
                    _               => 256,
                };

                _SPD = new byte[spdLength];

                for (int index = 0; index < _SPD.Length; ++index)
                {
                    _SPD[index] = (byte)index;
                }

                if (memoryType == MemoryType.DDR4)
                {
                    _SPD[0] = 0x23;
                    _SPD[1] = 0x12;
                }

                _SPD[2] = memoryType switch
                {
                    MemoryType.DDR3 => (byte)11,
                    MemoryType.DDR4 => (byte)12,
                    _               => (byte)18,
                };
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known controllers entries used by this component.
            /// </summary>
            private readonly IReadOnlyList<MemorySMBusController> _controllers;

            /// <summary>
            /// Stores the memory type state associated with this instance.
            /// </summary>
            private readonly MemoryType                           _memoryType;

            /// <summary>
            /// Stores the has SPD write protection state associated with this instance.
            /// </summary>
            private readonly bool                                 _hasSPDWriteProtection;

            /// <summary>
            /// Stores the SMBus address of the simulated SPD device.
            /// </summary>
            private readonly ushort                               _SPDAddress;

            /// <summary>
            /// Stores the known SPD entries used by this component.
            /// </summary>
            private readonly byte[]                               _SPD;

            /// <summary>
            /// Serializes multi-step page selection and transfer sequences in the simulated transport.
            /// </summary>
            private readonly object                               _exclusiveAccessLock = new();

            /// <summary>
            /// Tracks whether the simulated hub page register has been read.
            /// </summary>
            private bool                                          _hubPageRead;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets whether acquiring the simulated bus throws a timeout.
            /// </summary>
            public bool FailExclusiveAccess { get; set; }

            /// <summary>
            /// Gets the page select addresses associated with this instance.
            /// </summary>
            public List<ushort> PageSelectAddresses { get; } = new();

            /// <summary>
            /// Gets or sets whether simulated writes to SPA0 or SPA1 return a missing-device error.
            /// </summary>
            public bool NackDDR4PageSelect { get; set; }

            /// <summary>
            /// Gets the process call pages associated with this instance.
            /// </summary>
            public List<byte> ProcessCallPages { get; } = new();

            /// <summary>
            /// Gets the SPD read commands associated with this instance.
            /// </summary>
            public List<ushort> SPDReadCommands { get; } = new();

            /// <summary>
            /// Gets the SPD read lengths associated with this instance.
            /// </summary>
            public List<ushort> SPDReadLengths { get; } = new();

            /// <summary>
            /// Gets or sets the normal DDR5 page write count.
            /// </summary>
            public int NormalDDR5PageWriteCount { get; private set; }

            /// <summary>
            /// Gets or sets the selected page.
            /// </summary>
            public byte SelectedPage { get; private set; }

            /// <summary>
            /// Gets the number of hub-register reads attempted by the test transport.
            /// </summary>
            public int HubRegisterReadCount { get; private set; }

            /// <summary>
            /// Gets the SPD write commands issued by the test.
            /// </summary>
            public List<ushort> SPDWriteCommands { get; } = new();

            /// <summary>
            /// Gets or sets the SPD page whose reads should fail.
            /// </summary>
            public byte? SPDReadFailurePage { get; set; }

            /// <summary>
            /// Gets or sets whether a simulated SPD read failure throws an exception.
            /// </summary>
            public bool ThrowOnSPDReadFailure { get; set; }

            /// <summary>
            /// Gets or sets whether normal DDR5 page writes are rejected.
            /// </summary>
            public bool RejectNormalDDR5PageWrite { get; set; }

            /// <summary>
            /// Gets or sets whether DDR5 process-call page writes are rejected.
            /// </summary>
            public bool RejectProcessCallPageWrite { get; set; }

            /// <summary>
            /// Gets or sets the revision exposed by the simulated DDR5 SPD hub.
            /// </summary>
            public byte HubRevision { get; set; }

            /// <summary>
            /// Gets or sets whether the DDR4 page-select address acknowledges on a DDR5 system.
            /// </summary>
            public bool AckDDR4PageSelectForDDR5 { get; set; }

            /// <summary>
            /// Gets or sets whether the SPD hub identity registers reject reads.
            /// </summary>
            public bool FailHubIdentityRead { get; set; }

            /// <summary>
            /// Gets or sets the error reported by a simulated failed hub identity read.
            /// </summary>
            public MemoryAccessError IdentityReadFailure { get; set; }

            /// <summary>
            /// Gets or sets whether SPD identity reads fail regardless of the memory generation.
            /// </summary>
            public bool FailSPDIdentityReads { get; set; }

            /// <summary>
            /// Gets or sets whether hub identity reads fail until the page register has been read.
            /// </summary>
            public bool FailHubIdentityReadUntilPageRead { get; set; }

            /// <summary>
            /// Gets or sets whether a nonzero page triggers hub identity failures.
            /// </summary>
            public bool FailHubIdentityReadOnNonzeroPage { get; set; }

            /// <summary>
            /// Gets or sets whether reading the SPD hub identity throws a transport exception.
            /// </summary>
            public bool ThrowOnHubIdentityRead { get; set; }

            /// <summary>
            /// Gets or sets the number of simulated transient SPD hub identity failures.
            /// </summary>
            public int HubIdentityFailuresRemaining { get; set; }

            /// <summary>
            /// Gets or sets whether the simulated device reports the SPD5118 hub identity.
            /// </summary>
            public bool ExposeHubIdentity { get; set; } = true;

            /// <summary>
            /// Gets or sets the memory type byte in the simulated SPD EEPROM.
            /// </summary>
            public byte SPDTypeCode
            {
                get => _SPD[2];
                set => _SPD[2] = value;
            }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IDisposable AcquireExclusiveAccess()
            {
                if (FailExclusiveAccess)
                {
                    throw new TimeoutException("Simulated bus contention.");
                }

                Monitor.Enter(_exclusiveAccessLock);

                return new MonitorGuard(_exclusiveAccessLock);
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure     = null;
                controllers = _controllers;

                return true;
            }

            /// <inheritdoc/>
            public bool TryRead(
                uint controllerIndex,
                ushort address,
                ushort command,
                ushort length,
                MemorySMBusTransferFlags flags,
                out byte[] data,
                out MemoryAccessError error)
            {
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (controllerIndex != 0
                 || flags != MemorySMBusTransferFlags.None)
                {
                    return false;
                }

                if (address == 0x40)
                {
                    data = new byte[length];

                    return true;
                }

                if (address != _SPDAddress)
                {
                    return false;
                }

                if (FailSPDIdentityReads && command <= 1)
                {
                    return false;
                }

                if (_memoryType == MemoryType.DDR5 && command < 0x80)
                {
                    ++HubRegisterReadCount;

                    if (command == 0x0B)
                    {
                        _hubPageRead = true;
                    }

                    if (command <= 1
                     && ((FailHubIdentityReadUntilPageRead && !_hubPageRead)
                      || (FailHubIdentityReadOnNonzeroPage && SelectedPage != 0)))
                    {
                        return false;
                    }

                    if (ThrowOnHubIdentityRead && command <= 1)
                    {
                        throw new IOException("Simulated hub identity read failure.");
                    }

                    if (HubIdentityFailuresRemaining > 0 && command <= 1)
                    {
                        --HubIdentityFailuresRemaining;
                        return false;
                    }

                    if (FailHubIdentityRead && command <= 1)
                    {
                        error = IdentityReadFailure;

                        return false;
                    }

                    var hubRegisters = new byte[128];

                    // MR11 remains readable when another hub page hides the identity registers.
                    hubRegisters[0x0B] = SelectedPage;

                    // Raw I2C accesses expose hub registers on register page zero only.
                    if (SelectedPage == 0 && ExposeHubIdentity)
                    {
                        hubRegisters[0]    = 0x51;
                        hubRegisters[1]    = 0x18;
                        hubRegisters[2]    = HubRevision;
                        hubRegisters[0x05] = 0x02;
                        hubRegisters[0x32] = 0x02; // 32°C in MR49:MR50.
                    }

                    if (command + length > hubRegisters.Length)
                    {
                        return false;
                    }

                    data = new byte[length];

                    Array.Copy(hubRegisters, command, data, 0, length);

                    return true;
                }

                var offset = _memoryType switch
                {
                    MemoryType.DDR5 => SelectedPage * 128 + command - 0x80,
                    MemoryType.DDR4 => SelectedPage * 256 + command,
                    _               => command,
                };

                if (offset < 0 || offset + length > _SPD.Length)
                {
                    return false;
                }

                if (SPDReadFailurePage.HasValue && SelectedPage == SPDReadFailurePage.Value)
                {
                    if (ThrowOnSPDReadFailure)
                    {
                        throw new IOException("Simulated interrupted SPD read.");
                    }

                    return false;
                }

                SPDReadCommands.Add(command);
                SPDReadLengths.Add(length);

                data = new byte[length];

                Array.Copy(_SPD, offset, data, 0, length);

                return true;
            }

            /// <inheritdoc/>
            public bool TryWrite(
                uint controllerIndex,
                ushort address,
                ushort command,
                byte[] data,
                MemorySMBusTransferAccessKind accessKind,
                MemorySMBusTransferFlags flags,
                out MemoryAccessError error)
            {
                error = MemoryAccessError.None;

                if (controllerIndex != 0
                 || data == null
                 || flags != MemorySMBusTransferFlags.None)
                {
                    return false;
                }

                if (address == 0x36 || address == 0x37)
                {
                    if (NackDDR4PageSelect)
                    {
                        error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing);

                        return false;
                    }

                    if (_memoryType != MemoryType.DDR4
                     && !(_memoryType == MemoryType.DDR5 && AckDDR4PageSelectForDDR5))
                    {
                        return false;
                    }

                    SelectedPage = (byte)(address - 0x36);
                    PageSelectAddresses.Add(address);

                    return true;
                }

                if (address != _SPDAddress)
                {
                    return address == 0x40;
                }

                if (command != 0x0B)
                {
                    SPDWriteCommands.Add(command);
                    return accessKind == MemorySMBusTransferAccessKind.Default;
                }

                if (accessKind == MemorySMBusTransferAccessKind.Default && data.Length == 1)
                {
                    ++NormalDDR5PageWriteCount;

                    if (_hasSPDWriteProtection || RejectNormalDDR5PageWrite)
                    {
                        return false;
                    }

                    SelectedPage = data[0];

                    return true;
                }

                if (accessKind == MemorySMBusTransferAccessKind.ProcessCallRead && data.Length == 2)
                {
                    if (RejectProcessCallPageWrite)
                    {
                        return false;
                    }

                    SelectedPage = data[0];
                    ProcessCallPages.Add(data[0]);

                    return true;
                }

                return false;
            }

            /// <summary>
            /// Sets one byte of the simulated SPD data.
            /// </summary>
            /// <param name="offset">The SPD byte offset.</param>
            /// <param name="value">The byte value.</param>
            public void SetSPDByte(int offset, byte value)
            {
                _SPD[offset] = value;
            }

            /// <summary>
            /// Clears the SMBus transaction history. Keeps the selected page.
            /// </summary>
            public void ClearHistory()
            {
                NormalDDR5PageWriteCount = 0;
                HubRegisterReadCount = 0;

                PageSelectAddresses.Clear();
                ProcessCallPages   .Clear();
                SPDReadCommands    .Clear();
                SPDReadLengths     .Clear();
                SPDWriteCommands   .Clear();
            }

            #endregion
        }

        /// <summary>
        /// Releases the simulated transport's exclusive-access lock.
        /// </summary>
        private sealed class MonitorGuard : IDisposable
        {
            #region Constructor

            /// <summary>
            /// Initializes a new guard for an already acquired monitor.
            /// </summary>
            /// <param name="syncRoot">The lock held by the current thread.</param>
            public MonitorGuard(object syncRoot)
            {
                _syncRoot = syncRoot;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the lock released when this guard is disposed.
            /// </summary>
            private readonly object _syncRoot;

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
                Monitor.Exit(_syncRoot);
            }

            #endregion
        }

        /// <summary>
        /// Simulates the driver's raw SMBus ABI, including page-dependent DDR5 hub registers.
        /// </summary>
        private sealed class PagedDDR5Backend : NativeHardwareBackend
        {
            #region Constructor

            /// <summary>
            /// Initializes a driver-backend simulation over the supplied SMBus transport.
            /// </summary>
            /// <param name="access">The page-aware SMBus transport used by the simulation.</param>
            public PagedDDR5Backend(TestRawAccess access)
            {
                _access = access;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the SMBus transport used to execute simulated driver requests.
            /// </summary>
            private readonly TestRawAccess _access;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                bytesReturned = 0;
                errorCode = 0;

                var function = (controlCode >> 2) & 0xFFF;

                if (function == InteropConstants.HAWK_IOCTL_SMBUS_BASE + 1)
                {
                    bytesReturned = (uint)Marshal.SizeOf<SMBusIdentificationResult>();

                    if (outputBuffer != IntPtr.Zero)
                    {
                        _access.TryGetSMBusControllers(out var controllers, out _);

                        var controller = new SMBusIdentificationResult
                        {
                            Descriptor = new SMBusDescriptor
                            {
                                Type = DriverSMBusType.I801_Any,
                                Name = new byte[32],
                            },
                            IsIOEnabled           = true,
                            HasSPDWriteProtection = controllers[0].HasSPDWriteProtection,
                        };

                        Marshal.StructureToPtr(controller, outputBuffer, false);
                    }

                    return true;
                }

                var packet = Marshal.PtrToStructure<SMBusTransferPacket>(inputBuffer);
                var flags = (MemorySMBusTransferFlags)packet.Flags;
                bool succeeded;

                if (function == InteropConstants.HAWK_IOCTL_SMBUS_BASE)
                {
                    succeeded = _access.TryRead(packet.Index, packet.Address, packet.Command, packet.Length, flags, out var data, out _);

                    if (succeeded)
                    {
                        Array.Copy(data, packet.Data, data.Length);

                        Marshal.StructureToPtr(packet, outputBuffer, false);
                        bytesReturned = (uint)Marshal.SizeOf<SMBusTransferPacket>();
                    }
                }
                else
                {
                    var kind = packet.AccessKind == DriverSMBusTransferAccessKind.ProcessCallRead
                        ? MemorySMBusTransferAccessKind.ProcessCallRead
                        : MemorySMBusTransferAccessKind.Default;

                    succeeded = _access.TryWrite(
                        packet.Index, packet.Address, packet.Command, packet.Data.Take(packet.Length).ToArray(),
                        kind, flags, out _);
                }

                errorCode = succeeded ? 0 : 5;

                return succeeded;
            }

            #endregion
        }

        /// <summary>
        /// Simulates a driver backend for direct SMBus read and write routing tests.
        /// </summary>
        private sealed class SMBusBackend : NativeHardwareBackend
        {
            #region Properties

            /// <summary>
            /// Gets or sets whether simulated SMBus requests succeed.
            /// </summary>
            public bool Succeed { get; set; } = true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                bytesReturned = 0;
                errorCode     = 5;

                var packetSize = (uint)Marshal.SizeOf<SMBusTransferPacket>();

                if (inputBufferSize != packetSize || outputBufferSize != packetSize)
                {
                    errorCode = 0;

                    return true;
                }

                if (!Succeed)
                {
                    return false;
                }

                var packet = Marshal.PtrToStructure<SMBusTransferPacket>(inputBuffer);
                var isRead = packet.Data.All(value => value == 0);

                if (isRead)
                {
                    var receivesByte = packet.AccessKind == DriverSMBusTransferAccessKind.ReceiveByte;

                    if (receivesByte && (packet.Length != 1 || packet.Command != 0 || packet.Address != 0x36))
                    {
                        return false;
                    }

                    packet.Length  = (ushort)(receivesByte ? 1 : 2);
                    packet.Data[0] = 0xA5;
                    packet.Data[1] = 0x5A;
                }

                Marshal.StructureToPtr(packet, outputBuffer, false);
                bytesReturned = (uint)Marshal.SizeOf<SMBusTransferPacket>();
                errorCode     = 0;

                return true;
            }
            #endregion
        }

        #endregion
    }
}
