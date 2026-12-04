// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Foxconn
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Foxconn C55A mainboard.
    /// </summary>
    public sealed class FoxconnC55A : FoxconnIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="FoxconnC55A"/> class.
        /// </summary>
        public FoxconnC55A()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "C55A";

        #endregion
    }
}
