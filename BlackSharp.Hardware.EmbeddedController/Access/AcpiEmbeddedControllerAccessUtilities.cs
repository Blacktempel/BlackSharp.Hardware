// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Provides reusable operations for ACPI embedded controller access.
    /// </summary>
    static class AcpiEmbeddedControllerAccessUtilities
    {
        #region Fields

        /// <summary>
        /// Defines the fixed BIOS mailbox index port value used by this component.
        /// </summary>
        private const ushort BiosMailboxIndexPort      = 0x0910;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox status register.
        /// </summary>
        private const byte   BiosMailboxStatusRegister = 0x82;

        /// <summary>
        /// Defines the fixed BIOS mailbox wait limit value used by this component.
        /// </summary>
        private const int    BiosMailboxWaitLimit      = 0x7530;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to get SMI access.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="configuredAccess">The configured access used by the operation.</param>
        /// <param name="smiAccess">When this method returns, contains the SMI access result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetSmiAccess(
            IMainboardChipAccess access,
            ISmiCallAccess configuredAccess,
            out ISmiCallAccess smiAccess)
        {
            smiAccess = configuredAccess ?? access as ISmiCallAccess;

            if (smiAccess == null && access is DriverMainboardChipAccess driverAccess)
            {
                smiAccess = new DriverHardwareAccess(driverAccess.Device);
            }

            return smiAccess != null;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox register.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryReadBiosMailboxRegister(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            byte register,
            out byte value)
        {
            return externalAccess.TryReadEmbeddedControllerByte(
                null,
                BiosMailboxIndexPort,
                register,
                0,
                AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo,
                out value);
        }

        /// <summary>
        /// Attempts to wait BIOS mailbox ready.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryWaitBiosMailboxReady(IAcpiEmbeddedControllerExternalAccess externalAccess)
        {
            // The BIOS owns the mailbox while its status byte is nonzero. Read that byte at most
            // BiosMailboxWaitLimit times, stopping when it becomes zero.
            for (int attempt = 0; attempt < BiosMailboxWaitLimit; ++attempt)
            {
                if (!TryReadBiosMailboxRegister(externalAccess, BiosMailboxStatusRegister, out var value))
                {
                    return false;
                }

                if (value == 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to write BIOS mailbox register.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryWriteBiosMailboxRegister(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            byte register,
            byte value)
        {
            return externalAccess.TryWriteEmbeddedControllerByte(
                null,
                BiosMailboxIndexPort,
                register,
                0,
                AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo,
                value);
        }

        #endregion
    }
}
