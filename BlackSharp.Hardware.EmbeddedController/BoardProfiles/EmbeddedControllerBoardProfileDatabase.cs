// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles
{
    /// <summary>
    /// Provides the embedded controller board profile database implementation used by the hardware monitoring system.
    /// </summary>
    public static class EmbeddedControllerBoardProfileDatabase
    {
        #region Public

        /// <summary>
        /// Creates default profiles.
        /// </summary>
        /// <returns>The shared, read-only default profile entries.</returns>
        public static IReadOnlyList<ISuperIOBoardProfile> CreateDefaultProfiles()
        {
            return DefaultProfilesHolder.Profiles;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the shared default profile catalog.
        /// </summary>
        /// <returns>The read-only default profile entries.</returns>
        private static IReadOnlyList<ISuperIOBoardProfile> CreateDefaultProfilesCore()
        {
            return Array.AsReadOnly(new ISuperIOBoardProfile[]
            {
                new AsusA7V266(),
                new AsusA7V266MX(),
                new AsusA7V333(),
                new AsusCUBX(),
                new AsusCUC2(),
                new AsusCUEP2(),
                new AsusCUPL(),
                new AsusCUSI(),
                new AsusCUSL2(),
                new AsusCUV2(),
                new AsusCUV4X(),
                new AsusP3V4X(),
                new AsusP4B(),
                new AsusTUEG(),
                new AsusTUEP2(),
                new AsusTUSL2(),
                CreateAsusAs99127Profile(),
            });
        }

        /// <summary>
        /// Creates ASUS AS99127 profile.
        /// </summary>
        /// <returns>A new ASUS AS99127 profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsusAs99127Profile()
        {
            return new PatternSuperIOBoardProfile(
                "ASUS AS99127 Embedded Controller",
                new[] { "ASUS", "ASUSTeK" },
                Array.Empty<string>(),
                AsusAs99127BoardProfileData.SupportedChips,
                AsusAs99127BoardProfileData.CreateMappings());
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defers creation of the immutable default profile graph until it is first requested.
        /// </summary>
        static class DefaultProfilesHolder
        {
            internal static readonly IReadOnlyList<ISuperIOBoardProfile> Profiles = CreateDefaultProfilesCore();
        }

        #endregion
    }
}
