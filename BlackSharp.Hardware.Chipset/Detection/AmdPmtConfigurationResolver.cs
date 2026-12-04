// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Chipset.Models;

namespace BlackSharp.Hardware.Chipset.Detection
{
    /// <summary>
    /// Resolves AMD PMT configuration metadata from the available identifiers.
    /// </summary>
    public static class AmdPmtConfigurationResolver
    {
        #region Public

        /// <summary>
        /// Attempts to get message profile.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="profile">When this method returns, contains the profile result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetMessageProfile(int family, int model, out AmdPmtMessageProfile profile)
        {
            return AmdPmtMessageProfileDatabase.TryGet(family, model, out profile);
        }

        #endregion
    }
}
