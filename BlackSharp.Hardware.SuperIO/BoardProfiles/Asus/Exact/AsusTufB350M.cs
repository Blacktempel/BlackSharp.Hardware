// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS TUF B350M mainboard.
    /// </summary>
    public sealed class AsusTufB350M : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufB350M"/> class.
        /// </summary>
        public AsusTufB350M()
            : base(DisplayName, ProductName, IteIT8655EAndIT8665E, AsusIteMappings.CreateAmd300400MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "TUF B350M";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "TUF B350M";

        #endregion
    }
}
