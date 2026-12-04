// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Options;
using BlackSharp.Hardware.EmbeddedController.Reader;

namespace BlackSharp.Hardware.EmbeddedController.FanControl
{
    /// <summary>
    /// Specifies configuration used by the embedded controller fan control component.
    /// </summary>
    public sealed class EmbeddedControllerFanControlOptions : EmbeddedControllerOptionsBase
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
        /// Processes from reader options for the embedded controller fan control component.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by from reader options.</returns>
        public static EmbeddedControllerFanControlOptions FromReaderOptions(EmbeddedControllerReaderOptions options)
        {
            var result = new EmbeddedControllerFanControlOptions();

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
