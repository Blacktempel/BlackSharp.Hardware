// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Epox
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Epox AF590 mainboard.
    /// </summary>
    public sealed class EpoxAf590 : EpoxWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EpoxAf590"/> class.
        /// </summary>
        public EpoxAf590()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "AF590";

        #endregion
    }
}
