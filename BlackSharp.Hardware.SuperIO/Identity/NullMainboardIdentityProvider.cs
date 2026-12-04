// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Identity
{
    /// <summary>
    /// Provides null mainboard identity services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class NullMainboardIdentityProvider : IMainboardIdentityProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NullMainboardIdentityProvider"/> class.
        /// </summary>
        NullMainboardIdentityProvider()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared instance state used across component instances.
        /// </summary>
        public static readonly NullMainboardIdentityProvider Instance = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public MainboardIdentity GetMainboardIdentity()
        {
            return MainboardIdentity.Empty;
        }

        #endregion
    }
}
