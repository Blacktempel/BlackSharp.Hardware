// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS F1A75-M LE mainboard.
    /// </summary>
    public sealed class AsusF1A75MLe : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusF1A75MLe"/> class.
        /// </summary>
        public AsusF1A75MLe()
            : base(DisplayName, ProductName, MainboardChipModel.IteIT8728F, AsusIteMappings.CreateF1SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "F1A75-M LE";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "F1A75-M LE";

        #endregion
    }
}
