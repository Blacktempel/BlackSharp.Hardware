// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS MAXIMUS XI mainboard.
    /// </summary>
    public sealed class AsusRogMaximusXi : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogMaximusXi"/> class.
        /// </summary>
        public AsusRogMaximusXi()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "MAXIMUS XI";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "MAXIMUS XI ";

        #endregion
    }
}
