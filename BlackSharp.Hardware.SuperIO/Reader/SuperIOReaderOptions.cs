// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Options;

namespace BlackSharp.Hardware.SuperIO.Reader
{
    /// <summary>
    /// Specifies configuration used by the super I/O reader component.
    /// </summary>
    public sealed class SuperIOReaderOptions : SuperIOOptionsBase
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include hidden sensors.
        /// </summary>
        public bool IncludeHiddenSensors { get; set; }

        #endregion
    }
}
