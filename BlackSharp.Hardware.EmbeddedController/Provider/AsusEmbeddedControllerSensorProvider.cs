// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Provider;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides ASUS embedded controller sensor services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class AsusEmbeddedControllerSensorProvider : IEmbeddedControllerSensorProvider
    {
        #region Fields

        /// <summary>
        /// Stores the provider state associated with this instance.
        /// </summary>
        private readonly WinbondSensorProvider _provider = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return AsusEmbeddedControllerUtilities.Supports(chip);
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerReaderOptions options)
        {
            return _provider.ReadSensors(access, chip);
        }

        #endregion
    }
}
