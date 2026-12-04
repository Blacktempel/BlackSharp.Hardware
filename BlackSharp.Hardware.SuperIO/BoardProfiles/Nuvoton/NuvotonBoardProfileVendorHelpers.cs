// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton
{
    /// <summary>
    /// Provides a base implementation for Nuvoton board profile vendor helpers.
    /// </summary>
    public abstract partial class NuvotonBoardProfileVendorHelpers : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NuvotonBoardProfileVendorHelpers"/> class.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected NuvotonBoardProfileVendorHelpers(params SuperIOSensorMapping[] mappings)
            : base(mappings)
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.ChipFallback;

        #endregion

        #region Protected

        /// <summary>
        /// Determines whether ASRock.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsAsrock(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "ASRock", "NZXT", "Maxsun");
        }

        /// <summary>
        /// Determines whether ASUS.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsAsus(MainboardIdentity mainboard)
        {
            return ManufacturerContainsAny(mainboard, "ASUS", "ASUSTeK")
                || ProductContainsAny(mainboard, "ROG", "TUF", "PRIME", "ProArt");
        }

        /// <summary>
        /// Determines whether GIGABYTE.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsGigabyte(MainboardIdentity mainboard)
        {
            return ManufacturerContainsAny(mainboard, "GIGABYTE")
                || ProductContainsAny(mainboard, "AORUS", "GIGABYTE");
        }

        /// <summary>
        /// Determines whether colorful.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsColorful(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Colorful", "Maxsun")
                || ProductContainsAny(mainboard, "iGame", "CVN");
        }

        /// <summary>
        /// Determines whether biostar.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsBiostar(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "BIOSTAR");
        }

        /// <summary>
        /// Determines whether supermicro.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsSupermicro(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Supermicro");
        }

        /// <summary>
        /// Determines whether ekf.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsEkf(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "EKF", "EKF Elektronik");
        }

        /// <summary>
        /// Determines whether evga.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsEvga(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "EVGA");
        }

        /// <summary>
        /// Determines whether acer.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsAcer(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Acer")
                || ProductContainsAny(mainboard, "Predator");
        }

        /// <summary>
        /// Determines whether Dell.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsDell(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Dell")
                || ProductContainsAny(mainboard, "PowerEdge", "XPS");
        }

        /// <summary>
        /// Determines whether diebold.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsDiebold(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "DIEBOLD");
        }

        /// <summary>
        /// Determines whether hp.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsHp(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Hewlett-Packard", "HP");
        }

        /// <summary>
        /// Determines whether iei.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsIei(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "IEI");
        }

        #endregion
    }
}
