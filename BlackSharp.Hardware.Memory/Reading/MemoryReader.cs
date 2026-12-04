// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads memory data from the underlying device or platform.
    /// </summary>
    public sealed class MemoryReader : IMemoryVolatileDataReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryReader"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public MemoryReader(DriverDevice device)
            : this(new DriverSMBusAccess(device), new MemoryReaderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryReader"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public MemoryReader(DriverDevice device, MemoryReaderOptions options)
            : this(new DriverSMBusAccess(device), options)
        {
        }

        /// <summary>
        /// Initializes a reader over a caller-owned raw SMBus transport.
        /// </summary>
        /// <param name="transport">The caller-owned raw SMBus transport.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="transport"/> is <see langword="null"/>.
        /// </exception>
        public MemoryReader(IMemorySMBusTransport transport)
            : this(new MemorySMBusAccess(transport), new MemoryReaderOptions())
        {
        }

        /// <summary>
        /// Initializes a reader over a caller-owned raw SMBus transport.
        /// </summary>
        /// <param name="transport">The caller-owned raw SMBus transport.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="transport"/> is <see langword="null"/>.
        /// </exception>
        public MemoryReader(IMemorySMBusTransport transport, MemoryReaderOptions options)
            : this(new MemorySMBusAccess(transport), options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public MemoryReader(IMemorySMBusAccess access)
            : this(access, new MemoryReaderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public MemoryReader(IMemorySMBusAccess access, MemoryReaderOptions options)
            : this(access, options, false)
        {
        }

        /// <summary>
        /// Initializes a reader with optional probing of experimental SMBus controllers.
        /// </summary>
        /// <param name="access">The SMBus access implementation.</param>
        /// <param name="options">The reader options.</param>
        /// <param name="probeUnknownSMBusControllers">Whether unknown controllers may be probed.</param>
        internal MemoryReader(IMemorySMBusAccess access, MemoryReaderOptions options, bool probeUnknownSMBusControllers)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _options                      = (options ?? new MemoryReaderOptions()).Clone();
            _probeUnknownSMBusControllers = probeUnknownSMBusControllers;

            _DDR3Reader = new DDR3MemoryModuleReader(_access, _options, _performanceMeasurements);
            _DDR4Reader = new DDR4MemoryModuleReader(_access, _options, _performanceMeasurements);
            _DDR5Reader = new DDR5MemoryModuleReader(_access, _options, _performanceMeasurements);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed SPD address begin value used by this component.
        /// </summary>
        private const ushort SPDAddressBegin            = 0x50;

        /// <summary>
        /// Defines the fixed SPD address end value used by this component.
        /// </summary>
        private const ushort SPDAddressEnd              = 0x57;

        /// <summary>
        /// Defines the byte offset used to locate SPD memory type offset in the native payload.
        /// </summary>
        private const ushort SPDMemoryTypeOffset        = 0x02;

        /// <summary>
        /// Defines the fixed thermal sensor address begin value used by this component.
        /// </summary>
        private const ushort ThermalSensorAddressBegin  = 0x18;

        /// <summary>
        /// Defines the fixed DDR5 first PMIC address begin value used by this component.
        /// </summary>
        private const ushort DDR5FirstPMICAddressBegin  = 0x48;

        /// <summary>
        /// Defines the fixed DDR5 second PMIC address begin value used by this component.
        /// </summary>
        private const ushort DDR5SecondPMICAddressBegin = 0x40;

        /// <summary>
        /// Defines the fixed DDR5 third PMIC address begin value used by this component.
        /// </summary>
        private const ushort DDR5ThirdPMICAddressBegin  = 0x60;

        /// <summary>
        /// Defines the expected size of maximum physical slot count.
        /// </summary>
        private const int    MaximumPhysicalSlotCount   = SPDAddressEnd - SPDAddressBegin + 1;

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMemorySMBusAccess                      _access;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly MemoryReaderOptions                     _options;

        /// <summary>
        /// Determines whether experimental SMBus controllers participate in SPD discovery.
        /// </summary>
        private readonly bool                                    _probeUnknownSMBusControllers;

        /// <summary>
        /// Tracks transport activation across periodic module rediscovery.
        /// </summary>
        private bool                                             _experimentalControllersActivated;

        /// <summary>
        /// Stores the DDR3 reader state associated with this instance.
        /// </summary>
        private readonly DDR3MemoryModuleReader                  _DDR3Reader;

        /// <summary>
        /// Stores the DDR4 reader state associated with this instance.
        /// </summary>
        private readonly DDR4MemoryModuleReader                  _DDR4Reader;

        /// <summary>
        /// Stores the DDR5 reader state associated with this instance.
        /// </summary>
        private readonly DDR5MemoryModuleReader                  _DDR5Reader;

        /// <summary>
        /// Stores the performance measurements state associated with this instance.
        /// </summary>
        private readonly HardwarePerformanceMeasurementCollector _performanceMeasurements = new();

        #endregion

        #region Public

        /// <summary>
        /// Reads modules from the underlying device or platform.
        /// </summary>
        /// <returns>The modules entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MemoryModuleSnapshot> ReadModules()
        {
            var discovery = DiscoverModuleLocations();
            var result    = new List<MemoryModuleSnapshot>();

            // Discovery and reading are deliberately separate. A failed SPD dump affects one slot without changing
            // the topology result used by provider-level presence tracking.
            foreach (var location in discovery.Locations)
            {
                var snapshot = ReadModule(location, discovery.MemoryType);

                if (snapshot != null)
                {
                    result.Add(snapshot);
                }
            }

            return result;
        }

        /// <summary>
        /// Reads volatile data from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <returns>The volatile data value read from the underlying device or platform.</returns>
        public MemoryVolatileData ReadVolatileData(MemoryModuleLocation location, MemoryType memoryType)
        {
            // Volatile register layouts changed between memory generations; dispatch before any hardware access.
            switch (memoryType)
            {
                case MemoryType.DDR3:
                    return _DDR3Reader.ReadVolatileData(location);
                case MemoryType.DDR4:
                    return _DDR4Reader.ReadVolatileData(location);
                case MemoryType.DDR5:
                    return _DDR5Reader.ReadVolatileData(location);
                default:
                    return new MemoryVolatileData();
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Discovers module locations.
        /// </summary>
        /// <returns>The value produced by discover module locations.</returns>
        internal MemoryModuleDiscoveryResult DiscoverModuleLocations()
        {
            // Measurements describe a single topology scan and are consumed by the provider after discovery.
            _performanceMeasurements.Clear();

            var locations        = new List<MemoryModuleLocation>();
            var systemMemoryType = _performanceMeasurements.Measure(nameof(ReadSystemMemoryType), ReadSystemMemoryType);

            if (!systemMemoryType.IsSPDMemoryType())
            {
                // SMBIOS may report legacy or non-SPD memory. In that case probing standard SPD addresses would
                // create false positives on unrelated SMBus devices.
                return new MemoryModuleDiscoveryResult(systemMemoryType, locations, false);
            }

            IReadOnlyList<MemorySMBusController> controllers = null;

            if (_probeUnknownSMBusControllers
             && !_experimentalControllersActivated
             && _access is IMemoryExperimentalSMBusAccess experimentalAccess)
            {
                try
                {
                    _experimentalControllersActivated = experimentalAccess.TryActivateExperimentalControllers(out _);
                }
                catch
                {
                    // A transport without experimental support must not hide otherwise usable verified controllers.
                }
            }

            // Controller enumeration crosses the transport boundary. Treat a transport failure as an incomplete scan so
            // existing module objects are retained by the provider rather than reported as removed.
            try
            {
                var succeeded = _performanceMeasurements.Measure(
                    nameof(_access.TryGetSMBusControllers),
                    () => _access.TryGetSMBusControllers(out controllers, out _));

                if (!succeeded)
                {
                    return new MemoryModuleDiscoveryResult(systemMemoryType, locations, false);
                }
            }
            catch
            {
                return new MemoryModuleDiscoveryResult(systemMemoryType, locations, false);
            }

            var usableControllers = (controllers ?? Array.Empty<MemorySMBusController>())
                .Where(controller => (!controller.IsExperimental || _probeUnknownSMBusControllers) && IsControllerUsableForSPD(controller))
                .ToArray();

            if (usableControllers.Length == 0)
            {
                // No usable controller is different from an empty, complete slot scan: topology is unknown.
                return new MemoryModuleDiscoveryResult(systemMemoryType, locations, false);
            }

            var  maximumSlotCount = Math.Max(0, Math.Min(_options.MaximumSlotCount, MaximumPhysicalSlotCount));
            bool isComplete       = true;

            // Assign each controller a disjoint logical slot range. The physical SMBus address repeats per
            // controller, while the logical slot index must remain unique in hardware IDs and reports.
            for (int controllerPosition = 0; controllerPosition < usableControllers.Length; ++controllerPosition)
            {
                var controller = usableControllers[controllerPosition];
                var slotOffset = controllerPosition * maximumSlotCount;

                // Probe every possible local slot on this controller and retain modules whose presence is confirmed.
                for (int localSlotIndex = 0; localSlotIndex < maximumSlotCount; ++localSlotIndex)
                {
                    var slotName = "Controller " + controller.Index + " Slot " + localSlotIndex;

                    var SPDAddress = (ushort)(SPDAddressBegin + localSlotIndex);

                    var presence = _performanceMeasurements.Measure(
                        slotName + " " + nameof(GetPresence),
                        () => GetPresence(controller.Index, SPDAddress, systemMemoryType));

                    if (presence == MemoryModulePresence.Present)
                    {
                        locations.Add(CreateLocation(
                            controller.Index,
                            slotOffset + localSlotIndex,
                            (byte)localSlotIndex,
                            systemMemoryType));
                    }
                    else if (presence == MemoryModulePresence.Unknown)
                    {
                        // One ambiguous slot makes the scan incomplete, but other confirmed modules remain useful.
                        isComplete = false;
                    }
                }
            }

            return new MemoryModuleDiscoveryResult(systemMemoryType, locations, isComplete);
        }

        /// <summary>
        /// Retrieves performance measurements.
        /// </summary>
        /// <returns>The requested performance measurements entries.</returns>
        internal IReadOnlyList<HardwarePerformanceMeasurement> GetPerformanceMeasurements()
        {
            return _performanceMeasurements.Snapshot();
        }

        /// <summary>
        /// Reads module from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <returns>The module value read from the underlying device or platform.</returns>
        internal MemoryModuleSnapshot ReadModule(MemoryModuleLocation location, MemoryType memoryType)
        {
            var slotName = "Controller " +
                           location.SMBusControllerIndex +
                           " Slot " +
                           location.SlotIndex;

            return _performanceMeasurements.Measure(slotName + " " + nameof(TryReadModule), () => TryReadModule(location, memoryType));
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        MemoryVolatileData IMemoryVolatileDataReader.ReadVolatileData(MemoryModuleSnapshot snapshot)
        {
            return ReadVolatileData(snapshot.Location, snapshot.MemoryType);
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
            // Exclude controller families whose transaction implementation cannot safely address SPD devices.
            if (!MemorySMBusControllerFilter.IsSPDReadable(controller.Type))
            {
                return false;
            }

            if (controller.Type == MemorySMBusControllerType.IntelSkylakeIMC)
            {
                // The integrated memory-controller mailbox is not described by the legacy I/O-enable flag.
                return true;
            }

            return controller.IsEnabled;
        }

        /// <summary>
        /// Creates location.
        /// </summary>
        /// <param name="SMBusControllerIndex">The SMBus controller index used by the operation.</param>
        /// <param name="slotIndex">The slot index used by the operation.</param>
        /// <param name="localSlotIndex">The local slot index used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <returns>A new location instance.</returns>
        private MemoryModuleLocation CreateLocation(
            uint SMBusControllerIndex,
            int slotIndex,
            byte localSlotIndex,
            MemoryType memoryType)
        {
            // Standard SPD EEPROMs occupy 0x50-0x57. DDR3/DDR4 thermal sensors mirror the slot at 0x18-0x1F,
            // whereas DDR5 integrates temperature registers into the SPD hub at the SPD address.
            var SPDAddress = (ushort)(SPDAddressBegin + localSlotIndex);

            var thermalSensorAddress =
                memoryType == MemoryType.DDR3 || memoryType == MemoryType.DDR4
                    ? (ushort?)(ThermalSensorAddressBegin + localSlotIndex)
                    : null;

            var SPDHubAddress = memoryType == MemoryType.DDR5
                ? (ushort?)SPDAddress
                : null;

            var PMICLocations = memoryType == MemoryType.DDR5
                ? CreateDDR5PMICLocations(localSlotIndex)
                : Array.Empty<MemoryPMICLocation>();

            return new MemoryModuleLocation(
                SMBusControllerIndex,
                slotIndex,
                SPDAddress,
                thermalSensorAddress,
                SPDHubAddress,
                PMICLocations);
        }

        /// <summary>
        /// Creates DDR5 PMIC locations.
        /// </summary>
        /// <param name="slot">The slot used by the operation.</param>
        /// <returns>The newly created DDR5 PMIC locations entries.</returns>
        private static IReadOnlyList<MemoryPMICLocation> CreateDDR5PMICLocations(byte slot)
        {
            // DDR5 permits up to three PMIC address banks. Each bank advances with the DIMM slot in parallel.
            return new[]
            {
                new MemoryPMICLocation(0, (ushort)(DDR5FirstPMICAddressBegin  + slot), "PMIC first" ),
                new MemoryPMICLocation(1, (ushort)(DDR5SecondPMICAddressBegin + slot), "PMIC second"),
                new MemoryPMICLocation(2, (ushort)(DDR5ThirdPMICAddressBegin  + slot), "PMIC third" ),
            };
        }

        /// <summary>
        /// Probes the SPD address for a module of the expected type.
        /// </summary>
        /// <param name="SMBusControllerIndex">The controller index to query.</param>
        /// <param name="SPDAddress">The SMBus address of the SPD device.</param>
        /// <param name="expectedMemoryType">The SPD memory type to recognize.</param>
        /// <returns>The confirmed or unknown slot presence.</returns>
        private MemoryModulePresence GetPresence(
            uint SMBusControllerIndex,
            ushort SPDAddress,
            MemoryType expectedMemoryType)
        {
            var attempts = Math.Max(1, _options.SPDDataRetries);

            if (expectedMemoryType == MemoryType.DDR5
             && _access is IMemorySPDHubIdentityAccess identityAccess)
            {
                bool identityConfirmed = false;

                // DDR5 hubs are the only devices that respond to the DDR5 page-selection command.
                // A non-DDR5 device at an SPD address must never receive a DDR5 page-selection command.
                for (int attempt = 0; attempt < attempts; ++attempt)
                {
                    try
                    {
                        // A non-DDR5 device at an SPD address must never receive a DDR5 page-selection command.
                        if (identityAccess.TryReadDDR5HubDeviceType(
                            SMBusControllerIndex,
                            SPDAddress,
                            out var isDDR5Hub,
                            out var identityError))
                        {
                            if (!isDDR5Hub)
                            {
                                // An unexpected register page may hide the identity bytes. Do not remove an
                                // existing DIMM solely because the signature did not match.
                                return MemoryModulePresence.Unknown;
                            }

                            identityConfirmed = true;
                            break;
                        }

                        if (SMBusErrorCodeUtilities.IsDeviceMissing(identityError))
                        {
                            return MemoryModulePresence.Missing;
                        }
                    }
                    catch
                    {
                        // A transient transport exception must not abort discovery of the remaining slots.
                    }

                    if (attempt + 1 < attempts && _options.IOReadDelayMilliseconds > 0)
                    {
                        Thread.Sleep(_options.IOReadDelayMilliseconds);
                    }
                }

                if (!identityConfirmed)
                {
                    return MemoryModulePresence.Unknown;
                }
            }

            // Read only the SPD memory-type byte: it is enough to distinguish a DIMM from another SMBus device and
            // keeps topology discovery from reading the entire EEPROM.
            for (int attempt = 0; attempt < attempts; ++attempt)
            {
                if (!SMBusReadHelper.TryRead(
                    _access,
                    _options,
                    SMBusControllerIndex,
                    SPDAddress,
                    SPDMemoryTypeOffset,
                    sizeof(byte),
                    MemorySMBusAccessKind.Default,
                    MemorySMBusTransferFlags.None,
                    1,
                    false,
                    out var data,
                    out var error))
                {
                    if (SMBusErrorCodeUtilities.IsDeviceMissing(error))
                    {
                        // A controller-level no-device response is authoritative absence; other errors remain
                        // ambiguous because firmware ownership and bus contention are transient.
                        return MemoryModulePresence.Missing;
                    }

                    continue;
                }

                if (data.Length == 0)
                {
                    continue;
                }

                var memoryType = SPDDecoderUtilities.ToPortableMemoryType(data[0]);

                if (!memoryType.IsSPDMemoryType())
                {
                    // An ACK with an invalid type byte is not enough to declare the slot empty.
                    continue;
                }

                return memoryType == expectedMemoryType
                     ? MemoryModulePresence.Present
                     : MemoryModulePresence.Unknown;
            }

            return MemoryModulePresence.Unknown;
        }

        /// <summary>
        /// Reads system memory type from the underlying device or platform.
        /// </summary>
        /// <returns>The system memory type value read from the underlying device or platform.</returns>
        private MemoryType ReadSystemMemoryType()
        {
            var attempts = Math.Max(1, _options.SPDDataRetries);

            // SMBIOS/system memory-type acquisition can be temporarily unavailable during startup; retry using the
            // same delay policy as SPD transactions before falling back to Other.
            for (int attempt = 0; attempt < attempts; ++attempt)
            {
                try
                {
                    var memoryType = _access.GetSystemMemoryType();

                    if (memoryType.IsSPDMemoryType())
                    {
                        return memoryType;
                    }
                }
                catch
                {
                }

                if (attempt + 1 < attempts && _options.IOReadDelayMilliseconds > 0)
                {
                    Thread.Sleep(_options.IOReadDelayMilliseconds);
                }
            }

            return MemoryType.Other;
        }

        /// <summary>
        /// Attempts to read module.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <returns>The value produced by try read module.</returns>
        private MemoryModuleSnapshot TryReadModule(MemoryModuleLocation location, MemoryType memoryType)
        {
            // Isolate malformed SPD contents and transport exceptions to this slot. Discovery must continue for the
            // remaining DIMMs even when one module or reader implementation fails.
            try
            {
                switch (memoryType)
                {
                    case MemoryType.DDR3:
                        return _DDR3Reader.ReadModule(location);
                    case MemoryType.DDR4:
                        return _DDR4Reader.ReadModule(location);
                    case MemoryType.DDR5:
                    {
                        var snapshot = _DDR5Reader.ReadModule(location);

                        if (snapshot == null)
                        {
                            // A transport can expose the DDR5 hub's thermal endpoint while denying SPD page reads.
                            // Preserve useful live telemetry through a deliberately partial snapshot.
                            return TryCreatePartialDDR5Snapshot(location);
                        }

                        return snapshot;
                    }
                    default:
                        return null;
                }
            }
            catch
            {
                if (memoryType == MemoryType.DDR5)
                {
                    // The same thermal-only fallback also applies when SPD access throws instead of returning null.
                    return TryCreatePartialDDR5Snapshot(location);
                }

                return null;
            }
        }

        /// <summary>
        /// Creates a minimal DDR5 snapshot when SPD pages are unavailable but the thermal endpoint remains readable.
        /// </summary>
        /// <param name="location">The physical SMBus location of the memory module.</param>
        /// <returns>A partial DDR5 snapshot, or <see langword="null"/> when the fallback probe also fails.</returns>
        private MemoryModuleSnapshot TryCreatePartialDDR5Snapshot(MemoryModuleLocation location)
        {
            try
            {
                var thermalSensorProbe = _DDR5Reader.ProbeThermalSensor(location);

                var probedLocation = location.WithThermalSensorProbe(thermalSensorProbe);

                var volatileData = _options.ReadVolatileData
                    ? MemoryVolatileDataMerger.MergeProbeAndRefresh(
                        thermalSensorProbe,
                        _DDR5Reader.ReadVolatileData(probedLocation))
                    : thermalSensorProbe;

                var staticData = new MemoryStaticData
                {
                    MemoryType        = MemoryType.DDR5,
                    SPDMemoryTypeCode = 0x12,
                    HasThermalSensor  = thermalSensorProbe.HasThermalSensor == true,
                };

                return new MemoryModuleSnapshot(
                    probedLocation,
                    MemoryType.DDR5,
                    staticData,
                    volatileData,
                    Array.Empty<byte>());
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported memory module presence values.
        /// </summary>
        enum MemoryModulePresence
        {
            /// <summary>
            /// Identifies the missing memory module presence option.
            /// </summary>
            Missing,

            /// <summary>
            /// Identifies the present memory module presence option.
            /// </summary>
            Present,

            /// <summary>
            /// Indicates that the memory module presence value could not be determined.
            /// </summary>
            Unknown,
        }

        #endregion
    }
}
