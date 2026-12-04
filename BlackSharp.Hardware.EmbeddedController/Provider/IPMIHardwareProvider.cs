// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Reader;
using System.Diagnostics;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.IPMIHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

/*
Protocol references:
IPMI 2.0                ->    https://www.intel.com/content/dam/www/public/us/en/documents/product-specifications/ipmi-v2-rev1-1-spec-errata-6-markup.pdf
SMBIOS Type 38          ->    https://www.dmtf.org/sites/default/files/standards/documents/DSP0134_3.8.0.pdf
Linux IPMI interface    ->    https://www.kernel.org/doc/html/latest/driver-api/ipmi.html
*/

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Discovers read-only BMC sensors through native IPMI monitoring transports.
    /// </summary>
    public sealed class IPMIHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes discovery through an existing native device.
        /// </summary>
        /// <param name="device">The caller-owned native device.</param>
        /// <param name="options">Optional inventory, lifecycle and logging settings.</param>
        public IPMIHardwareProvider(DriverDevice device, IPMIHardwareProviderOptions options = null)
        {
            _device  = device ?? throw new ArgumentNullException(nameof(device));
            _options = (options ?? new IPMIHardwareProviderOptions()).Clone();

            if (_options.LogFilePath != null)
            {
                HardwareLog.ConfigureFilePath(_options.LogFilePath);
            }
        }

        /// <summary>
        /// Initializes IPMI discovery with the supplied local BMC transport.
        /// </summary>
        /// <param name="transport">The caller-owned local BMC transport.</param>
        /// <param name="options">Optional inventory, lifecycle and logging settings.</param>
        /// <param name="mainboard">Optional mainboard display identity.</param>
        public IPMIHardwareProvider(IIPMITransport transport, IPMIHardwareProviderOptions options = null, MainboardIdentity mainboard = null)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _options   = (options ?? new IPMIHardwareProviderOptions()).Clone();
            _mainboard = mainboard;

            if (_options.LogFilePath != null)
            {
                HardwareLog.ConfigureFilePath(_options.LogFilePath);
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the optional native device for indexed discovery.
        /// </summary>
        private readonly DriverDevice _device;

        /// <summary>
        /// Stores the optional alternative local BMC transport.
        /// </summary>
        private readonly IIPMITransport _transport;

        /// <summary>
        /// Stores the independent provider configuration.
        /// </summary>
        private readonly IPMIHardwareProviderOptions _options;

        /// <summary>
        /// Stores an optional caller-supplied mainboard identity.
        /// </summary>
        private readonly MainboardIdentity _mainboard;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var result    = new List<IHardware>();
            var mainboard = _mainboard;

            var timer = Stopwatch.StartNew();
            var count = _transport == null ? 16u : 1u;

            // Inspect native interface indices within a shared discovery budget; a custom transport represents one BMC.
            for (uint index = 0; index < count && timer.Elapsed < TimeSpan.FromSeconds(30); ++index)
            {
                try
                {
                    var transport = _transport ?? new DriverIPMITransport(_device, index);
                    var reader = new IPMIReader(transport, _options);

                    if (reader.TryInitialize(out var identity))
                    {
                        mainboard ??= SuperIOReader.CreateDefaultMainboardIdentityProvider().GetMainboardIdentityOrEmpty();

                        result.Add(new IPMIHardware(reader, mainboard, index, identity, _options));

                        HardwareLog.Debug($"IPMI interface {index} published {reader.Descriptors.Count} numeric sensor(s).");
                    }
                    else if (PlatformOperatingSystem.IsWindows() && transport is DriverIPMITransport nativeTransport)
                    {
                        var error = nativeTransport.LastFailure?.NativeErrorCode;

                        if (error == Win32ErrorCodes.SharingViolation)
                        {
                            // IPMIDRV owns direct KCS access across interfaces, so stop discovery here.
                            HardwareLog.Warn("Direct IPMI KCS access was refused because IPMIDRV.SYS is loaded. The operating-system driver must not share the KCS registers with HAWK.");
                            break;
                        }

                        if (error == Win32ErrorCodes.NotFound)
                        {
                            // A missing descriptor ends the contiguous firmware KCS interface sequence.
                            break;
                        }
                    }
                }
                catch (Exception exception)
                {
                    HardwareLog.Log(LogLevel.Warn, $"IPMI interface {index} could not be initialized.", exception);
                }
            }

            return result;
        }

        #endregion
    }
}
