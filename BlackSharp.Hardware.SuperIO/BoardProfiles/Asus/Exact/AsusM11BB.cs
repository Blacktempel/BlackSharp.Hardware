// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS M11BB mainboard.
    /// </summary>
    public sealed class AsusM11BB : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusM11BB"/> class.
        /// </summary>
        public AsusM11BB()
            : base(DisplayName, ProductName, IteIT8603FAndIT8623E, AsusIteMappings.CreateFm2AndAm1Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "M11BB";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "M11BB";

        #endregion
    }
}
