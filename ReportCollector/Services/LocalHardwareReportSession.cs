// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware;
using BlackSharp.Hardware.Memory.Reading;
using BlackSharp.Hardware.Reporting;
using ReportCollector.Models;

namespace ReportCollector.Services
{
    /// <summary>
    /// Collects metrics and diagnostics from the selected local hardware providers.
    /// </summary>
    internal sealed class LocalHardwareReportSession : IHardwareReportSession
    {
        #region Fields

        /// <summary>
        /// Groups hardware categories collected by the mainboard provider.
        /// </summary>
        private const ReportHardwareCategories MainboardCategories = ReportHardwareCategories.EmbeddedController
                                                                   | ReportHardwareCategories.Mainboard
                                                                   | ReportHardwareCategories.SuperIO;

        /// <summary>
        /// Holds the monitor for the active collection.
        /// </summary>
        private HardwareMonitor _monitor;

        /// <summary>
        /// Holds the diagnostic section and identity settings for the report.
        /// </summary>
        private HardwareReportOptions _reportOptions;

        #endregion

        #region Public

        /// <inheritdoc/>
        public async Task OpenAsync(ReportCollectionRequest request, CancellationToken cancellationToken)
        {
            _reportOptions = CreateReportOptions(request);
            _monitor       = await CreateMonitorBuilder(request).OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc/>
        public Task RefreshAsync(CancellationToken cancellationToken)
        {
            return _monitor.RefreshAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public Task<string> GetReportAsync(CancellationToken cancellationToken)
        {
            return _monitor.GetReportAsync(_reportOptions, cancellationToken);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _monitor?.Dispose();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Selects report sections based on the hardware request.
        /// </summary>
        /// <param name="request">The selected hardware and identity options.</param>
        /// <returns>The settings for the report renderer.</returns>
        internal static HardwareReportOptions CreateReportOptions(ReportCollectionRequest request)
        {
            return new HardwareReportOptions
            {
                IncludeSMBIOSData       = request.IncludesAny(ReportHardwareCategories.Firmware),
                IncludeSMBusDiagnostics = request.IncludesAny(ReportHardwareCategories.Memory | ReportHardwareCategories.SuperIO),
                IncludeComputerName     = request.IncludeComputerName,
                IncludeUserName         = request.IncludeUserName,
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Registers the providers for the selected hardware categories.
        /// </summary>
        /// <param name="request">The selected hardware categories.</param>
        /// <returns>The configured monitor builder.</returns>
        private static HardwareMonitorBuilder CreateMonitorBuilder(ReportCollectionRequest request)
        {
            var builder = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.Zero);

            if (request.IncludesAny(ReportHardwareCategories.ACPI))
            {
                builder.WithACPI();
            }

            if (request.IncludesAny(ReportHardwareCategories.AuxiliaryControllers))
            {
                builder.WithAuxiliaryControllers();
            }

            if (request.IncludesAny(ReportHardwareCategories.Battery))
            {
                builder.WithBattery();
            }

            if (request.IncludesAny(ReportHardwareCategories.Chipset))
            {
                builder.WithChipset();
            }

            if (request.IncludesAny(ReportHardwareCategories.Cooler))
            {
                builder.WithCooler(options => options.EnableFanControlWrites = false);
            }

            if (request.IncludesAny(ReportHardwareCategories.CPU))
            {
                builder.WithCPU();
            }

            if (request.IncludesAny(ReportHardwareCategories.Display))
            {
                builder.WithDisplay();
            }

            if (request.IncludesAny(ReportHardwareCategories.Firmware))
            {
                builder.WithSMBIOS();
            }

            if (request.IncludesAny(ReportHardwareCategories.GPU))
            {
                builder.WithGPU();
            }

            if (request.IncludesAny(MainboardCategories))
            {
                // Register one mainboard provider for the selected sensor groups.
                builder.WithMainboard(
                    options =>
                    {
                        options.IncludeEmbeddedController           = request.IncludesAny(ReportHardwareCategories.EmbeddedController);
                        options.IncludeHiddenSensors                = true;
                        options.IncludeOther                        = request.IncludesAny(ReportHardwareCategories.Mainboard);
                        options.IncludeSuperIO                      = request.IncludesAny(ReportHardwareCategories.SuperIO);
                        options.EnableFanControlWrites              = false;
                        options.EnableFanCurveWrites                = false;
                        options.EnableFanControlConfigurationWrites = false;
                    });
            }

            if (request.IncludesAny(ReportHardwareCategories.Memory))
            {
                builder.WithMemory(options => options.ReaderOptions.PMICVoltageRefreshMode = MemoryPMICVoltageRefreshMode.AllChannels);
            }

            if (request.IncludesAny(ReportHardwareCategories.Network))
            {
                builder.WithNetwork(
                    options =>
                    {
                        options.IncludeLoopbackInterfaces       = true;
                        options.IncludeTunnelInterfaces         = true;
                        options.IncludeVirtualInterfaces        = true;
                        options.IncludeInactiveInterfaces       = true;
                        options.IncludeHiddenOrFilterInterfaces = true;
                        options.EnableHardwareChangeMonitoring  = false;
                    });
            }

            if (request.IncludesAny(ReportHardwareCategories.PowerMonitor))
            {
                builder.WithPowerMonitor();
            }

            if (request.IncludesAny(ReportHardwareCategories.PSU))
            {
                builder.WithPSU();
            }

            if (request.IncludesAny(ReportHardwareCategories.Storage))
            {
                builder.WithStorage(options => options.EnableHardwareChangeMonitoring = false);
            }

            if (request.IncludesAny(ReportHardwareCategories.UPS))
            {
                builder.WithUPS();
            }

            return builder;
        }

        #endregion
    }
}
