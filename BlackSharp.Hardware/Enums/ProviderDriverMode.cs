// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Enums
{
    /// <summary>
    /// Defines the driver dependency of a hardware provider.
    /// </summary>
    public enum ProviderDriverMode
    {
        /// <summary>
        /// The provider operates independently of the driver.
        /// </summary>
        None     = 0,

        /// <summary>
        /// The provider can operate without a driver, but functionality may be limited.
        /// </summary>
        Optional = 1,

        /// <summary>
        /// The provider requires a driver for initialization.
        /// </summary>
        Required = 2,
    }
}
