// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS A88X mainboard.
    /// </summary>
    public sealed class AsusA88X : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusA88X"/> class.
        /// </summary>
        public AsusA88X()
            : base(DisplayName, ProductName, IteIT8603FAndIT8623E, AsusIteMappings.CreateFm2AndAm1Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "A88X";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "A88X";

        #endregion
    }
}
