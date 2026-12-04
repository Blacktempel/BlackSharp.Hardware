// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Options
{
    /// <summary>
    /// Provides common mainboard and profile selection options for Super I/O services.
    /// </summary>
    public abstract class SuperIOOptionsBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOOptionsBase"/> class.
        /// </summary>
        protected SuperIOOptionsBase()
        {
            Mainboard                 = MainboardIdentity.Empty;
            MainboardIdentityProvider = SuperIOReader.CreateDefaultMainboardIdentityProvider();
            BoardProfiles             = SuperIOReader.CreateDefaultBoardProfiles();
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

        #endregion

        #region Internal

        /// <summary>
        /// Copies to.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        internal static void CopyTo(SuperIOOptionsBase source, SuperIOOptionsBase target)
        {
            if (source == null || target == null)
            {
                return;
            }

            target.Mainboard                 = source.Mainboard;
            target.MainboardIdentityProvider = source.MainboardIdentityProvider;
            target.BoardProfiles             = source.BoardProfiles;
        }

        #endregion
    }
}
