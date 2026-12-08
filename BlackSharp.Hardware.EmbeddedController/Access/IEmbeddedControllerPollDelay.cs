// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Defines the wait between embedded-controller status reads.
    /// </summary>
    internal interface IEmbeddedControllerPollDelay
    {
        #region Public

        /// <summary>
        /// Waits for the requested interval.
        /// </summary>
        /// <param name="milliseconds">The wait interval in milliseconds.</param>
        void Wait(int milliseconds);

        #endregion
    }
}
