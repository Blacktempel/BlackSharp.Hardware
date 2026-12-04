// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.BoardProfiles;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.EmbeddedController.Options
{
    /// <summary>
    /// Provides common access and profile selection options for embedded-controller services.
    /// </summary>
    public abstract class EmbeddedControllerOptionsBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerOptionsBase"/> class.
        /// </summary>
        protected EmbeddedControllerOptionsBase()
        {
            Mainboard                 = MainboardIdentity.Empty;
            MainboardIdentityProvider = SuperIOReader.CreateDefaultMainboardIdentityProvider();
            BoardProfiles             = EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles();
            ProfileIDs                = new Dictionary<uint, uint>();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the explicit mainboard identity.
        /// </summary>
        public MainboardIdentity Mainboard { get; set; }

        /// <summary>
        /// Gets or sets the provider used to resolve a mainboard identity when one is not supplied.
        /// </summary>
        public IMainboardIdentityProvider MainboardIdentityProvider { get; set; }

        /// <summary>
        /// Gets or sets the board profiles considered during selection.
        /// </summary>
        public IReadOnlyList<ISuperIOBoardProfile> BoardProfiles { get; set; }

        /// <summary>
        /// Gets the explicit profile ID overrides indexed by chip index.
        /// </summary>
        public IDictionary<uint, uint> ProfileIDs { get; }

        /// <summary>
        /// Gets or sets the optional external ACPI embedded-controller access.
        /// </summary>
        public IAcpiEmbeddedControllerExternalAccess ExternalAccess { get; set; }

        /// <summary>
        /// Gets or sets the optional system-management interrupt access.
        /// </summary>
        public ISmiCallAccess SmiAccess { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Copies to.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        internal static void CopyTo(EmbeddedControllerOptionsBase source, EmbeddedControllerOptionsBase target)
        {
            if (source == null || target == null)
            {
                return;
            }

            target.Mainboard                 = source.Mainboard;
            target.MainboardIdentityProvider = source.MainboardIdentityProvider;
            target.BoardProfiles             = source.BoardProfiles;
            target.ExternalAccess            = source.ExternalAccess;
            target.SmiAccess                 = source.SmiAccess;

            // Copy profile selections into the target-owned dictionary so later detection does not mutate the source
            // options object through a shared collection.
            foreach (var pair in source.ProfileIDs)
            {
                target.ProfileIDs[pair.Key] = pair.Value;
            }
        }

        #endregion
    }
}
