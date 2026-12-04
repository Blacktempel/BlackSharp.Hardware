// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS MAXIMUS Z790 APEX ENCORE mainboard.
    /// </summary>
    public sealed class AsusRogMaximusZ790ApexEncore : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogMaximusZ790ApexEncore"/> class.
        /// </summary>
        public AsusRogMaximusZ790ApexEncore()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG MAXIMUS Z790 APEX ENCORE";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"MAXIMUS Z790 APEX ENCORE";

        #endregion
    }
}
