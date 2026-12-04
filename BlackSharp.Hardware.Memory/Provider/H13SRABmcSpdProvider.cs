// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows;
using BlackSharp.Core.Logging;
using BlackSharp.Core.Utilities;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;
using BlackSharp.Hardware.Memory.Reporting;
using System.Globalization;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Memory.Provider
{
    /// <summary>
    /// Discovers DDR5 memory modules through the H13SRA-TF BMC.
    /// </summary>
    public sealed class H13SRABmcSpdProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Creates a provider for H13SRA-TF.
        /// </summary>
        /// <param name="device">The caller-owned driver device.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="device"/> is <see langword="null"/>.</exception>
        public H13SRABmcSpdProvider(DriverDevice device)
            : this(device, null)
        {
        }

        /// <summary>
        /// Creates a provider for the H13SRA-TF BMC memory modules.
        /// </summary>
        /// <param name="device">The caller-owned driver device.</param>
        /// <param name="options">The module reader, logging and sensor lifecycle settings. Null uses defaults.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="device"/> is <see langword="null"/>.</exception>
        public H13SRABmcSpdProvider(DriverDevice device, MemoryHardwareProviderOptions options)
        {
            _device        = device ?? throw new ArgumentNullException(nameof(device));
            _options       = (options ?? new MemoryHardwareProviderOptions()).Clone();
            _thermalReader = new H13SRABmcSpdThermalReader(_device, _options.ReaderOptions);

            if (!string.IsNullOrWhiteSpace(_options.LogFilePath))
            {
                HardwareAssemblyLog<H13SRABmcSpdProvider>.ConfigureFilePath(_options.LogFilePath);
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Selects the first native IPMI interface.
        /// </summary>
        private const uint InterfaceIndex = 0;

        /// <summary>
        /// Defines the number of bytes in one DDR5 SPD page.
        /// </summary>
        private const int PageLength = 128;

        /// <summary>
        /// Identifies a Win32 unsupported IOCTL.
        /// </summary>
        private const int InvalidFunctionError = 1;

        /// <summary>
        /// Identifies a Win32 closed or invalid device handle.
        /// </summary>
        private const int InvalidHandleError = 6;

        /// <summary>
        /// Identifies the Win32 mapping of a native KCS I/O timeout.
        /// </summary>
        private const int SemaphoreTimeoutError = 121;

        /// <summary>
        /// Identifies a busy native KCS interface.
        /// </summary>
        private const int BusyError = 170;

        /// <summary>
        /// Identifies a native KCS protocol or page-restoration failure.
        /// </summary>
        private const int IODeviceError = 1117;

        /// <summary>
        /// Identifies a Linux retry after an SPD page readback mismatch.
        /// </summary>
        private const int LinuxTryAgainError = 11;

        /// <summary>
        /// Identifies an unsupported SPD hub on Linux.
        /// </summary>
        private const int LinuxNoDataError = 61;

        /// <summary>
        /// Identifies an unexpected BMC bridge payload length on Linux.
        /// </summary>
        private const int LinuxBadMessageError = 74;

        /// <summary>
        /// Maps firmware slot numbers to H13SRA-TF board labels.
        /// </summary>
        private static readonly string[] s_slotNames = { "DIMMA1", "DIMMC1", "DIMME1", "DIMMG1" };

        /// <summary>
        /// Holds the driver device used for local IPMI requests.
        /// </summary>
        private readonly DriverDevice _device;

        /// <summary>
        /// Stores the module discovery settings.
        /// </summary>
        private readonly MemoryHardwareProviderOptions _options;

        /// <summary>
        /// Reads per-DIMM thermal data from the BMC.
        /// </summary>
        private readonly H13SRABmcSpdThermalReader _thermalReader;

        /// <summary>
        /// Stores discovered modules by firmware slot index. Synchronizes access during discovery.
        /// </summary>
        private readonly Dictionary<byte, MemoryHardware> _modulesBySlot = new();

        #endregion

        #region Public

        /// <summary>
        /// Discovers H13SRA-TF memory modules through the driver when module discovery is enabled.
        /// </summary>
        /// <returns>The discovered modules or an empty list when discovery is disabled or the system is unsupported.</returns>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            if (!_options.IncludeMemoryModules || (!PlatformOperatingSystem.IsWindows() && !PlatformOperatingSystem.IsLinux()))
            {
                return Array.Empty<IHardware>();
            }

            // The driver verifies the board before accessing the BMC.
            lock (_modulesBySlot)
            {
                return ReadModules();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the four BMC slots and creates memory hardware for the discovered DIMMs.
        /// </summary>
        /// <returns>The modules with validated SPD data or a confirmed thermal sensor.</returns>
        private IReadOnlyList<IHardware> ReadModules()
        {
            var modules = new List<IHardware>();
            var trace   = new StringBuilder();
            var logger  = HardwareAssemblyLog<H13SRABmcSpdProvider>.Logger;

            var includeModuleReports = logger.IsEnabled && logger.LogLevel == LogLevel.Trace;
            bool transportAvailable  = true;

            trace.AppendLine("H13SRA-TF BMC SPD");

            // Reuse discovered DIMMs. Read unpopulated slots until a transport-wide failure occurs.
            for (byte slot = 0; slot < s_slotNames.Length; ++slot)
            {
                StringBuilderUtilities.AppendLine(trace, 1, s_slotNames[slot] + " (BMC slot " + slot.ToString(CultureInfo.InvariantCulture) + ")");

                _modulesBySlot.TryGetValue(slot, out var existing);

                if (existing != null && (existing.Snapshot.StaticData.SPDLength > 0 || !transportAvailable))
                {
                    modules.Add(existing);
                    StringBuilderUtilities.AppendLine(trace, 2, "Status: Existing DIMM");
                    continue;
                }

                if (!transportAvailable)
                {
                    StringBuilderUtilities.AppendLine(trace, 2, "Status: Skipped after IPMI transport failure");
                    continue;
                }

                transportAvailable = ReadSlot(trace, slot, out var snapshot);

                if (snapshot == null || (existing != null && snapshot.StaticData.SPDLength == 0))
                {
                    if (existing != null)
                    {
                        modules.Add(existing);
                    }

                    continue;
                }

                var module = new MemoryHardware(snapshot, _thermalReader, _options.SensorLifecycleOptions);

                // A complete SPD snapshot can replace a previously detected thermal-only module.
                existing?.MarkNotPresent();

                _modulesBySlot[slot] = module;
                modules.Add(module);

                if (includeModuleReports)
                {
                    trace.AppendLine(module.GetReport());
                }
            }

            HardwareAssemblyLog<H13SRABmcSpdProvider>.Trace(trace.ToString());

            return modules.AsReadOnly();
        }

        /// <summary>
        /// Reads SPD data for a slot. Probes its thermal registers when the transport remains available.
        /// </summary>
        /// <param name="trace">The destination for the slot result.</param>
        /// <param name="slot">The firmware slot index.</param>
        /// <param name="snapshot">Receives the module snapshot when SPD or thermal data confirms the module.</param>
        /// <returns>Whether the IPMI transport can be used for another slot.</returns>
        private bool ReadSlot(StringBuilder trace, byte slot, out MemoryModuleSnapshot snapshot)
        {
            snapshot = null;

            if (!ReadSPD(trace, slot, out var SPD, out var data))
            {
                return false;
            }

            var thermalData = _thermalReader.Probe(slot);

            if (data == null)
            {
                // The native thermal read verifies the hub identity before reporting its capability.
                if (thermalData.HasThermalSensor != true)
                {
                    return true;
                }

                data = new MemoryStaticData { MemoryType = MemoryType.DDR5, SPDMemoryTypeCode = 0x12 };
                SPD  = Array.Empty<byte>();

                StringBuilderUtilities.AppendLine(trace, 2, "Thermal hub available. SPD information unavailable");
            }
            else if (thermalData.HasThermalSensor == null)
            {
                StringBuilderUtilities.AppendLine(trace, 2, "Thermal hub capability unreadable");
            }

            data.HasThermalSensor = thermalData.HasThermalSensor == true;

            // Firmware assigns two DIMMs to each BMC bus. Each pair uses SPD addresses 0x50 and 0x52.
            var location = new MemoryModuleLocation(
                slot,
                s_slotNames[slot],
                slot < 2 ? "BMC I2C bus 16" : "BMC I2C bus 17",
                (ushort)((slot & 1) == 0 ? 0x50 : 0x52),
                thermalData);

            snapshot = new MemoryModuleSnapshot(location, MemoryType.DDR5, data, thermalData, SPD);
            return true;
        }

        /// <summary>
        /// Verifies two SPD captures for a slot and decodes the matching data.
        /// </summary>
        /// <param name="trace">The destination for the SPD result.</param>
        /// <param name="slot">The firmware slot index.</param>
        /// <param name="SPD">Receives the captured SPD bytes.</param>
        /// <param name="data">Receives the decoded data when validation and decoding succeed.</param>
        /// <returns>Whether the IPMI transport can be used for another read.</returns>
        private bool ReadSPD(StringBuilder trace, byte slot, out byte[] SPD, out MemoryStaticData data)
        {
            data = null;

            if (!TryReadImage(slot, 1, out SPD, out var error, out bool transportAvailable)
             || !TryReadImage(slot, 2, out var repeat, out error, out transportAvailable))
            {
                StringBuilderUtilities.AppendLine(trace, 2, "Status: " + error);
                return transportAvailable;
            }

            if (!SPD.SequenceEqual(repeat))
            {
                StringBuilderUtilities.AppendLine(trace, 2, "Status: Complete reads differed");
                return true;
            }

            if (!DDR5SPDDecoder.IsBaseSectionPlausible(SPD))
            {
                AppendInvalidBaseSection(trace, SPD);
                return true;
            }

            var declaredLength = DDR5SPDDecoder.DecodeSPDLength(SPD);
            StringBuilderUtilities.AppendLine(trace, 2, "DeclaredSPDLength: " + declaredLength.ToString(CultureInfo.InvariantCulture));

            if (declaredLength > SPD.Length)
            {
                StringBuilderUtilities.AppendLine(trace, 2, "Status: The declared SPD length exceeds the eight captured pages");
                MemoryHardwareReportBuilder.AppendSPDDump(trace, SPD, 2);
                return true;
            }

            try
            {
                data = DDR5SPDDecoder.Decode(SPD);
            }
            catch (Exception exception)
            {
                StringBuilderUtilities.AppendLine(trace, 2, "DecodeError: " + exception.GetType().Name + ": " + exception.Message);
                MemoryHardwareReportBuilder.AppendSPDDump(trace, SPD, 2);
                return true;
            }


            StringBuilderUtilities.AppendLine(trace, 2, "Status: Two matching 1024-byte DDR5 reads, base CRC valid");

            return true;
        }

        /// <summary>
        /// Appends the memory type and base CRC when validation fails.
        /// </summary>
        /// <param name="builder">The destination report.</param>
        /// <param name="SPD">The complete captured SPD image.</param>
        private static void AppendInvalidBaseSection(StringBuilder builder, byte[] SPD)
        {
            var type = SPD[2].ToString("X2", CultureInfo.InvariantCulture);

            var storedCRC = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 510).ToString("X4", CultureInfo.InvariantCulture);
            var calculatedCRC = SPDDecoderUtilities.CalculateCRC16(SPD, 0, 510).ToString("X4", CultureInfo.InvariantCulture);

            StringBuilderUtilities.AppendLine(builder, 2, "Status: DDR5 type or base section CRC failed validation");
            StringBuilderUtilities.AppendLine(builder, 2, $"SPDMemoryTypeCode: 0x{type}, BaseCRCStored: 0x{storedCRC}, BaseCRCCalculated: 0x{calculatedCRC}");
        }

        /// <summary>
        /// Reads the complete SPD image for a slot.
        /// </summary>
        /// <param name="slot">The firmware slot index.</param>
        /// <param name="pass">The read pass shown in diagnostics.</param>
        /// <param name="SPD">Receives the accumulated image. Use it only when the method returns <see langword="true"/>.</param>
        /// <param name="error">Receives a description of the first failed page.</param>
        /// <param name="transportAvailable">Receives whether subsequent slots may use the IPMI transport.</param>
        /// <returns>Whether every page returned a full response with a successful completion code.</returns>
        private bool TryReadImage(byte slot, int pass, out byte[] SPD, out string error, out bool transportAvailable)
        {
            SPD                = new byte[DDR5SPDDecoder.SPDLength];
            error              = null;
            transportAvailable = true;

            // Join the eight page responses in SPD order.
            for (byte page = 0; page < SPD.Length / PageLength; ++page)
            {
                var location = "Pass " + pass.ToString(CultureInfo.InvariantCulture) + ", page " + page.ToString(CultureInfo.InvariantCulture);

                try
                {
                    // Try to read the SPD data for the current page.
                    if (!_device.TryReadH13SRASpdPage(InterfaceIndex, slot, page, out var completionCode, out var data, out var failure))
                    {
                        transportAvailable = CanContinueAfterPageFailure(failure);

                        error = location + ": " + (failure?.ToString() ?? "No IPMI response");
                        return false;
                    }

                    if (completionCode != 0)
                    {
                        error = location + ": BMC completion code 0x" + completionCode.ToString("X2", CultureInfo.InvariantCulture);
                        return false;
                    }

                    if (data.Length != PageLength)
                    {
                        error = location + ": Invalid length " + data.Length.ToString(CultureInfo.InvariantCulture) + " bytes";
                        return false;
                    }

                    Array.Copy(data, 0, SPD, page * PageLength, PageLength);
                }
                catch (Exception exception)
                {
                    transportAvailable = false;

                    error = location + ": " + exception.GetType().Name + ": " + exception.Message;
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Identifies page failures that still allow reads from other slots.
        /// </summary>
        /// <param name="failure">The failure returned by the driver.</param>
        /// <returns>Whether another slot can be attempted.</returns>
        private static bool CanContinueAfterPageFailure(DriverIoctlFailure? failure)
        {
            if (!failure.HasValue)
            {
                return false;
            }

            // An unsupported hub, page drift or malformed page payload may affect only the current DIMM.
            if (PlatformOperatingSystem.IsLinux())
            {
                return failure.Value.IsInvalidResponse
                    || failure.Value.NativeErrorCode is LinuxTryAgainError or LinuxNoDataError or LinuxBadMessageError;
            }

            return failure.Value.NativeErrorCode is not (
                InvalidFunctionError or InvalidHandleError or SemaphoreTimeoutError or BusyError or IODeviceError or
                Win32ErrorCodes.AccessDenied or Win32ErrorCodes.SharingViolation or Win32ErrorCodes.NotFound or
                Win32ErrorCodes.NoSuchDevice or Win32ErrorCodes.Timeout);
        }

        #endregion
    }
}
