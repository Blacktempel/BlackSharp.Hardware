// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.Reader
{
    /// <summary>
    /// Captures the selection context of one Super I/O chip and its selected board profile.
    /// </summary>
    internal sealed class SuperIOBoardProfileCacheEntry
    {
        #region Constructor

        /// <summary>
        /// Initializes a cached selection for a detected chip.
        /// </summary>
        /// <param name="chip">The chip whose profile was selected.</param>
        /// <param name="mainboard">The mainboard identity used for selection.</param>
        /// <param name="profiles">The profile catalog used for selection.</param>
        /// <param name="profile">The selected profile.</param>
        internal SuperIOBoardProfileCacheEntry(
            MainboardChipDevice chip,
            MainboardIdentity mainboard,
            IReadOnlyList<ISuperIOBoardProfile> profiles,
            ISuperIOBoardProfile profile)
        {
            _chipInfo = chip.Info;

            // A driver generation may assign a new handle to the same physical chip.
            _chipInfo.ChipHandle = 0;

            _chipIdentity = chip.Identity;
            _manufacturer = mainboard.Manufacturer;
            _productName  = mainboard.ProductName;
            _version      = mainboard.Version;
            _serialNumber = mainboard.SerialNumber;
            _profiles     = profiles.ToArray();
            Profile       = profile;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the chip descriptor independently of the generation-bound handle.
        /// </summary>
        private readonly MainboardChipInfo                    _chipInfo;

        /// <summary>
        /// Stores the normalized chip identity used for profile selection.
        /// </summary>
        private readonly MainboardChipIdentity                _chipIdentity;

        /// <summary>
        /// Stores the mainboard manufacturer used for profile selection.
        /// </summary>
        private readonly string                               _manufacturer;

        /// <summary>
        /// Stores the mainboard product name used for profile selection.
        /// </summary>
        private readonly string                               _productName;

        /// <summary>
        /// Stores the mainboard version used for profile selection.
        /// </summary>
        private readonly string                               _version;

        /// <summary>
        /// Stores the mainboard serial number used for profile selection.
        /// </summary>
        private readonly string                               _serialNumber;

        /// <summary>
        /// Stores the profile catalog snapshot used for selection.
        /// </summary>
        private readonly ISuperIOBoardProfile[]               _profiles;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the selected profile.
        /// </summary>
        internal ISuperIOBoardProfile Profile { get; }

        #endregion

        #region Internal

        /// <summary>
        /// Checks whether the chip and profile selection context remain unchanged.
        /// </summary>
        /// <param name="chip">The currently detected chip.</param>
        /// <param name="mainboard">The current mainboard identity.</param>
        /// <param name="profiles">The current profile catalog.</param>
        /// <returns>Whether the selected profile can be reused.</returns>
        internal bool Matches(
            MainboardChipDevice chip,
            MainboardIdentity mainboard,
            IReadOnlyList<ISuperIOBoardProfile> profiles)
        {
            var chipInfo = chip.Info;

            chipInfo.ChipHandle = 0;

            if (!chipInfo.Equals(_chipInfo)
             || !chip.Identity.Equals(_chipIdentity)
             || !string.Equals(mainboard.Manufacturer, _manufacturer, StringComparison.Ordinal)
             || !string.Equals(mainboard.ProductName , _productName , StringComparison.Ordinal)
             || !string.Equals(mainboard.Version     , _version     , StringComparison.Ordinal)
             || !string.Equals(mainboard.SerialNumber, _serialNumber, StringComparison.Ordinal)
             || profiles.Count != _profiles.Length)
            {
                return false;
            }

            // A caller may change a mutable profile list in place without replacing the options object.
            for (int index = 0; index < profiles.Count; ++index)
            {
                if (!ReferenceEquals(profiles[index], _profiles[index]))
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
