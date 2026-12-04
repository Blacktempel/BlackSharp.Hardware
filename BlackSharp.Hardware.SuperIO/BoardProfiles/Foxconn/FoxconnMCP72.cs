// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Foxconn
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Foxconn MCP72 mainboard.
    /// </summary>
    public sealed class FoxconnMCP72 : FoxconnIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="FoxconnMCP72"/> class.
        /// </summary>
        public FoxconnMCP72()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "MCP72";

        #endregion
    }
}
