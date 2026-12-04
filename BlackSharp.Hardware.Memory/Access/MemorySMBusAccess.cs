// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Provides driver-independent paging, block-transfer and SPD policy over an SMBus transport.
    /// </summary>
    public class MemorySMBusAccess :
        IMemorySMBusAccess,
        IMemorySMBusWriteAccess,
        IMemorySPDBlockAccess,
        IMemorySPDHubIdentityAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemorySMBusAccess"/> class.
        /// </summary>
        /// <param name="transport">The raw transport used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="transport"/> is <see langword="null"/>.
        /// </exception>
        public MemorySMBusAccess(IMemorySMBusTransport transport)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed SPD address begin value used by this component.
        /// </summary>
        private const ushort SPDAddressBegin = 0x50;

        /// <summary>
        /// Defines the fixed SPD address end value used by this component.
        /// </summary>
        private const ushort SPDAddressEnd = 0x57;

        /// <summary>
        /// Defines the largest transaction currently used by all supported memory transports.
        /// </summary>
        private const ushort MaximumSMBusTransferLength = 32;

        /// <summary>
        /// Defines the byte offset used to locate SPD memory type offset in the native payload.
        /// </summary>
        private const ushort SPDMemoryTypeOffset = 0x02;

        /// <summary>
        /// Identifies the first SPD5118 device-type register.
        /// </summary>
        private const ushort DDR5HubDeviceTypeMostRegister = 0x00;

        /// <summary>
        /// Identifies the second SPD5118 device-type register.
        /// </summary>
        private const ushort DDR5HubDeviceTypeLeastRegister = 0x01;

        /// <summary>
        /// Identifies the first SPD5118 vendor ID register.
        /// </summary>
        private const ushort DDR5HubVendorIDMostRegister = 0x03;

        /// <summary>
        /// Identifies the second SPD5118 vendor ID register.
        /// </summary>
        private const ushort DDR5HubVendorIDLeastRegister = 0x04;

        /// <summary>
        /// Identifies the first byte of the SPD5118 device type.
        /// </summary>
        private const byte DDR5HubDeviceTypeMost = 0x51;

        /// <summary>
        /// Identifies the second byte of the SPD5118 device type.
        /// </summary>
        private const byte DDR5HubDeviceTypeLeast = 0x18;

        /// <summary>
        /// Masks the selected DDR5 SPD hub page in MR11.
        /// </summary>
        private const byte DDR5HubPageMask = 0x07;

        /// <summary>
        /// Defines the expected size of DDR3 SPD length.
        /// </summary>
        private const ushort DDR3SPDLength = 256;

        /// <summary>
        /// Defines the fixed DDR4 page select address value used by this component.
        /// </summary>
        private const ushort DDR4PageSelectAddress = 0x36;

        /// <summary>
        /// Identifies the EE1004 Read Protection Status command for block 3.
        /// </summary>
        private const ushort DDR4ReadProtectionBlock3Address = 0x30;

        /// <summary>
        /// Identifies the SPD size byte on page zero.
        /// </summary>
        private const ushort DDR4SPDSizeOffset = 0x00;

        /// <summary>
        /// Identifies the SPD revision byte on page zero.
        /// </summary>
        private const ushort DDR4SPDRevisionOffset = 0x01;

        /// <summary>
        /// Identifies the manufacturer continuation byte on page one.
        /// </summary>
        private const ushort DDR4ModuleManufacturerContinuationOffset = 0x40;

        /// <summary>
        /// Identifies the manufacturer ID byte on page one.
        /// </summary>
        private const ushort DDR4ModuleManufacturerIDOffset = 0x41;

        /// <summary>
        /// Identifies the first part-number byte on page one.
        /// </summary>
        private const ushort DDR4ModulePartNumberBegin = 0x49;

        /// <summary>
        /// Identifies the last part-number byte on page one.
        /// </summary>
        private const ushort DDR4ModulePartNumberEnd = 0x5C;

        /// <summary>
        /// Defines the expected size of DDR4 SPD length.
        /// </summary>
        private const ushort DDR4SPDLength         = 512;

        /// <summary>
        /// Defines the expected size of DDR4 page length.
        /// </summary>
        private const ushort DDR4PageLength        = 256;

        /// <summary>
        /// Defines the fixed DDR4 page select value value used by this component.
        /// </summary>
        private const byte   DDR4PageSelectValue   = 0xFF;

        /// <summary>
        /// Identifies the hardware register used for DDR5 page select register.
        /// </summary>
        private const ushort DDR5PageSelectRegister = 0x0B;

        /// <summary>
        /// Defines the expected size of DDR5 SPD length.
        /// </summary>
        private const ushort DDR5SPDLength          = 1024;

        /// <summary>
        /// Defines the expected size of DDR5 page length.
        /// </summary>
        private const ushort DDR5PageLength         = 128;

        /// <summary>
        /// Defines the fixed DDR5 EEPROM base value used by this component.
        /// </summary>
        private const ushort DDR5EEPROMBase         = 0x80;

        /// <summary>
        /// Stores the raw access state associated with this instance.
        /// </summary>
        private readonly IMemorySMBusTransport    _transport;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                   _memoryTypeLock = new();

        /// <summary>
        /// Stores the known SPD write protected controller indices entries used by this component.
        /// </summary>
        private readonly HashSet<uint>            _spdWriteProtectedControllerIndices = new();

        /// <summary>
        /// Stores the maximum reliable transaction length for each controller.
        /// </summary>
        private readonly Dictionary<uint, ushort> _maximumTransferLengths = new();

        /// <summary>
        /// Stores the system memory type state associated with this instance.
        /// </summary>
        private MemoryType _systemMemoryType;

        /// <summary>
        /// Stores verified DDR4 addresses on their current controller indices.
        /// </summary>
        private readonly HashSet<SMBusDeviceAddress> _confirmedDDR4Addresses = new();

        /// <summary>
        /// Stores the indices of enabled Skylake DDR4 IMC controllers.
        /// </summary>
        private readonly HashSet<uint> _DDR4IMCControllerIndices = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public MemoryType GetSystemMemoryType()
        {
            try
            {
                return GetSystemMemoryTypeCore();
            }
            catch (TimeoutException)
            {
                return MemoryType.Other;
            }
        }

        /// <inheritdoc/>
        bool IMemorySPDHubIdentityAccess.TryReadDDR5HubDeviceType(
            uint controllerIndex,
            ushort address,
            out bool isDDR5Hub,
            out MemoryAccessError error)
        {
            try
            {
                using (_transport.AcquireExclusiveAccess())
                {
                    return TryReadDDR5HubDeviceType(controllerIndex, address, out isDDR5Hub, out error);
                }
            }
            catch (TimeoutException)
            {
                isDDR5Hub = false;
                error     = new MemoryAccessError(MemoryAccessErrorKind.Timeout);

                return false;
            }
        }

        /// <inheritdoc/>
        public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
        {
            if (!_transport.TryGetSMBusControllers(out controllers, out failure))
            {
                return false;
            }

            // Page-selection policy depends on controller write protection, so retain capabilities from the same
            // transport enumeration returned to the caller.
            RememberControllerCapabilities(controllers);

            return true;
        }

        /// <inheritdoc/>
        public bool TryReadSMBus(
            uint controllerIndex,
            ushort address,
            ushort command,
            ushort length,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out byte[] data,
            out MemoryAccessError error)
        {
            try
            {
                // Enforce the largest transfer supported by the memory policy before selecting a protocol-specific path.
                if (length == 0 || length > MaximumSMBusTransferLength)
                {
                    data  = Array.Empty<byte>();
                    error = MemoryAccessError.None;

                    return false;
                }

                if (accessKind == MemorySMBusAccessKind.SPDHubRegister)
                {
                    // DDR5 hub registers share an address with SPD EEPROM data but occupy a different command window.
                    return TryReadSPDHubRegister(controllerIndex, address, command, length, flags, out data, out error);
                }

                if (accessKind != MemorySMBusAccessKind.Default)
                {
                    data  = Array.Empty<byte>();
                    error = MemoryAccessError.None;

                    return false;
                }

                if (IsSPDAddress(address))
                {
                    // Route standard SPD addresses through generation-aware paging. Direct raw reads would silently wrap
                    // at page boundaries on DDR4 and DDR5.
                    var memoryType = GetSystemMemoryTypeCore();

                    if (memoryType.IsSPDMemoryType())
                    {
                        return TryReadSPDCore(
                            controllerIndex,
                            address,
                            command,
                            length,
                            memoryType,
                            flags,
                            GetMaximumTransferLength(controllerIndex),
                            0,
                            out data,
                            out error);
                    }
                }

                // Non-SPD peripherals retain the command and transfer flags exactly as supplied by their device reader.
                return _transport.TryRead(controllerIndex, address, command, length, flags, out data, out error);
            }
            catch (TimeoutException)
            {
                data  = Array.Empty<byte>();
                error = new MemoryAccessError(MemoryAccessErrorKind.Timeout);

                return false;
            }
        }

        /// <inheritdoc/>
        public bool TryReadSPDBlock(
            uint controllerIndex,
            ushort address,
            ushort offset,
            ushort length,
            MemorySMBusTransferFlags flags,
            ushort maximumTransferLength,
            int interTransferDelayMilliseconds,
            out byte[] data,
            out MemoryAccessError error)
        {
            try
            {
                var memoryType = GetSystemMemoryTypeCore();

                // Block reads are intentionally limited to SPD addresses because this method performs page switching and
                // splits one logical request into several physical transfers.
                if (!IsSPDAddress(address) || !memoryType.IsSPDMemoryType())
                {
                    data  = Array.Empty<byte>();
                    error = MemoryAccessError.None;

                    return false;
                }

                return TryReadSPDCore(
                    controllerIndex,
                    address,
                    offset,
                    length,
                    memoryType,
                    flags,
                    (ushort)Math.Max(
                        1,
                        Math.Min(
                            (int)maximumTransferLength,
                            (int)GetMaximumTransferLength(controllerIndex))),
                    Math.Max(0, interTransferDelayMilliseconds),
                    out data,
                    out error);
            }
            catch (TimeoutException)
            {
                data  = Array.Empty<byte>();
                error = new MemoryAccessError(MemoryAccessErrorKind.Timeout);

                return false;
            }
        }

        /// <inheritdoc/>
        public bool TryWriteSMBus(
            uint controllerIndex,
            ushort address,
            ushort command,
            byte[] data,
            MemorySMBusAccessKind accessKind,
            MemorySMBusTransferFlags flags,
            out MemoryAccessError error)
        {
            try
            {
                error = MemoryAccessError.None;

                if (data == null || data.Length == 0 || data.Length > MaximumSMBusTransferLength)
                {
                    return false;
                }

                if (accessKind != MemorySMBusAccessKind.Default)
                {
                    return false;
                }

                if (IsSPDAddress(address))
                {
                    // SPD writes need the same generation-specific page selection as reads. The lower raw API cannot
                    // infer that an address in 0x50-0x57 is an EEPROM rather than an ordinary SMBus target.
                    var memoryType = GetSystemMemoryTypeCore();

                    if (memoryType.IsSPDMemoryType())
                    {
                        return TryWriteSPD(controllerIndex, address, command, data, memoryType, flags, out error);
                    }
                }

                return _transport.TryWrite(
                    controllerIndex,
                    address,
                    command,
                    data,
                    MemorySMBusTransferAccessKind.Default,
                    flags,
                    out error);
            }
            catch (TimeoutException)
            {
                error = new MemoryAccessError(MemoryAccessErrorKind.Timeout);

                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Detects the system memory type and returns it to the caller.
        /// </summary>
        /// <returns>The detected memory generation, or <see cref="MemoryType.Other"/> when detection is inconclusive.</returns>
        /// <exception cref="TimeoutException">Exclusive SMBus access could not be acquired within its timeout.</exception>
        private MemoryType GetSystemMemoryTypeCore()
        {
            lock (_memoryTypeLock)
            {
                if (_systemMemoryType != MemoryType.Other)
                {
                    // Memory generation is stable for the lifetime of the machine; cache only conclusive detections.
                    return _systemMemoryType;
                }

                // Leave Other uncached so an early firmware-owned bus can be retried on the next request.
                _systemMemoryType = DetectSystemMemoryType();

                return _systemMemoryType;
            }
        }

        /// <summary>
        /// Determines whether controller usable for SPD.
        /// </summary>
        /// <param name="controller">The controller used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsControllerUsableForSPD(MemorySMBusController controller)
        {
            if (!MemorySMBusControllerFilter.IsSPDReadable(controller.Type))
            {
                return false;
            }

            return controller.IsEnabled;
        }

        /// <summary>
        /// Determines whether SPD address.
        /// </summary>
        /// <param name="address">The address used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSPDAddress(ushort address)
        {
            return address >= SPDAddressBegin && address <= SPDAddressEnd;
        }

        /// <summary>
        /// Determines whether supported transfer flags.
        /// </summary>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedTransferFlags(ushort length, MemorySMBusTransferFlags flags)
        {
            // WordSwap is a presentation transform and only makes sense for an exact 16-bit result.
            return flags == MemorySMBusTransferFlags.None
                || (length == sizeof(ushort) && flags == MemorySMBusTransferFlags.WordSwap);
        }

        /// <summary>
        /// Attempts to get SPD layout.
        /// </summary>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <param name="SPDEEPROMSize">When this method returns, contains the SPDEEPROM size result.</param>
        /// <param name="pageSize">When this method returns, contains the page size result.</param>
        /// <param name="EEPROMBase">When this method returns, contains the EEPROM base result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetSPDLayout(
            MemoryType memoryType,
            out ushort SPDEEPROMSize,
            out ushort pageSize,
            out ushort EEPROMBase)
        {
            // Layout values describe the logical EEPROM and the command offset used after page selection.
            switch (memoryType)
            {
                case MemoryType.DDR3:
                {
                    SPDEEPROMSize = DDR3SPDLength;
                    pageSize      = DDR3SPDLength;
                    EEPROMBase    = 0;

                    return true;
                }
                case MemoryType.DDR4:
                {
                    SPDEEPROMSize = DDR4SPDLength;
                    pageSize      = DDR4PageLength;
                    EEPROMBase    = 0;

                    return true;
                }
                case MemoryType.DDR5:
                {
                    // DDR5 data begins above the hub's register window, hence the non-zero EEPROM command base.
                    SPDEEPROMSize = DDR5SPDLength;
                    pageSize      = DDR5PageLength;
                    EEPROMBase    = DDR5EEPROMBase;

                    return true;
                }
                default:
                {
                    SPDEEPROMSize = 0;
                    pageSize      = 0;
                    EEPROMBase    = 0;

                    return false;
                }
            }
        }

        /// <summary>
        /// Detects the installed memory generation from the controller type or SPD data.
        /// </summary>
        /// <returns>The detected generation. Returns <see cref="MemoryType.Other"/> if detection is inconclusive.</returns>
        private MemoryType DetectSystemMemoryType()
        {
            if (!_transport.TryGetSMBusControllers(out var controllers, out _))
            {
                return MemoryType.Other;
            }

            RememberControllerCapabilities(controllers);

            using (_transport.AcquireExclusiveAccess())
            {
                // Scan controllers that support SPD access under the same transfer lock.
                foreach (var controller in controllers)
                {
                    if (!IsControllerUsableForSPD(controller))
                    {
                        continue;
                    }

                    if (controller.Type == MemorySMBusControllerType.IntelSkylakeIMC)
                    {
                        return MemoryType.DDR4;
                    }

                    // Check each SPD address for page-one EEPROM data and the generation-specific identity.
                    for (ushort address = SPDAddressBegin; address <= SPDAddressEnd; ++address)
                    {
                        if (TryRecoverDDR4PageZero(controller.Index, address, out bool possibleUpperPage, out _))
                        {
                            _confirmedDDR4Addresses.Add(new SMBusDeviceAddress(controller.Index, address));

                            return MemoryType.DDR4;
                        }

                        if (possibleUpperPage || !TryReadDDR5HubDeviceType(controller.Index, address, out bool isDDR5Hub, out _))
                        {
                            continue;
                        }

                        if (isDDR5Hub)
                        {
                            if (TrySelectDDR5Page(controller.Index, address, 0, controller.HasSPDWriteProtection, out _)
                             && TryReadMemoryType(controller.Index, address, DDR5EEPROMBase + SPDMemoryTypeOffset) == MemoryType.DDR5)
                            {
                                return MemoryType.DDR5;
                            }

                            continue;
                        }

                        var memoryType = TryReadMemoryType(controller.Index, address, SPDMemoryTypeOffset);
                        if (memoryType == MemoryType.DDR3)
                        {
                            return MemoryType.DDR3;
                        }

                        if (memoryType == MemoryType.DDR4 && TryReadDDR4HeaderFields(controller.Index, address, out _))
                        {
                            _confirmedDDR4Addresses.Add(new SMBusDeviceAddress(controller.Index, address));

                            return MemoryType.DDR4;
                        }
                    }
                }
            }

            return MemoryType.Other;
        }

        /// <summary>
        /// Validates the size and revision fields of a suspected DDR4 header.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SPD device address.</param>
        /// <param name="error">The transfer error if a field could not be read.</param>
        /// <returns><see langword="true"/> when the fields match the DDR4 SPD format.</returns>
        private bool TryReadDDR4HeaderFields(uint controllerIndex, ushort address, out MemoryAccessError error)
        {
            return TryReadSMBusByte(controllerIndex, address, DDR4SPDSizeOffset, out byte size, out error)
                && size is (>= 0x11 and <= 0x12 or >= 0x21 and <= 0x24)
                && TryReadSMBusByte(controllerIndex, address, DDR4SPDRevisionOffset, out byte revision, out error)
                && revision < 0xFF;
        }

        /// <summary>
        /// Recognizes EE1004 upper-page data and verifies the lower SPD header after page selection.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SPD device address.</param>
        /// <param name="possibleUpperPage">Whether upper-page data was found without an acknowledgement from Read Page Address.</param>
        /// <param name="error">The transfer error if page selection or header verification failed.</param>
        /// <returns><see langword="true"/> if page zero displays a DDR4 SPD header after recovery.</returns>
        private bool TryRecoverDDR4PageZero(
            uint controllerIndex,
            ushort address,
            out bool possibleUpperPage,
            out MemoryAccessError error)
        {
            possibleUpperPage = false;
            error = MemoryAccessError.None;

            // The upper EEPROM page can resemble a DDR3 header or DDR5 hub identity on NVDIMMs.
            if (_transport is not IMemorySMBusReceiveByteTransport receiver
             || !receiver.TryReceiveByte(controllerIndex, DDR4ReadProtectionBlock3Address, out _, out _)
             || !HasDDR4ManufacturingData(controllerIndex, address)
             || receiver.TryReceiveByte(controllerIndex, DDR4PageSelectAddress, out _, out var pageError))
            {
                return false;
            }

            possibleUpperPage = true;

            if (pageError.Kind != MemoryAccessErrorKind.DeviceMissing)
            {
                error = pageError;

                return false;
            }

            return TrySelectDDR4Page(controllerIndex, 0, out error, verifyPage: true)
                && TryReadSMBusByte(controllerIndex, address, SPDMemoryTypeOffset, out byte type, out error)
                && SPDDecoderUtilities.ToPortableMemoryType(type) == MemoryType.DDR4
                && TryReadDDR4HeaderFields(controllerIndex, address, out error);
        }

        /// <summary>
        /// Checks for a JEP106 module manufacturer and an ASCII part number at the DDR4 upper-page offsets.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SPD device address.</param>
        /// <returns><see langword="true"/> when the data matches both field formats.</returns>
        private bool HasDDR4ManufacturingData(uint controllerIndex, ushort address)
        {
            if (!TryReadSMBusByte(controllerIndex, address, DDR4ModuleManufacturerContinuationOffset, out byte continuation, out _)
             || !TryReadSMBusByte(controllerIndex, address, DDR4ModuleManufacturerIDOffset, out byte manufacturer, out _)
             || !HasOddParity(continuation)
             || !HasOddParity(manufacturer)
             || (manufacturer & 0x7F) is 0 or 0x7F)
            {
                return false;
            }

            bool hasPartNumber = false;

            // Check each part-number byte for printable ASCII or null padding.
            for (ushort offset = DDR4ModulePartNumberBegin; offset <= DDR4ModulePartNumberEnd; ++offset)
            {
                if (!TryReadSMBusByte(controllerIndex, address, offset, out byte character, out _)
                 || (character != 0 && character is (< 0x20 or > 0x7E)))
                {
                    return false;
                }

                hasPartNumber |= character > 0x20;
            }

            return hasPartNumber;
        }

        /// <summary>
        /// Checks the JEP106 odd-parity bit against the remaining bits.
        /// </summary>
        /// <param name="value">The manufacturer code byte.</param>
        /// <returns><see langword="true"/> when an odd number of bits is set.</returns>
        private static bool HasOddParity(int value)
        {
            value ^= value >> 4;
            value ^= value >> 2;
            value ^= value >> 1;

            return (value & 1) != 0;
        }

        /// <summary>
        /// Confirms that a controller and SPD address support DDR4 access.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SPD device address.</param>
        /// <param name="error">The transfer error if the target could not be checked.</param>
        /// <returns><see langword="true"/> for a DDR4 IMC controller or a verified DDR4 target.</returns>
        private bool CanAccessDDR4Address(uint controllerIndex, ushort address, out MemoryAccessError error)
        {
            lock (_memoryTypeLock)
            {
                error = MemoryAccessError.None;
                var deviceAddress = new SMBusDeviceAddress(controllerIndex, address);

                if (_DDR4IMCControllerIndices.Contains(controllerIndex)
                 || _confirmedDDR4Addresses.Contains(deviceAddress))
                {
                    return true;
                }

                using (_transport.AcquireExclusiveAccess())
                {
                    if (!TryRecoverDDR4PageZero(controllerIndex, address, out bool possibleUpperPage, out error)
                     && (possibleUpperPage
                      || !TryReadSMBusByte(controllerIndex, address, SPDMemoryTypeOffset, out byte type, out error)
                      || SPDDecoderUtilities.ToPortableMemoryType(type) != MemoryType.DDR4
                      || !TryReadDDR4HeaderFields(controllerIndex, address, out error)))
                    {
                        return false;
                    }

                    _confirmedDDR4Addresses.Add(deviceAddress);

                    return true;
                }
            }
        }

        /// <summary>
        /// Reads the SPD5118 device type.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SPD device address.</param>
        /// <param name="isDDR5Hub">Whether both device-type bytes identify a DDR5 hub.</param>
        /// <param name="error">The transport error when the identity could not be read.</param>
        /// <returns><see langword="true"/> when the identity could be determined; otherwise, <see langword="false"/>.</returns>
        private bool TryReadDDR5HubDeviceType(uint controllerIndex, ushort address, out bool isDDR5Hub, out MemoryAccessError error)
        {
            isDDR5Hub = false;
            error     = MemoryAccessError.None;

            var mostRead  = TryReadSMBusByte(controllerIndex, address, DDR5HubDeviceTypeMostRegister , out var most , out var mostError );
            var leastRead = TryReadSMBusByte(controllerIndex, address, DDR5HubDeviceTypeLeastRegister, out var least, out var leastError);

            error = mostRead ? leastError : mostError;

            if (mostRead && leastRead && most == DDR5HubDeviceTypeMost && least == DDR5HubDeviceTypeLeast)
            {
                isDDR5Hub = true;

                return true;
            }

            if ((mostRead  && most  != 0 && most  != DDR5HubDeviceTypeMost)
             || (leastRead && least != 0 && least != DDR5HubDeviceTypeLeast))
            {
                return true;
            }

            // Try to read the page select register to distinguish a DDR5 hub from a DDR4 EEPROM that happens to have the same device-type bytes.
            if (!TryReadSMBusByte(controllerIndex, address, DDR5PageSelectRegister, out var selectedPage, out error))
            {
                return false;
            }

            mostRead  = TryReadSMBusByte(controllerIndex, address, DDR5HubDeviceTypeMostRegister , out most , out mostError );
            leastRead = TryReadSMBusByte(controllerIndex, address, DDR5HubDeviceTypeLeastRegister, out least, out leastError);

            error = mostRead ? leastError : mostError;

            if (mostRead && leastRead && most == DDR5HubDeviceTypeMost && least == DDR5HubDeviceTypeLeast)
            {
                isDDR5Hub = true;

                return true;
            }

            if ((mostRead && most != 0 && most != DDR5HubDeviceTypeMost)
             || (leastRead && least != 0 && least != DDR5HubDeviceTypeLeast)
             || (selectedPage & ~DDR5HubPageMask) != 0)
            {
                return true;
            }

            if ((mostRead && most != 0) || (leastRead && least != 0))
            {
                // Treat a partial nonzero hub signature as inconclusive. Keep the selected page.
                error = NormalizeInconclusiveDeviceError(error);

                return false;
            }

            if ((selectedPage & DDR5HubPageMask) == 0)
            {
                // With page zero already selected, failed identity reads are inconclusive; interpreting MR2
                // as a DDR4 type here could mistake an unreadable DDR5 hub revision for SPD data.
                if (mostRead && leastRead
                 && (TryReadMemoryType(controllerIndex, address, SPDMemoryTypeOffset) is MemoryType.DDR3 or MemoryType.DDR4))
                {
                    return true;
                }

                error = NormalizeInconclusiveDeviceError(error);

                return false;
            }

            // A DDR4 EEPROM can also contain a small value at offset 0x0B. Require its type byte and
            // the other hub registers to be compatible with a hidden DDR5 identity before writing MR11.
            if (TryReadMemoryType(controllerIndex, address, SPDMemoryTypeOffset) is MemoryType.DDR3 or MemoryType.DDR4)
            {
                return true;
            }

            var vendorMostRead  = TryReadSMBusByte(controllerIndex, address, DDR5HubVendorIDMostRegister , out var vendorMost , out var vendorMostError );
            var vendorLeastRead = TryReadSMBusByte(controllerIndex, address, DDR5HubVendorIDLeastRegister, out var vendorLeast, out var vendorLeastError);

            if ((vendorMostRead  && vendorMost  != 0)
             || (vendorLeastRead && vendorLeast != 0))
            {
                return true;
            }

            if (!vendorMostRead && !vendorLeastRead)
            {
                error = NormalizeInconclusiveDeviceError(vendorMostError.Kind != MemoryAccessErrorKind.None ? vendorMostError : vendorLeastError);

                return false;
            }

            bool pageSelected = false;

            try
            {
                if (!TrySelectDDR5Page(controllerIndex, address, 0, IsSPDWriteProtected(controllerIndex), out error))
                {
                    error = NormalizeInconclusiveDeviceError(error);

                    return false;
                }

                pageSelected = true;

                mostRead  = TryReadSMBusByte(controllerIndex, address, DDR5HubDeviceTypeMostRegister , out most , out mostError );
                leastRead = TryReadSMBusByte(controllerIndex, address, DDR5HubDeviceTypeLeastRegister, out least, out leastError);

                error = mostRead ? leastError : mostError;

                isDDR5Hub = mostRead && leastRead && most == DDR5HubDeviceTypeMost && least == DDR5HubDeviceTypeLeast;

                if (!mostRead || !leastRead)
                {
                    error = NormalizeInconclusiveDeviceError(error);
                }

                return mostRead && leastRead;
            }
            finally
            {
                if (pageSelected && !isDDR5Hub)
                {
                    TrySelectDDR5Page(controllerIndex, address, selectedPage, IsSPDWriteProtected(controllerIndex), out _);
                }
            }
        }

        /// <summary>
        /// Converts <see cref="MemoryAccessErrorKind.DeviceMissing"/> to <see cref="MemoryAccessErrorKind.TransportFailure"/>.
        /// </summary>
        /// <param name="error">The SMBus operation error.</param>
        /// <returns>The original error for all other kinds. A converted error retains the native code and IOCTL failure.</returns>
        private static MemoryAccessError NormalizeInconclusiveDeviceError(MemoryAccessError error)
        {
            return error.Kind == MemoryAccessErrorKind.DeviceMissing
                 ? new MemoryAccessError(MemoryAccessErrorKind.TransportFailure, error.NativeCode, error.IoctlFailure)
                 : error;
        }

        /// <summary>
        /// Reads one byte at an SMBus command offset.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="address">The SMBus device address.</param>
        /// <param name="register">The command offset.</param>
        /// <param name="value">The byte value when the read succeeds.</param>
        /// <param name="error">The transport error if the read fails.</param>
        /// <returns><see langword="true"/> when one byte was read; otherwise, <see langword="false"/>.</returns>
        private bool TryReadSMBusByte(uint controllerIndex, ushort address, ushort register, out byte value, out MemoryAccessError error)
        {
            value = 0;

            if (!_transport.TryRead(
                controllerIndex,
                address,
                register,
                sizeof(byte),
                MemorySMBusTransferFlags.None,
                out var data,
                out error)
             || data.Length < sizeof(byte))
            {
                return false;
            }

            value = data[0];

            return true;
        }

        /// <summary>
        /// Attempts to read memory type.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The value produced by try read memory type.</returns>
        private MemoryType TryReadMemoryType(uint controllerIndex, ushort address, ushort command)
        {
            if (!_transport.TryRead(
                controllerIndex,
                address,
                command,
                sizeof(byte),
                MemorySMBusTransferFlags.None,
                out var data,
                out _)
             || data.Length < sizeof(byte))
            {
                return MemoryType.Other;
            }

            return SPDDecoderUtilities.ToPortableMemoryType(data[0]);
        }

        /// <summary>
        /// Replaces the controller capability snapshot and clears SPD address confirmations.
        /// </summary>
        /// <param name="controllers">The controller descriptors returned by the current transport.</param>
        private void RememberControllerCapabilities(IReadOnlyList<MemorySMBusController> controllers)
        {
            lock (_memoryTypeLock)
            {
                // Replace the snapshot rather than accumulating indices because transport enumeration order and index
                // assignment can change after reinitialization.
                _spdWriteProtectedControllerIndices.Clear();
                _maximumTransferLengths.Clear();
                _confirmedDDR4Addresses.Clear();
                _DDR4IMCControllerIndices.Clear();

                // Record SPD capabilities for each current controller index.
                foreach (var controller in controllers)
                {
                    if (controller.Type == MemorySMBusControllerType.IntelSkylakeIMC && IsControllerUsableForSPD(controller))
                    {
                        _DDR4IMCControllerIndices.Add(controller.Index);
                    }

                    if (controller.HasSPDWriteProtection)
                    {
                        _spdWriteProtectedControllerIndices.Add(controller.Index);
                    }

                    _maximumTransferLengths[controller.Index] =
                        controller.MaximumTransferLength == 0
                            ? (ushort)1
                            : (ushort)Math.Min(controller.MaximumTransferLength, MaximumSMBusTransferLength);
                }
            }
        }

        /// <summary>
        /// Checks whether the controller reported SPD write protection.
        /// </summary>
        /// <param name="controllerIndex">The SMBus transport index of the controller.</param>
        /// <returns>
        /// <see langword="true"/> if the current controller snapshot reports write protection; otherwise, <see langword="false"/>.
        /// </returns>
        private bool IsSPDWriteProtected(uint controllerIndex)
        {
            lock (_memoryTypeLock)
            {
                return _spdWriteProtectedControllerIndices.Contains(controllerIndex);
            }
        }

        /// <summary>
        /// Gets the cached transfer limit for a controller.
        /// </summary>
        /// <param name="controllerIndex">The SMBus transport index of the controller.</param>
        /// <returns>The cached limit in bytes, or the transport-wide maximum if the index is not cached.</returns>
        private ushort GetMaximumTransferLength(uint controllerIndex)
        {
            lock (_memoryTypeLock)
            {
                return _maximumTransferLengths.TryGetValue(controllerIndex, out var length)
                    ? length
                    : MaximumSMBusTransferLength;
            }
        }

        /// <summary>
        /// Attempts to read SPD core.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="maximumTransferLength">The maximum transfer length used by the operation.</param>
        /// <param name="interTransferDelayMilliseconds">
        /// The inter transfer delay milliseconds used by the operation.
        /// </param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadSPDCore(
            uint controllerIndex,
            ushort address,
            ushort offset,
            ushort length,
            MemoryType memoryType,
            MemorySMBusTransferFlags flags,
            ushort maximumTransferLength,
            int interTransferDelayMilliseconds,
            out byte[] data,
            out MemoryAccessError error)
        {
            // Validate the full logical range up front so no partial hardware transaction occurs for an invalid read.
            data  = Array.Empty<byte>();
            error = MemoryAccessError.None;

            if (length == 0
             || !IsSupportedTransferFlags(length, flags)
             || !TryGetSPDLayout(memoryType, out var SPDEEPROMSize, out var pageSize, out var EEPROMBase)
             || (uint)offset + length > SPDEEPROMSize)
            {
                return false;
            }

            if (memoryType == MemoryType.DDR4 && !CanAccessDDR4Address(controllerIndex, address, out error))
            {
                return false;
            }

            var result = new byte[length];

            var hasSPDWriteProtection = memoryType == MemoryType.DDR5
                                     && IsSPDWriteProtected(controllerIndex);

            // Page selection and all chunks form one logical transfer and must not interleave with other SPD users.
            using (_transport.AcquireExclusiveAccess())
            {
                int bytesRead    = 0;
                int selectedPage = -1;

                // Read the requested SPD range in page-safe chunks while selecting pages only when they change.
                while (bytesRead < length)
                {
                    // Split at both page and controller transfer limits. A chunk may never cross either boundary.
                    var currentOffset = offset + bytesRead;
                    var page          = (byte)(currentOffset / pageSize);
                    var offsetInPage  = (ushort)(currentOffset % pageSize);
                    var chunkLength   = (ushort)Math.Min(Math.Min(length - bytesRead, pageSize - offsetInPage), maximumTransferLength);

                    if (memoryType != MemoryType.DDR3
                     && selectedPage != page
                     && !TrySelectPage(controllerIndex, address, memoryType, page, hasSPDWriteProtection, out error))
                    {
                        // Preserve the page-selection error because it is more useful than a synthetic read failure.
                        return false;
                    }

                    selectedPage = page;

                    if (!_transport.TryRead(
                        controllerIndex,
                        address,
                        (ushort)(EEPROMBase + offsetInPage),
                        chunkLength,
                        MemorySMBusTransferFlags.None,
                        out var chunk,
                        out error)
                     || chunk.Length < chunkLength)
                    {
                        // Do not publish a partially filled buffer; callers treat success as an atomic logical read.
                        return false;
                    }

                    Array.Copy(chunk, 0, result, bytesRead, chunkLength);

                    bytesRead += chunkLength;

                    if (interTransferDelayMilliseconds > 0)
                    {
                        // Some SPD hubs need recovery time between back-to-back chunks even though each transaction
                        // has completed at the controller level.
                        Thread.Sleep(interTransferDelayMilliseconds);
                    }
                }
            }

            if (flags == MemorySMBusTransferFlags.WordSwap)
            {
                // Apply byte order after assembling the logical result, never to individual chunks.
                var firstByte = result[0];

                result[0] = result[1];
                result[1] = firstByte;
            }

            data = result;

            return true;
        }

        /// <summary>
        /// Attempts to read SPD hub register.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadSPDHubRegister(
            uint controllerIndex,
            ushort address,
            ushort register,
            ushort length,
            MemorySMBusTransferFlags flags,
            out byte[] data,
            out MemoryAccessError error)
        {
            data      = Array.Empty<byte>();
            error = MemoryAccessError.None;

            if (GetSystemMemoryTypeCore() != MemoryType.DDR5
             || !IsSPDAddress(address)
             || length == 0
             || length > MaximumSMBusTransferLength
             || (uint)register + length > DDR5EEPROMBase)
            {
                // Registers must remain below the DDR5 EEPROM command base; crossing it would read SPD contents.
                return false;
            }

            using (_transport.AcquireExclusiveAccess())
            {
                // The raw SMBus transports require page zero before addressing the hub register window.
                var hasSPDWriteProtection = IsSPDWriteProtected(controllerIndex);

                if (!TrySelectDDR5Page(controllerIndex, address, 0, hasSPDWriteProtection, out error))
                {
                    return false;
                }

                return _transport.TryRead(controllerIndex, address, register, length, flags, out data, out error);
            }
        }

        /// <summary>
        /// Attempts to write SPD.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteSPD(
            uint controllerIndex,
            ushort address,
            ushort offset,
            byte[] data,
            MemoryType memoryType,
            MemorySMBusTransferFlags flags,
            out MemoryAccessError error)
        {
            error = MemoryAccessError.None;

            // Validate the complete logical write before changing page state or EEPROM contents.
            if (!TryGetSPDLayout(memoryType, out var SPDEEPROMSize, out var pageSize, out var EEPROMBase)
             || !IsSupportedTransferFlags((ushort)data.Length, flags)
             || (uint)offset + data.Length > SPDEEPROMSize)
            {
                return false;
            }

            if (memoryType == MemoryType.DDR4 && !CanAccessDDR4Address(controllerIndex, address, out error))
            {
                return false;
            }

            var writeData = data;

            if (flags == MemorySMBusTransferFlags.WordSwap)
            {
                // Transform a copy so the caller's input buffer remains unchanged.
                writeData = new[] { data[1], data[0] };
            }

            var hasSPDWriteProtection = memoryType == MemoryType.DDR5
                                     && IsSPDWriteProtected(controllerIndex);

            using (_transport.AcquireExclusiveAccess())
            {
                int bytesWritten = 0;
                int selectedPage = -1;

                // Write page-contained SPD chunks, selecting a different EEPROM page only when necessary.
                while (bytesWritten < writeData.Length)
                {
                    // Never carry a single write across an EEPROM page boundary; many hubs wrap such writes within
                    // the current page instead of rejecting them.
                    var currentOffset = offset + bytesWritten;
                    var page          = (byte)(currentOffset / pageSize);
                    var offsetInPage  = (ushort)(currentOffset % pageSize);
                    var chunkLength   = Math.Min(writeData.Length - bytesWritten, pageSize - offsetInPage);

                    if (memoryType != MemoryType.DDR3
                     && selectedPage != page
                     && !TrySelectPage(controllerIndex, address, memoryType, page, hasSPDWriteProtection, out error))
                    {
                        return false;
                    }

                    selectedPage = page;

                    var chunk = new byte[chunkLength];

                    Array.Copy(writeData, bytesWritten, chunk, 0, chunkLength);

                    if (!_transport.TryWrite(
                        controllerIndex,
                        address,
                        (ushort)(EEPROMBase + offsetInPage),
                        chunk,
                        MemorySMBusTransferAccessKind.Default,
                        MemorySMBusTransferFlags.None,
                        out error))
                    {
                        return false;
                    }

                    bytesWritten += chunkLength;
                }
            }

            return true;
        }

        /// <summary>
        /// Attempts to select page.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="hasSPDWriteProtection">The has SPD write protection used by the operation.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySelectPage(
            uint controllerIndex,
            ushort address,
            MemoryType memoryType,
            byte page,
            bool hasSPDWriteProtection,
            out MemoryAccessError error)
        {
            // DDR4 selects pages through dedicated addresses, whereas DDR5 selects a hub page and may require temporarily
            // handling SPD write protection. Keep those protocols separated behind the memory type.
            switch (memoryType)
            {
                case MemoryType.DDR4:
                    return TrySelectDDR4Page(controllerIndex, page, out error);
                case MemoryType.DDR5:
                    return TrySelectDDR5Page(controllerIndex, address, page, hasSPDWriteProtection, out error);
                default:
                {
                    error = MemoryAccessError.None;

                    return false;
                }
            }
        }

        /// <summary>
        /// Selects a DDR4 SPD page through SPA0 or SPA1.
        /// </summary>
        /// <param name="controllerIndex">The SMBus controller index.</param>
        /// <param name="page">The SPD page number, 0 or 1.</param>
        /// <param name="error">The transfer error if page selection fails. Selector NACKs are inconclusive for DIMM presence.</param>
        /// <param name="verifyPage">Whether to read back the page after an acknowledged write.</param>
        /// <returns><see langword="true"/> when the page is selected. An acknowledged write suffices when verification is optional.</returns>
        private bool TrySelectDDR4Page(uint controllerIndex, byte page, out MemoryAccessError error, bool verifyPage = false)
        {
            error = MemoryAccessError.None;

            if (page >= DDR4SPDLength / DDR4PageLength)
            {
                return false;
            }

            var written = _transport.TryWrite(
                controllerIndex,
                (ushort)(DDR4PageSelectAddress + page),
                0,
                new[] { DDR4PageSelectValue },
                MemorySMBusTransferAccessKind.Default,
                MemorySMBusTransferFlags.None,
                out error);
            if (written && !verifyPage)
            {
                return true;
            }

            // An EE1004 can switch pages and NACK a trailing byte of the selector command.
            if ((written || error.Kind == MemoryAccessErrorKind.DeviceMissing)
             && _transport is IMemorySMBusReceiveByteTransport receiver)
            {
                var acknowledged = receiver.TryReceiveByte(controllerIndex, DDR4PageSelectAddress, out _, out var pageError);
                if (page == 0 ? acknowledged : !acknowledged && pageError.Kind == MemoryAccessErrorKind.DeviceMissing)
                {
                    error = MemoryAccessError.None;

                    return true;
                }

                if (written)
                {
                    error = pageError.Kind == MemoryAccessErrorKind.None
                          ? new MemoryAccessError(MemoryAccessErrorKind.TransportFailure)
                          : pageError;
                }
            }

            error = NormalizeInconclusiveDeviceError(error);

            return false;
        }

        /// <summary>
        /// Attempts to select DDR5 page.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="hasSPDWriteProtection">The has SPD write protection used by the operation.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySelectDDR5Page(
            uint controllerIndex,
            ushort address,
            byte page,
            bool hasSPDWriteProtection,
            out MemoryAccessError error)
        {
            error = MemoryAccessError.None;

            if (page >= DDR5SPDLength / DDR5PageLength)
            {
                return false;
            }

            if (hasSPDWriteProtection)
            {
                // Write-protected DDR5 hubs still permit the JEDEC process-call page-selection form.
                return TrySelectDDR5PageUsingProcessCall(controllerIndex, address, page, out error);
            }

            if (_transport.TryWrite(
                controllerIndex,
                address,
                DDR5PageSelectRegister,
                new[] { page },
                MemorySMBusTransferAccessKind.Default,
                MemorySMBusTransferFlags.None,
                out error))
            {
                return true;
            }

            // Firmware and hub revisions disagree on the accepted page-select transaction. Fall back to the
            // process-call form when a normal byte write is rejected.
            return TrySelectDDR5PageUsingProcessCall(controllerIndex, address, page, out error);
        }

        /// <summary>
        /// Attempts to select DDR5 page using process call.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="error">When this method returns, contains normalized error information.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySelectDDR5PageUsingProcessCall(uint controllerIndex, ushort address, byte page, out MemoryAccessError error)
        {
            return _transport.TryWrite(
                controllerIndex,
                address,
                DDR5PageSelectRegister,
                new[] { page, (byte)0 },
                MemorySMBusTransferAccessKind.ProcessCallRead,
                MemorySMBusTransferFlags.None,
                out error);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies an SMBus device by controller index and address.
        /// </summary>
        private readonly struct SMBusDeviceAddress : IEquatable<SMBusDeviceAddress>
        {
            #region Constructor

            /// <summary>
            /// Creates a key for the selected SMBus device.
            /// </summary>
            /// <param name="controllerIndex">The SMBus controller index.</param>
            /// <param name="address">The device address on the controller.</param>
            public SMBusDeviceAddress(uint controllerIndex, ushort address)
            {
                ControllerIndex = controllerIndex;
                Address         = address;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the SMBus controller index.
            /// </summary>
            public uint ControllerIndex { get; }

            /// <summary>
            /// Gets the device address on the controller.
            /// </summary>
            public ushort Address { get; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Equals(SMBusDeviceAddress other)
            {
                return ControllerIndex == other.ControllerIndex && Address == other.Address;
            }

            /// <inheritdoc/>
            public override bool Equals(object obj)
            {
                return obj is SMBusDeviceAddress other && Equals(other);
            }

            /// <inheritdoc/>
            public override int GetHashCode()
            {
                return unchecked((ControllerIndex.GetHashCode() * 397) ^ Address.GetHashCode());
            }

            #endregion
        }

        #endregion
    }
}
