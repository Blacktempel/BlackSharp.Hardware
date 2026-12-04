// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides a base implementation for ASUS multi Nuvoton exact board profile.
    /// </summary>
    public abstract class AsusMultiNuvotonExactBoardProfileBase : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusMultiNuvotonExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="nct67xxMappings">The NCT67xx mappings used by the operation.</param>
        /// <param name="nct6701Mappings">The NCT6701 mappings used by the operation.</param>
        protected AsusMultiNuvotonExactBoardProfileBase(
            string displayName,
            string productName,
            SuperIOSensorMapping[] nct67xxMappings,
            SuperIOSensorMapping[] nct6701Mappings)
        {
            _DisplayName     = displayName;
            _ProductName     = productName;
            _Nct67xxMappings = SuperIOSensorMappingUtilities.ToDictionary(nct67xxMappings);
            _Nct6701Mappings = SuperIOSensorMappingUtilities.ToDictionary(nct6701Mappings);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the display name state associated with this instance.
        /// </summary>
        readonly string _DisplayName;

        /// <summary>
        /// Stores the product name state associated with this instance.
        /// </summary>
        readonly string _ProductName;

        /// <summary>
        /// Stores the known NCT67xx mappings entries used by this component.
        /// </summary>
        readonly IReadOnlyDictionary<string, SuperIOSensorMapping> _Nct67xxMappings;

        /// <summary>
        /// Stores the known NCT6701 mappings entries used by this component.
        /// </summary>
        readonly IReadOnlyDictionary<string, SuperIOSensorMapping> _Nct6701Mappings;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS " + _DisplayName;

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.Exact + _ProductName.Length;

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && ProductContains(mainboard, _ProductName);
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> Apply(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardSensorReading> readings,
            bool includeHiddenSensors = false)
        {
            // Clone provider readings before applying the chip-specific map; raw readings may be
            // shared with diagnostics and must remain unchanged.
            var mappings = GetMappings(chip);
            var list     = new List<MainboardSensorReading>(readings.Count);

            // Route each reading through the ASUS chip-specific mapping and keep only mapped board sensors.
            foreach (var reading in readings)
            {
                var copy = reading.Clone();

                copy.ProfileName = Name;
                copy.BoardVendor = mainboard.Manufacturer;
                copy.BoardName   = mainboard.ProductName;

                if (mappings.TryGetValue(copy.SensorID, out var mapping))
                {
                    if (mapping.IsHidden && !includeHiddenSensors)
                    {
                        continue;
                    }

                    mapping.Apply(copy);
                }
                else if (!KeepUnmappedSensors)
                {
                    continue;
                }

                list.Add(copy);
            }

            return list;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves mappings.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested mappings entries.</returns>
        private IReadOnlyDictionary<string, SuperIOSensorMapping> GetMappings(MainboardChipDevice chip)
        {
            if (IsChip(chip, MainboardChipModel.NuvotonNCT6701D))
            {
                return _Nct6701Mappings;
            }

            return _Nct67xxMappings;
        }

        #endregion
    }
}
