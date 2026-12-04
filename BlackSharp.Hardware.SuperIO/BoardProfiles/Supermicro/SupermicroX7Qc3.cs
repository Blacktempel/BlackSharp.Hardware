// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Supermicro
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Supermicro X7QC3 mainboard.
    /// </summary>
    public sealed class SupermicroX7Qc3 : SupermicroWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SupermicroX7Qc3"/> class.
        /// </summary>
        public SupermicroX7Qc3()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "X7QC3";

        #endregion
    }
}
