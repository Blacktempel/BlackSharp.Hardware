// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Reader;

namespace BlackSharp.Hardware.SuperIO.Identity
{
    /// <summary>
    /// Provides Windows SMBIOS mainboard identity services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class WindowsSmbiosMainboardIdentityProvider : IMainboardIdentityProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowsSmbiosMainboardIdentityProvider"/> class.
        /// </summary>
        WindowsSmbiosMainboardIdentityProvider()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared instance state used across component instances.
        /// </summary>
        public static readonly WindowsSmbiosMainboardIdentityProvider Instance = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public MainboardIdentity GetMainboardIdentity()
        {
            return SmbiosMainboardIdentityUtilities.GetMainboardIdentity(WindowsSMBIOSReader.Instance);
        }

        #endregion
    }
}
