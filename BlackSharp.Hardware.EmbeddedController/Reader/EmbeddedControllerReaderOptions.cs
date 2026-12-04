// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.Options;

namespace BlackSharp.Hardware.EmbeddedController.Reader
{
    /// <summary>
    /// Specifies configuration used by the embedded controller reader component.
    /// </summary>
    public sealed class EmbeddedControllerReaderOptions : EmbeddedControllerOptionsBase
    {
        #region Properties

        /// <summary>
        /// Gets or sets the include hidden sensors.
        /// </summary>
        public bool IncludeHiddenSensors { get; set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes from fan control options for the embedded controller reader component.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by from fan control options.</returns>
        public static EmbeddedControllerReaderOptions FromFanControlOptions(EmbeddedControllerFanControlOptions options)
        {
            var result = new EmbeddedControllerReaderOptions();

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
