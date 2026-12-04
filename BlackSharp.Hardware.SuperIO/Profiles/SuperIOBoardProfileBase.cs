// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Provides a base implementation for super I/O board profile.
    /// </summary>
    public abstract class SuperIOBoardProfileBase : ISuperIOBoardProfile, ISuperIOBoardProfileSelectionPriority
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOBoardProfileBase"/> class.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected SuperIOBoardProfileBase(params SuperIOSensorMapping[] mappings)
        {
            _mappings = SuperIOSensorMappingUtilities.ToDictionary(mappings);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known mappings entries used by this component.
        /// </summary>
        private readonly IReadOnlyDictionary<string, SuperIOSensorMapping> _mappings;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public abstract string Name { get; }

        /// <inheritdoc/>
        public virtual int SelectionScore => SuperIOBoardProfileSelectionScores.Exact;

        /// <summary>
        /// Gets the keep unmapped sensors.
        /// </summary>
        protected virtual bool KeepUnmappedSensors => true;

        #endregion

        #region Public

        /// <inheritdoc/>
        public abstract bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip);

        /// <inheritdoc/>
        public virtual IReadOnlyList<MainboardSensorReading> Apply(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardSensorReading> readings,
            bool includeHiddenSensors = false)
        {
            // Profiles decorate clones with board identity and mappings, preserving the provider's
            // raw readings for diagnostics and alternative profile evaluation.
            var list = new List<MainboardSensorReading>(readings.Count);

            // Apply board-specific mapping to every reading while retaining only channels accepted by the profile.
            foreach (var reading in readings)
            {
                var copy = reading.Clone();

                copy.ProfileName = Name;
                copy.BoardVendor = mainboard.Manufacturer;
                copy.BoardName   = mainboard.ProductName;

                if (_mappings.TryGetValue(copy.SensorID, out var mapping))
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

        #region Protected

        /// <summary>
        /// Determines whether chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsChip(MainboardChipDevice chip, MainboardChipModel model)
        {
            return chip.Identity.Chip == model;
        }

        /// <summary>
        /// Determines whether NCT67 chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsNct679xChip(MainboardChipDevice chip)
        {
            return IsChip(chip, MainboardChipModel.NuvotonNCT6795D)
                || IsChip(chip, MainboardChipModel.NuvotonNCT6796D)
                || IsChip(chip, MainboardChipModel.NuvotonNCT6797D)
                || IsChip(chip, MainboardChipModel.NuvotonNCT6798D)
                || IsChip(chip, MainboardChipModel.NuvotonNCT6799D);
        }

        /// <summary>
        /// Determines whether MSI.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsMsi(MainboardIdentity mainboard)
        {
            return ManufacturerContainsAny(mainboard, "MSI", "Micro-Star")
                || ProductContainsAny(mainboard, "MSI", "MEG", "MPG", "MAG");
        }

        /// <summary>
        /// Processes identity contains any for the super I/O board profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IdentityContainsAny(MainboardIdentity mainboard, params string[] values)
        {
            return ManufacturerContainsAny(mainboard, values)
                || ProductContainsAny(mainboard, values);
        }

        /// <summary>
        /// Processes manufacturer contains any for the super I/O board profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool ManufacturerContainsAny(MainboardIdentity mainboard, params string[] values)
        {
            return mainboard.Manufacturer.ContainsAny(StringComparison.OrdinalIgnoreCase, values);
        }

        /// <summary>
        /// Processes product contains for the super I/O board profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="value">The value to use for product contains.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool ProductContains(MainboardIdentity mainboard, string value)
        {
            return Contains(mainboard.ProductName, value);
        }

        /// <summary>
        /// Processes product contains any for the super I/O board profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool ProductContainsAny(MainboardIdentity mainboard, params string[] values)
        {
            return mainboard.ProductName.ContainsAny(StringComparison.OrdinalIgnoreCase, values);
        }

        /// <summary>
        /// Checks the mainboard product name for the suffix of a prefixed value.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="value">The product value to locate.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool ProductContainsWithoutPrefix(MainboardIdentity mainboard, string value, string prefix)
        {
            return !string.IsNullOrEmpty(value)
                && !string.IsNullOrEmpty(prefix)
                && value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && ProductContains(mainboard, value.Substring(prefix.Length));
        }

        /// <summary>
        /// Processes contains for the super I/O board profile component.
        /// </summary>
        /// <param name="value">The value to use for contains.</param>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool Contains(string value, string text)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return value.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
