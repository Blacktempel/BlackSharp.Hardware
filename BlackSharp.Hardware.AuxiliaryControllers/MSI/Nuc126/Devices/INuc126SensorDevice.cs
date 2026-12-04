// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Devices
{
    /// <summary>
    /// Defines the contract for nuc 126 sensor device operations.
    /// </summary>
    public interface INuc126SensorDevice : IDisposable
    {
        #region Properties

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        string ID { get; }

        /// <summary>
        /// Gets the profile.
        /// </summary>
        Nuc126BoardProfile Profile { get; }

        #endregion

        #region Public

        /// <summary>
        /// Attempts to read sensors.
        /// </summary>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadSensors(out Nuc126SensorSnapshot snapshot);

        #endregion
    }
}
