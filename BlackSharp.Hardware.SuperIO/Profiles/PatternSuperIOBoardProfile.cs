// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Provides the pattern super I/O board profile implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class PatternSuperIOBoardProfile : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PatternSuperIOBoardProfile"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="vendorPatterns">The vendor patterns used by the operation.</param>
        /// <param name="productPatterns">The product patterns used by the operation.</param>
        /// <param name="chipModels">The chip models used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        public PatternSuperIOBoardProfile(
            string name,
            IReadOnlyList<string> vendorPatterns,
            IReadOnlyList<string> productPatterns,
            IReadOnlyList<MainboardChipModel> chipModels,
            params SuperIOSensorMapping[] mappings)
            : base(mappings)
        {
            Name             = name                                                                 ?? string.Empty;
            _vendorPatterns  = vendorPatterns ?.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray() ?? Array.Empty<string>();
            _productPatterns = productPatterns?.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray() ?? Array.Empty<string>();
            _chipModels      = chipModels?.ToArray()                                                ?? Array.Empty<MainboardChipModel>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known vendor patterns entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<string>             _vendorPatterns;

        /// <summary>
        /// Stores the known product patterns entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<string>             _productPatterns;

        /// <summary>
        /// Stores the known chip models entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<MainboardChipModel> _chipModels;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name { get; }

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.Pattern;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            if (_chipModels.Count != 0 && !_chipModels.Contains(chip.Identity.Chip))
            {
                return false;
            }

            if (_vendorPatterns.Count != 0 && !MatchesAny(mainboard.Manufacturer, _vendorPatterns, mainboard.ProductName))
            {
                return false;
            }

            return _productPatterns.Count == 0 || MatchesAny(mainboard.ProductName, _productPatterns);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes matches any for the pattern super I/O board profile component.
        /// </summary>
        /// <param name="value1">The value 1 used by the operation.</param>
        /// <param name="patterns">The patterns used by the operation.</param>
        /// <param name="value2">The optional second value used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesAny(string value1, IReadOnlyList<string> patterns, string value2 = null)
        {
            foreach (var pattern in patterns)
            {
                if (Contains(value1, pattern) || Contains(value2, pattern))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
