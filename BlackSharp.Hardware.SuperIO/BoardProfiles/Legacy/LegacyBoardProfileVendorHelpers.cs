// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy
{
    /// <summary>
    /// Provides a base implementation for legacy board profile vendor helpers.
    /// </summary>
    public abstract class LegacyBoardProfileVendorHelpers : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LegacyBoardProfileVendorHelpers"/> class.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected LegacyBoardProfileVendorHelpers(params SuperIOSensorMapping[] mappings)
            : base(mappings)
        {
        }

        #endregion

        #region Protected

        /// <summary>
        /// Determines whether albatron.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsAlbatron(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Albatron");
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
        /// Determines whether elitegroup.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsElitegroup(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "ELITEGROUP", "ECS");
        }

        /// <summary>
        /// Determines whether foxconn.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsFoxconn(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Foxconn");
        }

        /// <summary>
        /// Determines whether jw.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsJw(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "JW Electronics");
        }

        /// <summary>
        /// Determines whether abit.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsAbit(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "ABIT");
        }

        /// <summary>
        /// Determines whether A open.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsAOpen(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "AOpen");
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
                || ProductContainsAny(mainboard, "ASUS", "P5E", "Rampage", "P4C800");
        }

        /// <summary>
        /// Determines whether dfi.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsDfi(MainboardIdentity mainboard)
        {
            return ManufacturerContainsAny(mainboard, "DFI")
                || ProductContainsAny(mainboard, "DFI", "LANPARTY", "Infinity", "Blood-Iron");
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
        /// Determines whether Intel.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsIntel(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Intel");
        }

        /// <summary>
        /// Determines whether jetway.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsJetway(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "JETWAY");
        }

        /// <summary>
        /// Determines whether sapphire.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsSapphire(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "SAPPHIRE");
        }

        /// <summary>
        /// Determines whether shuttle.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsShuttle(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "Shuttle");
        }

        /// <summary>
        /// Determines whether tyan.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsTyan(MainboardIdentity mainboard)
        {
            return IdentityContainsAny(mainboard, "TYAN");
        }

        /// <summary>
        /// Determines whether Winbond chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsWinbondChip(MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Winbond.Contains(chip.Identity.Chip);
        }

        /// <summary>
        /// Determines whether ITE chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool IsIteChip(MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Ite.Contains(chip.Identity.Chip);
        }

        #endregion
    }
}
