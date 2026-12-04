// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Profiles
{
    /// <summary>
    /// Provides the embedded controller profile selector implementation used by the hardware monitoring system.
    /// </summary>
    static class EmbeddedControllerProfileSelector
    {
        #region Public

        /// <summary>
        /// Processes find automatic for the embedded controller profile selector component.
        /// </summary>
        /// <typeparam name="TProfile">The profile type.</typeparam>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <returns>The value produced by find automatic.</returns>
        public static TProfile FindAutomatic<TProfile>(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IReadOnlyList<TProfile> profiles)
            where TProfile : class, IEmbeddedControllerProfile
        {
            foreach (var profile in profiles)
            {
                if (profile.Supports(mainboard, chip))
                {
                    return profile;
                }
            }

            return null;
        }

        /// <summary>
        /// Processes find for the embedded controller profile selector component.
        /// </summary>
        /// <typeparam name="TProfile">The profile type.</typeparam>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="profileIDs">The profile IDs used by the operation.</param>
        /// <param name="smiAccess">The SMI access used by the operation.</param>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <returns>The value produced by find.</returns>
        public static TProfile Find<TProfile>(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IDictionary<uint, uint> profileIDs,
            ISmiCallAccess smiAccess,
            IReadOnlyList<TProfile> profiles)
            where TProfile : class, IEmbeddedControllerProfile
        {
            // Explicit configuration takes precedence, followed by a successful Dell SMI probe and finally passive
            // SMBIOS/chip matching.
            var profile = FindExplicit(chip, profileIDs, profiles);

            if (profile != null)
            {
                return profile;
            }

            if (DellSmiEmbeddedControllerProfileDetector.TrySelectProfile(mainboard, chip, smiAccess, profileIDs))
            {
                return FindExplicit(chip, profileIDs, profiles);
            }

            return FindAutomatic(mainboard, chip, profiles);
        }

        /// <summary>
        /// Processes find explicit for the embedded controller profile selector component.
        /// </summary>
        /// <typeparam name="TProfile">The profile type.</typeparam>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="profileIDs">The profile IDs used by the operation.</param>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <returns>The value produced by find explicit.</returns>
        public static TProfile FindExplicit<TProfile>(
            MainboardChipDevice chip,
            IDictionary<uint, uint> profileIDs,
            IReadOnlyList<TProfile> profiles)
            where TProfile : class, IEmbeddedControllerProfile
        {
            uint profileID;

            if (profileIDs == null || !profileIDs.TryGetValue(chip.Index, out profileID))
            {
                return null;
            }

            foreach (var profile in profiles)
            {
                // Profiles can opt out of explicit selection when their descriptors require additional runtime evidence.
                if (profile.AllowExplicitSelection && profile.MatchesProfileID(profileID))
                {
                    return profile;
                }
            }

            return null;
        }

        #endregion
    }
}
