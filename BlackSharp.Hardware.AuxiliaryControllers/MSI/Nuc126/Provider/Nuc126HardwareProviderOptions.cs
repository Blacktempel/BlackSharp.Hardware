// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider
{
    /// <summary>
    /// Configures auxiliary-controller sensor lifecycle and diagnostic output.
    /// </summary>
    public sealed class Nuc126HardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the lifecycle policy for auxiliary-controller sensors.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion
    }
}
