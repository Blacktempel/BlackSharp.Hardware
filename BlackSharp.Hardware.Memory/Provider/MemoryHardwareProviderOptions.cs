// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Provider
{
    /// <summary>
    /// Specifies configuration used by the memory hardware provider component.
    /// </summary>
    public sealed class MemoryHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include system memory hardware.
        /// </summary>
        public bool IncludeSystemMemoryHardware { get; set; } = true;

        /// <summary>
        /// Gets or sets the include memory controller hardware.
        /// </summary>
        public bool IncludeMemoryControllerHardware { get; set; } = true;

        /// <summary>
        /// Gets or sets the include memory modules.
        /// </summary>
        public bool IncludeMemoryModules { get; set; } = true;

        /// <summary>
        /// Gets or sets whether memory discovery may probe SMBus controllers that are absent from the verified controller list.
        /// </summary>
        public bool ProbeUnknownSMBusControllers { get; set; }

        /// <summary>
        /// Gets or sets the reader options.
        /// </summary>
        public MemoryReaderOptions ReaderOptions { get; set; } = new MemoryReaderOptions();

        /// <summary>
        /// Gets or sets the sensor lifecycle options.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes clone for the memory hardware provider component.
        /// </summary>
        /// <returns>The value produced by clone.</returns>
        public MemoryHardwareProviderOptions Clone()
        {
            return new MemoryHardwareProviderOptions
            {
                IncludeSystemMemoryHardware     = IncludeSystemMemoryHardware,
                IncludeMemoryControllerHardware = IncludeMemoryControllerHardware,
                IncludeMemoryModules            = IncludeMemoryModules,
                ProbeUnknownSMBusControllers    = ProbeUnknownSMBusControllers,
                ReaderOptions                   = ReaderOptions?.Clone() ?? new MemoryReaderOptions(),
                SensorLifecycleOptions          = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LogFilePath                     = LogFilePath,
            };
        }

        #endregion
    }
}
