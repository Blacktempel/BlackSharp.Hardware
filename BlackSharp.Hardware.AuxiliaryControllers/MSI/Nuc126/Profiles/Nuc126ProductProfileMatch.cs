// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles
{
    /// <summary>
    /// Provides the nuc 126 product profile match implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class Nuc126ProductProfileMatch
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126ProductProfileMatch"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="profileID">The profile identifier.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="productName"/> is <see langword="null"/>.
        /// </exception>
        public Nuc126ProductProfileMatch(string productName, string profileID)
        {
            ProductName = productName ?? throw new ArgumentNullException(nameof(productName));
            ProfileID   = profileID   ?? throw new ArgumentNullException(nameof(profileID  ));
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the product name.
        /// </summary>
        public string ProductName { get; }

        /// <summary>
        /// Gets the profile identifier.
        /// </summary>
        public string ProfileID { get; }

        #endregion
    }
}
