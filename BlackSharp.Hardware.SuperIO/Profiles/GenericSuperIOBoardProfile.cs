// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Provides the generic super I/O board profile implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GenericSuperIOBoardProfile : ISuperIOBoardProfile, ISuperIOBoardProfileSelectionPriority
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GenericSuperIOBoardProfile"/> class.
        /// </summary>
        GenericSuperIOBoardProfile()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared instance state used across component instances.
        /// </summary>
        public static readonly GenericSuperIOBoardProfile Instance = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string Name => HardwareTextTranslation.GetText(HardwareTextKey.GenericSuperIO);

        /// <inheritdoc/>
        public int SelectionScore => SuperIOBoardProfileSelectionScores.Generic;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return true;
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> Apply(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardSensorReading> readings,
            bool includeHiddenSensors = false)
        {
            var list = new List<MainboardSensorReading>(readings.Count);

            // Normalize every raw reading into the generic profile's stable sensor identity and naming scheme.
            foreach (var reading in readings)
            {
                var copy = reading.Clone();

                copy.ProfileName = Name;
                copy.BoardVendor = mainboard.Manufacturer;
                copy.BoardName   = mainboard.ProductName;

                list.Add(copy);
            }

            return list;
        }

        #endregion
    }
}
