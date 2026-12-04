// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Options;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.FanControl
{
    /// <summary>
    /// Specifies configuration used by the super I/O fan control component.
    /// </summary>
    public sealed class SuperIOFanControlOptions : SuperIOOptionsBase
    {
        #region Properties

        /// <summary>
        /// Gets or sets the enable fan control writes.
        /// </summary>
        public bool EnableFanControlWrites { get; set; }

        /// <summary>
        /// Gets or sets the enable fan curve writes.
        /// </summary>
        public bool EnableFanCurveWrites { get; set; }

        /// <summary>
        /// Gets or sets the enable fan control configuration writes.
        /// </summary>
        public bool EnableFanControlConfigurationWrites { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes from super I/O reader options for the super I/O fan control component.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by from super I/O reader options.</returns>
        public static SuperIOFanControlOptions FromSuperIOReaderOptions(SuperIOReaderOptions options)
        {
            var result = new SuperIOFanControlOptions();

            if (options == null)
            {
                return result;
            }

            CopyTo(options, result);

            return result;
        }

        #endregion
    }
}
