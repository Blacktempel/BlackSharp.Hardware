// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Chipset.Hardware;
using BlackSharp.Hardware.Chipset.Sensors;
using System.Globalization;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Chipset.Provider.ChipsetHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Chipset.Provider
{
    /// <summary>
    /// Discovers Intel PCH thermal telemetry through validated PCI identities and read-only register access.
    /// </summary>
    public sealed class ChipsetHardwareProvider : IHardwareProvider, IPeriodicHardwareRediscoveryProvider, IIntelPchTemperatureSource
    {
        #region Constructor

        /// <summary>
        /// Initializes the chipset provider and its dependencies.
        /// </summary>
        public ChipsetHardwareProvider()
            : this((DriverDevice)null)
        {
        }

        /// <summary>
        /// Initializes the provider with diagnostic-file options and no native register access.
        /// </summary>
        /// <param name="options">The provider options.</param>
        public ChipsetHardwareProvider(ChipsetHardwareProviderOptions options)
            : this(null, options)
        {
        }

        /// <summary>
        /// Initializes the provider with optional native register access.
        /// </summary>
        /// <param name="driver">The hardware access device used for PCH register reads.</param>
        public ChipsetHardwareProvider(DriverDevice driver)
            : this(driver, null)
        {
        }

        /// <summary>
        /// Initializes the provider with optional native register access and diagnostic-file options.
        /// </summary>
        /// <param name="driver">The hardware access device used for PCH register reads.</param>
        /// <param name="options">The provider options.</param>
        public ChipsetHardwareProvider(DriverDevice driver, ChipsetHardwareProviderOptions options)
        {
            _driver = driver;

            if (options != null)
            {
                HardwareLog.ConfigureFilePath(options.LogFilePath);
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Contains the Linux PCI device directory.
        /// </summary>
        private const string LinuxPciRoot = "/sys/bus/pci/devices";

        /// <summary>
        /// Identifies Intel in PCI device names.
        /// </summary>
        private const string IntelVendorID = "8086";

        /// <summary>
        /// Selects the temperature register within a thermal PCI BAR.
        /// </summary>
        private const byte ThermalBARRoute = 1;

        /// <summary>
        /// Selects the temperature register within the fixed PWRM window.
        /// </summary>
        private const byte FixedPWRMRoute = 2;

        /// <summary>
        /// Selects the nine temperature bits of either native register layout.
        /// </summary>
        private const uint RawTemperatureMask = 0x1FFu;

        /// <summary>
        /// Indicates that a fixed-PWRM temperature sample is valid.
        /// </summary>
        private const uint FixedPWRMValidBit = 0x200u;

        /// <summary>
        /// Identifies the sign bit of the nine-bit fixed-PWRM temperature.
        /// </summary>
        private const int FixedPWRMSignBit = 0x100;

        /// <summary>
        /// Converts a negative nine-bit fixed-PWRM value to a signed integer.
        /// </summary>
        private const int FixedPWRMSignedRange = 0x200;

        /// <summary>
        /// Fixed physical PWRM temperature-status register used by supported recent Intel PCH generations.
        /// </summary>
        private const ulong FixedPWRMTemperatureAddress = 0xFE001560;

        /// <summary>
        /// Intel PCH PCI IDs whose fixed PWRM temperature route is supported by the Windows driver.
        /// </summary>
        private static readonly HashSet<ushort> FixedPWRMDeviceIDs = new()
        {
            0x4381, 0x4385, 0x4386, 0x4387, 0x4388, 0x4389, 0x438B, 0x438F,
            0x7A83, 0x7A84, 0x7A85, 0x7A86, 0x7A87, 0x7A88,
            0x7A04, 0x7A05, 0x7A06, 0x7A0C,
            0xAE0C, 0xAE0D, 0x7F0C, 0x7F0D, 0x7F12,
            0x5182, 0x519D, 0x7E02, 0xA807, 0x7702, 0x5481,
            0xE302, 0xE402,
        };

        /// <summary>
        /// Stores the optional hardware access device.
        /// </summary>
        private readonly DriverDevice _driver;

        /// <summary>
        /// Preserves hardware identities during rediscovery.
        /// </summary>
        private readonly HardwareChangeTracker<IntelPchHardware> _hardwareChangeTracker = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the currently discovered PCH devices.
        /// </summary>
        public IReadOnlyList<IntelPchHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var existing = Hardware.ToDictionary(item => item.ID, StringComparer.Ordinal);
            var result   = new List<IntelPchHardware>();

            if (PlatformOperatingSystem.IsWindows())
            {
                if (_driver == null)
                {
                    HardwareLog.Debug("Intel PCH discovery skipped because the driver access is unavailable.");
                }
                else if (!_driver.TryReadIntelPchTemperature(out var packet, out _))
                {
                    HardwareLog.Debug("Intel PCH temperature IOCTL returned no readable PCI device.");
                }
                else if (!DecodeTemperature(packet).HasValue)
                {
                    HardwareLog.Debug($"Intel PCH temperature packet was rejected: device=0x{packet.DeviceID:X4}, route={packet.Route}, raw=0x{packet.Raw:X8}.");
                }
                else
                {
                    var id = "intel-pch:" + packet.DeviceID.ToString("X4", CultureInfo.InvariantCulture);

                    if (!existing.TryGetValue(id, out var hardware))
                    {
                        hardware = new IntelPchHardware(
                            id,
                            IntelVendorID + ":" + packet.DeviceID.ToString("X4", CultureInfo.InvariantCulture),
                            this);

                        hardware.Refresh();
                    }

                    result.Add(hardware);
                }
            }
            else if (PlatformOperatingSystem.IsLinux() && _driver != null)
            {
                result.AddRange(DiscoverLinuxHardware(LinuxPciRoot, this, existing));
            }
            else if (PlatformOperatingSystem.IsLinux())
            {
                HardwareLog.Debug("Linux Intel PCH discovery skipped as the driver access is unavailable.");
            }

            _hardwareChangeTracker.Update(result);

            return result.Cast<IHardware>().ToArray();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> RediscoverHardware()
        {
            return DiscoverHardware();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Projects supported PCI identities to Intel PCH hardware with readable temperature sensors.
        /// </summary>
        /// <param name="root">The Linux PCI device directory.</param>
        /// <param name="temperatureSource">The source of fixed-PWRM temperature readings.</param>
        /// <param name="existing">The previously discovered hardware by ID.</param>
        /// <returns>The chipsets with available sensors.</returns>
        internal static IReadOnlyList<IntelPchHardware> DiscoverLinuxHardware(
            string root,
            IIntelPchTemperatureSource temperatureSource,
            IReadOnlyDictionary<string, IntelPchHardware> existing)
        {
            var deviceIDs = DiscoverLinuxPchDeviceIDs(root);
            var result    = new List<IntelPchHardware>();

            HardwareLog.Debug($"Linux Intel PCH discovery found {deviceIDs.Count} supported PCI device ID(s).");

            // Reuse discovered chipsets by PCI device ID or check the initial reading of each new chipset.
            foreach (var deviceID in deviceIDs)
            {
                var id = "intel-pch:" + deviceID.ToString("X4", CultureInfo.InvariantCulture);

                if (!existing.TryGetValue(id, out var hardware))
                {
                    hardware = new IntelPchHardware(
                        id,
                        IntelVendorID + ":" + deviceID.ToString("X4", CultureInfo.InvariantCulture),
                        temperatureSource);

                    hardware.Refresh();
                }

                if (hardware.Sensors.Count > 0)
                {
                    result.Add(hardware);
                }
                else
                {
                    HardwareLog.Debug($"Intel PCH PCI device 0x{deviceID:X4} was skipped because its temperature reading is unavailable.");
                }
            }

            return result;
        }

        /// <summary>
        /// Converts a validated native PCH register according to its known layout.
        /// </summary>
        /// <param name="packet">The native register result.</param>
        /// <returns>Temperature in Celsius, or no value for an invalid sample.</returns>
        internal static double? DecodeTemperature(CPUIntelPchTemperaturePacket packet)
        {
            if (packet.Route == ThermalBARRoute)
            {
                var celsius = (packet.Raw & RawTemperatureMask) * 0.5 - 50;

                return celsius >= -50 && celsius <= 150 ? celsius : (double?)null;
            }

            if (packet.Route == FixedPWRMRoute && (packet.Raw & FixedPWRMValidBit) != 0)
            {
                var raw = (int)(packet.Raw & RawTemperatureMask);
                var celsius = (raw & FixedPWRMSignBit) != 0 ? raw - FixedPWRMSignedRange : raw;

                return celsius >= -50 && celsius <= 150 ? celsius : (double?)null;
            }

            return null;
        }

        /// <summary>
        /// Enumerates supported PCH PCI devices with the fixed PWRM temperature register.
        /// </summary>
        /// <param name="root">The Linux PCI device directory.</param>
        /// <returns>Supported PCH device IDs.</returns>
        internal static IReadOnlyList<ushort> DiscoverLinuxPchDeviceIDs(string root)
        {
            var deviceIDs = new HashSet<ushort>();

            try
            {
                if (!Directory.Exists(root))
                {
                    HardwareLog.Debug($"Linux PCI device directory '{root}' is unavailable for Intel PCH discovery.");

                    return Array.Empty<ushort>();
                }

                // Read each device identity and keep supported Intel IDs once.
                foreach (var device in Directory.EnumerateDirectories(root))
                {
                    var vendorPath  = Path.Combine(device, "vendor");
                    var productPath = Path.Combine(device, "device");

                    if (!File.Exists(vendorPath) || !File.Exists(productPath))
                    {
                        continue;
                    }

                    var vendor  = File.ReadAllText(vendorPath).Trim();
                    var product = File.ReadAllText(productPath).Trim();

                    if (string.Equals(vendor, "0x" + IntelVendorID, StringComparison.OrdinalIgnoreCase)
                     && product.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                     && ushort.TryParse(product.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var deviceID)
                     && FixedPWRMDeviceIDs.Contains(deviceID))
                    {
                        deviceIDs.Add(deviceID);
                    }
                }
            }
            catch (IOException ex)
            {
                HardwareLog.Log(LogLevel.Warn, "Linux Intel PCH PCI enumeration failed.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                HardwareLog.Log(LogLevel.Warn, "Linux Intel PCH PCI enumeration was denied.", ex);
            }

            return deviceIDs.OrderBy(value => value).ToArray();
        }

        /// <summary>
        /// Reads the fixed PWRM register through the Linux native hardware backend.
        /// </summary>
        /// <returns>The decoded temperature, or no value when physical-memory access is unavailable.</returns>
        internal double? ReadLinuxTemperature()
        {
            try
            {
                if (_driver == null
                 || !_driver.TryReadHardwareAccessValue(
                        DriverHardwareAccessSpace.PhysicalMemory,
                        FixedPWRMTemperatureAddress,
                        0,
                        sizeof(uint),
                        out var raw,
                        out _))
                {
                    return null;
                }

                return DecodeTemperature(new CPUIntelPchTemperaturePacket
                {
                    Route = FixedPWRMRoute,
                    Raw = (uint)raw,
                });
            }
            catch (ObjectDisposedException)
            {
                return null;
            }
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        double? IIntelPchTemperatureSource.ReadTemperature()
        {
            return PlatformOperatingSystem.IsWindows()
                 ? ReadWindowsTemperature()
                 : ReadLinuxTemperature();
        }

        /// <summary>
        /// Requests the Intel PCH temperature from the Windows driver and decodes successful responses.
        /// </summary>
        /// <returns>The decoded temperature, or no value when the device is unavailable.</returns>
        private double? ReadWindowsTemperature()
        {
            return _driver != null && _driver.TryReadIntelPchTemperature(out var packet, out _)
                 ? DecodeTemperature(packet)
                 : null;
        }

        #endregion
    }
}
