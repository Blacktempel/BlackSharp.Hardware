// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS MAXIMUS Z690 APEX mainboard.
    /// </summary>
    public sealed class AsusRogMaximusZ690Apex : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogMaximusZ690Apex"/> class.
        /// </summary>
        public AsusRogMaximusZ690Apex()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG MAXIMUS Z690 APEX";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"MAXIMUS Z690 APEX";

        #endregion
    }
}
