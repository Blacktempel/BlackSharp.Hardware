// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS PRIME Z790-P WIFI D4 mainboard.
    /// </summary>
    public sealed class AsusPrimeZ790PWifiD4 : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusPrimeZ790PWifiD4"/> class.
        /// </summary>
        public AsusPrimeZ790PWifiD4()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"PRIME Z790-P WIFI D4";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"PRIME Z790-P WIFI D4";

        #endregion
    }
}
