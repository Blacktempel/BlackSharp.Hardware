// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Supplies an explicit mainboard identity for hardware-free discovery tests.
    /// </summary>
    internal sealed class FixtureMainboardIdentityProvider : IMainboardIdentityProvider
    {
        #region Constructor

        /// <summary>
        /// Stores the identity returned for each lookup.
        /// </summary>
        /// <param name="identity">The fixture mainboard.</param>
        internal FixtureMainboardIdentityProvider(MainboardIdentity identity)
        {
            _identity = identity;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the board metadata provided by the fixture.
        /// </summary>
        private readonly MainboardIdentity _identity;

        #endregion

        #region Public

        /// <inheritdoc/>
        public MainboardIdentity GetMainboardIdentity()
        {
            return _identity;
        }

        #endregion
    }
}
