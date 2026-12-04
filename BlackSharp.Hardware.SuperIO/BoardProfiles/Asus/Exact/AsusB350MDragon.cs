// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS B350M-DRAGON mainboard.
    /// </summary>
    public sealed class AsusB350MDragon : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusB350MDragon"/> class.
        /// </summary>
        public AsusB350MDragon()
            : base(DisplayName, ProductName, IteIT8655EAndIT8665E, AsusIteMappings.CreateAmd300400MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "B350M-DRAGON";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B350M-DRAGON";

        #endregion
    }
}
