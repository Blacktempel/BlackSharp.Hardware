// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS PRIME A320 mainboard.
    /// </summary>
    public sealed class AsusPrimeA320 : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusPrimeA320"/> class.
        /// </summary>
        public AsusPrimeA320()
            : base(DisplayName, ProductName, IteIT8655EAndIT8665E, AsusIteMappings.CreateAmd300400MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "PRIME A320";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "PRIME A320";

        #endregion
    }
}
