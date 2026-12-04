// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Chipset.Provider
{
    /// <summary>
    /// Configures the chipset provider's diagnostic file destination.
    /// </summary>
    public sealed class ChipsetHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion
    }
}
