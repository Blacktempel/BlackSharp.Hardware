// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Chipset.Models;

namespace BlackSharp.Hardware.Chipset.Detection
{
    /// <summary>
    /// Provides the AMD PMT message profile database implementation used by the hardware monitoring system.
    /// </summary>
    static class AmdPmtMessageProfileDatabase
    {
        #region Fields

        /// <summary>
        /// Defines the fixed family 1 value used by this component.
        /// </summary>
        private const int Family17h = 0x17;

        /// <summary>
        /// Defines the fixed family 1 value used by this component.
        /// </summary>
        private const int Family19h = 0x19;

        /// <summary>
        /// Defines the fixed family 1 ah value used by this component.
        /// </summary>
        private const int Family1Ah = 0x1A;

        /// <summary>
        /// Defines the fixed no message value used by this component.
        /// </summary>
        private const uint NoMessage  = 0;

        /// <summary>
        /// Defines the fixed no argument value used by this component.
        /// </summary>
        private const uint NoArgument = 0;

        /// <summary>
        /// Defines the fixed argument register 3 value used by this component.
        /// </summary>
        private const uint ArgumentRegister3 = 3;

        /// <summary>
        /// Defines the fixed profile A version message value used by this component.
        /// </summary>
        private const uint ProfileAVersionMessage  = 8;

        /// <summary>
        /// Defines the fixed profile A transfer message value used by this component.
        /// </summary>
        private const uint ProfileATransferMessage = 5;

        /// <summary>
        /// Defines the fixed profile A address message value used by this component.
        /// </summary>
        private const uint ProfileAAddressMessage  = 6;

        /// <summary>
        /// Defines the fixed profile B version message value used by this component.
        /// </summary>
        private const uint ProfileBVersionMessage  = 6;

        /// <summary>
        /// Defines the fixed profile B transfer message value used by this component.
        /// </summary>
        private const uint ProfileBTransferMessage = 101;

        /// <summary>
        /// Defines the fixed profile B address message value used by this component.
        /// </summary>
        private const uint ProfileBAddressMessage  = 102;

        /// <summary>
        /// Defines the fixed profile C enable message value used by this component.
        /// </summary>
        private const uint ProfileCEnableMessage   = 14;

        /// <summary>
        /// Defines the fixed profile C version message value used by this component.
        /// </summary>
        private const uint ProfileCVersionMessage  = 13;

        /// <summary>
        /// Defines the fixed profile C transfer message value used by this component.
        /// </summary>
        private const uint ProfileCTransferMessage = 10;

        /// <summary>
        /// Defines the fixed profile C set message value used by this component.
        /// </summary>
        private const uint ProfileCSetMessage      = 11;

        /// <summary>
        /// Defines the fixed profile C address message value used by this component.
        /// </summary>
        private const uint ProfileCAddressMessage  = 12;

        /// <summary>
        /// Defines the fixed profile D version message value used by this component.
        /// </summary>
        private const uint ProfileDVersionMessage  = 12;

        /// <summary>
        /// Defines the fixed profile D transfer message value used by this component.
        /// </summary>
        private const uint ProfileDTransferMessage = 61;

        /// <summary>
        /// Defines the fixed profile D set message value used by this component.
        /// </summary>
        private const uint ProfileDSetMessage      = 10;

        /// <summary>
        /// Defines the fixed profile D address message value used by this component.
        /// </summary>
        private const uint ProfileDAddressMessage  = 11;

        /// <summary>
        /// Defines the fixed profile E version message value used by this component.
        /// </summary>
        private const uint ProfileEVersionMessage  = 5;

        /// <summary>
        /// Defines the fixed profile E transfer message value used by this component.
        /// </summary>
        private const uint ProfileETransferMessage = 3;

        /// <summary>
        /// Defines the fixed profile E address message value used by this component.
        /// </summary>
        private const uint ProfileEAddressMessage  = 4;

        /// <summary>
        /// Stores the shared profile A state used across component instances.
        /// </summary>
        private static readonly AmdPmtMessageProfile s_profileA = new(
            enableMessage   : NoMessage,
            versionMessage  : ProfileAVersionMessage,
            transferMessage : ProfileATransferMessage,
            transferArgument: NoArgument,
            setMessage      : NoMessage,
            setArgument     : NoArgument,
            addressMessage  : ProfileAAddressMessage,
            addressArgument : NoArgument);

        /// <summary>
        /// Stores the shared profile B0 state used across component instances.
        /// </summary>
        private static readonly AmdPmtMessageProfile s_profileB0 = new(
            enableMessage   : NoMessage,
            versionMessage  : ProfileBVersionMessage,
            transferMessage : ProfileBTransferMessage,
            transferArgument: NoArgument,
            setMessage      : NoMessage,
            setArgument     : NoArgument,
            addressMessage  : ProfileBAddressMessage,
            addressArgument : NoArgument);

        /// <summary>
        /// Stores the shared profile B3 state used across component instances.
        /// </summary>
        private static readonly AmdPmtMessageProfile s_profileB3 = new(
            enableMessage   : NoMessage,
            versionMessage  : ProfileBVersionMessage,
            transferMessage : ProfileBTransferMessage,
            transferArgument: ArgumentRegister3,
            setMessage      : NoMessage,
            setArgument     : NoArgument,
            addressMessage  : ProfileBAddressMessage,
            addressArgument : NoArgument);

        /// <summary>
        /// Stores the shared profile C state used across component instances.
        /// </summary>
        private static readonly AmdPmtMessageProfile s_profileC = new(
            enableMessage   : ProfileCEnableMessage,
            versionMessage  : ProfileCVersionMessage,
            transferMessage : ProfileCTransferMessage,
            transferArgument: NoArgument,
            setMessage      : ProfileCSetMessage,
            setArgument     : NoArgument,
            addressMessage  : ProfileCAddressMessage,
            addressArgument : NoArgument);

        /// <summary>
        /// Stores the shared profile D state used across component instances.
        /// </summary>
        private static readonly AmdPmtMessageProfile s_profileD = new(
            enableMessage   : NoMessage,
            versionMessage  : ProfileDVersionMessage,
            transferMessage : ProfileDTransferMessage,
            transferArgument: ArgumentRegister3,
            setMessage      : ProfileDSetMessage,
            setArgument     : ArgumentRegister3,
            addressMessage  : ProfileDAddressMessage,
            addressArgument : ArgumentRegister3);

        /// <summary>
        /// Stores the shared profile E state used across component instances.
        /// </summary>
        private static readonly AmdPmtMessageProfile s_profileE = new(
            enableMessage   : NoMessage,
            versionMessage  : ProfileEVersionMessage,
            transferMessage : ProfileETransferMessage,
            transferArgument: NoArgument,
            setMessage      : NoMessage,
            setArgument     : NoArgument,
            addressMessage  : ProfileEAddressMessage,
            addressArgument : NoArgument);

        #endregion

        #region Public

        /// <summary>
        /// Attempts to get.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="profile">When this method returns, contains the profile result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGet(int family, int model, out AmdPmtMessageProfile profile)
        {
            // PMT message indices changed between silicon generations. Group exact family/model
            // combinations here rather than guessing from the family alone.
            var familyModel = CreateFamilyModel(family, model);

            if (familyModel.Any(
                CreateFamilyModel(Family17h, 0x00),
                CreateFamilyModel(Family17h, 0x01),
                CreateFamilyModel(Family17h, 0x08)))
            {
                profile = s_profileC;

                return true;
            }

            if (familyModel.Any(
                CreateFamilyModel(Family17h, 0x10),
                CreateFamilyModel(Family17h, 0x11),
                CreateFamilyModel(Family17h, 0x18),
                CreateFamilyModel(Family17h, 0x20)))
            {
                profile = s_profileD;

                return true;
            }

            if (familyModel.Any(
                CreateFamilyModel(Family17h, 0x30),
                CreateFamilyModel(Family17h, 0x31),
                CreateFamilyModel(Family17h, 0x70),
                CreateFamilyModel(Family17h, 0x71),
                CreateFamilyModel(Family19h, 0x00),
                CreateFamilyModel(Family19h, 0x01),
                CreateFamilyModel(Family19h, 0x08),
                CreateFamilyModel(Family19h, 0x09),
                CreateFamilyModel(Family19h, 0x20),
                CreateFamilyModel(Family19h, 0x21)))
            {
                profile = s_profileA;

                return true;
            }

            if (familyModel.Any(
                CreateFamilyModel(Family17h, 0x60),
                CreateFamilyModel(Family17h, 0x68),
                CreateFamilyModel(Family17h, 0x90)))
            {
                profile = s_profileB3;

                return true;
            }

            if (familyModel.Any(
                CreateFamilyModel(Family17h, 0xA0),
                CreateFamilyModel(Family19h, 0x40),
                CreateFamilyModel(Family19h, 0x41),
                CreateFamilyModel(Family19h, 0x44),
                CreateFamilyModel(Family19h, 0x50),
                CreateFamilyModel(Family19h, 0x51),
                CreateFamilyModel(Family19h, 0x58),
                CreateFamilyModel(Family19h, 0x70),
                CreateFamilyModel(Family19h, 0x74),
                CreateFamilyModel(Family19h, 0x75),
                CreateFamilyModel(Family19h, 0x78),
                CreateFamilyModel(Family1Ah, 0x20),
                CreateFamilyModel(Family1Ah, 0x21),
                CreateFamilyModel(Family1Ah, 0x24)))
            {
                profile = s_profileB0;

                return true;
            }

            if (familyModel.Any(
                CreateFamilyModel(Family19h, 0x10),
                CreateFamilyModel(Family19h, 0x11),
                CreateFamilyModel(Family19h, 0x18),
                CreateFamilyModel(Family19h, 0x19),
                CreateFamilyModel(Family19h, 0x60),
                CreateFamilyModel(Family19h, 0x61),
                CreateFamilyModel(Family19h, 0xA0),
                CreateFamilyModel(Family19h, 0xA1),
                CreateFamilyModel(Family1Ah, 0x40),
                CreateFamilyModel(Family1Ah, 0x41),
                CreateFamilyModel(Family1Ah, 0x44)))
            {
                profile = s_profileE;

                return true;
            }

            profile = null;

            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates family model.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>A new family model instance.</returns>
        private static int CreateFamilyModel(int family, int model)
        {
            const int familyShift = 8;

            return family << familyShift | model;
        }

        #endregion
    }
}
