// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS PRIME Z690M-PLUS D4 mainboard.
    /// </summary>
    public sealed class AsusPrimeZ690MPlusD4 : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusPrimeZ690MPlusD4"/> class.
        /// </summary>
        public AsusPrimeZ690MPlusD4()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"PRIME Z690M-PLUS D4";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"PRIME Z690M-PLUS D4";

        #endregion
    }
}
