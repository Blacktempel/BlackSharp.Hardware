// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi
{
    /// <summary>
    /// Provides a base implementation for MSI multi Nuvoton exact board profile.
    /// </summary>
    public abstract class MsiMultiNuvotonExactBoardProfileBase : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMultiNuvotonExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="boardName">The board name used by the operation.</param>
        /// <param name="boardCode">The board code used by the operation.</param>
        /// <param name="nct6687DMappings">The NCT6687D mappings used by the operation.</param>
        /// <param name="nct679xMappings">The NCT67 mappings used by the operation.</param>
        protected MsiMultiNuvotonExactBoardProfileBase(
            string boardName,
            string boardCode,
            SuperIOSensorMapping[] nct6687DMappings,
            SuperIOSensorMapping[] nct679xMappings)
        {
            _BoardName        = boardName;
            _BoardCode        = boardCode;
            _Nct6687DMappings = SuperIOSensorMappingUtilities.ToDictionary(nct6687DMappings);
            _Nct679xMappings  = SuperIOSensorMappingUtilities.ToDictionary(nct679xMappings);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the board name state associated with this instance.
        /// </summary>
        private readonly string                                            _BoardName;

        /// <summary>
        /// Stores the board code state associated with this instance.
        /// </summary>
        private readonly string                                            _BoardCode;

        /// <summary>
        /// Stores the known NCT6687D mappings entries used by this component.
        /// </summary>
        private readonly IReadOnlyDictionary<string, SuperIOSensorMapping> _Nct6687DMappings;

        /// <summary>
        /// Stores the known NCT67 mappings entries used by this component.
        /// </summary>
        private readonly IReadOnlyDictionary<string, SuperIOSensorMapping> _Nct679xMappings;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI " + _BoardName + " Nuvoton";

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsMsi(mainboard)
                && (IsNct6687DChip(chip) || IsNct679xChip(chip))
                && (
                    ProductContainsAny(mainboard, _BoardName, _BoardCode)
                 || ProductContainsWithoutPrefix(mainboard, _BoardCode, "MS-")
                );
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

            // Route each reading through the MSI chip-specific mapping and keep only mapped board sensors.
            foreach (var reading in readings)
            {
                var copy = reading.Clone();

                copy.ProfileName = GetProfileName(chip);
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
            if (IsNct679xChip(chip))
            {
                return _Nct679xMappings;
            }

            return _Nct6687DMappings;
        }

        /// <summary>
        /// Retrieves profile name.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested profile name.</returns>
        private string GetProfileName(MainboardChipDevice chip)
        {
            if (IsNct679xChip(chip))
            {
                return "MSI " + _BoardName + " NCT6795D";
            }

            return "MSI " + _BoardName + " NCT6687D";
        }

        /// <summary>
        /// Determines whether NCT6687D chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsNct6687DChip(MainboardChipDevice chip)
        {
            return IsChip(chip, MainboardChipModel.NuvotonNCT6687D)
                || IsChip(chip, MainboardChipModel.NuvotonNCT6687DR);
        }

        #endregion
    }
}
