// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Restores fan-control state owned by a provider.
    /// </summary>
    /// <remarks>
    /// The fan-control backend disposes registered implementations when it is disposed.
    /// </remarks>
    public interface IMainboardFanControlRestorationProvider : IDisposable
    {
        #region Public

        /// <summary>
        /// Determines whether the provider owns restoration for the supplied channel.
        /// </summary>
        /// <param name="channel">The channel to inspect.</param>
        /// <returns>Whether the provider recognizes the channel and its recorded controller.</returns>
        bool CanRestoreFanControl(MainboardFanControlChannel channel);

        /// <summary>
        /// Restores the provider-owned state associated with one channel.
        /// </summary>
        /// <param name="channel">The channel whose state is restored.</param>
        /// <returns>Whether the owned state is already released or restoration succeeds.</returns>
        bool TryRestoreFanControl(MainboardFanControlChannel channel);

        /// <summary>
        /// Restores the provider-owned state associated with a chip.
        /// </summary>
        /// <param name="chipIndex">The chip index recorded during channel discovery.</param>
        /// <returns>Whether the chip has no owned state or restoration succeeds.</returns>
        bool TryRestoreFanControls(uint chipIndex);

        #endregion
    }
}
