// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Epox
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Epox AF550 mainboard.
    /// </summary>
    public sealed class EpoxAf550 : EpoxWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EpoxAf550"/> class.
        /// </summary>
        public EpoxAf550()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "AF550";

        #endregion
    }
}
