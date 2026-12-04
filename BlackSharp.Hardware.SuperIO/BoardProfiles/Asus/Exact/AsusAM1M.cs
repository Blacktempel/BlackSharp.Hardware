// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS AM1M mainboard.
    /// </summary>
    public sealed class AsusAM1M : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusAM1M"/> class.
        /// </summary>
        public AsusAM1M()
            : base(DisplayName, ProductName, IteIT8603FAndIT8623E, AsusIteMappings.CreateFm2AndAm1Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "AM1M";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "AM1M";

        #endregion
    }
}
