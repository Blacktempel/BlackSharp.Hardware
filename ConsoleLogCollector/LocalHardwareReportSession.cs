// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Memory.Reading;
using System.Diagnostics.CodeAnalysis;

namespace ConsoleLogCollector
{
    /// <summary>
    /// Collects diagnostic information from the system's local hardware providers.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class LocalHardwareReportSession : IHardwareReportSession
    {
        #region Fields

        /// <summary>
        /// Defines how many refreshes a sensor can remain unavailable before removal.
        /// </summary>
        private const int MissingValueRemovalThreshold = 10;

        /// <summary>
        /// Holds the opened monitor for the current report.
        /// </summary>
        private HardwareMonitor _monitor;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Open()
        {
            HardwareAssemblyLogging.SetLogLevel(LogLevel.Trace);

            _monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.Zero)
                .WithSensorLifecycle(
                    options => options.MissingValueRemovalThreshold = MissingValueRemovalThreshold)
                .WithSMBIOS()
                .WithBattery()
                .WithUPS()
                .WithChipset()
                .WithCPU()
                .WithDisplay()
                .WithCooler()
                .WithGPU()
                .WithMemory(options => options.ReaderOptions.PMICVoltageRefreshMode = MemoryPMICVoltageRefreshMode.AllChannels)
                .WithStorage(options => options.EnableHardwareChangeMonitoring = false)
                .WithNetwork(
                    options =>
                    {
                        options.IncludeLoopbackInterfaces       = true;
                        options.IncludeTunnelInterfaces         = true;
                        options.IncludeVirtualInterfaces        = true;
                        options.IncludeInactiveInterfaces       = true;
                        options.IncludeHiddenOrFilterInterfaces = true;
                        options.EnableHardwareChangeMonitoring  = false;
                    })
                // Mainboard also discovers embedded controllers and Super I/O chips.
                .WithMainboard(options => options.IncludeHiddenSensors = true)
                .WithACPI()
                .WithAuxiliaryControllers()
                .WithPowerMonitor()
                .WithPSU()
                .Open();
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            _monitor.RefreshAsync(CancellationToken.None)
                .GetAwaiter()
                .GetResult();
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            return _monitor.GetReportAsync(true, CancellationToken.None)
                .GetAwaiter()
                .GetResult();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _monitor?.Dispose();
        }

        #endregion
    }
}
