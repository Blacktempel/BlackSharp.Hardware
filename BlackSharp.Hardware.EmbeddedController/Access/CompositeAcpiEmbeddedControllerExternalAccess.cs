// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Provides the composite ACPI embedded controller external access implementation used by the hardware monitoring
    /// system.
    /// </summary>
    public sealed class CompositeAcpiEmbeddedControllerExternalAccess :
        IAcpiEmbeddedControllerExternalAccess, IEmbeddedControllerMmioAccess, IToshibaTvalzFanAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CompositeAcpiEmbeddedControllerExternalAccess"/> class.
        /// </summary>
        /// <param name="accessors">The accessors used by the operation.</param>
        public CompositeAcpiEmbeddedControllerExternalAccess(params IAcpiEmbeddedControllerExternalAccess[] accessors)
        {
            _accessors = accessors ?? Array.Empty<IAcpiEmbeddedControllerExternalAccess>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known accessors entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<IAcpiEmbeddedControllerExternalAccess> _accessors;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryReadFan(byte fanIndex, out ushort rpm)
        {
            // Try to read the fan speed from any of the accessors that support the Toshiba Tvalz fan access interface.
            foreach (var accessor in _accessors)
            {
                if (accessor is IToshibaTvalzFanAccess toshibaAccess
                 && toshibaAccess.TryReadFan(fanIndex, out rpm))
                {
                    return true;
                }
            }

            rpm = 0;

            return false;
        }

        /// <inheritdoc/>
        public bool TryReadEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            out byte value)
        {
            // Accessors are ordered from the most direct implementation to platform-specific fallbacks. The first one
            // that understands the requested access kind owns the result.
            foreach (var accessor in _accessors)
            {
                if (accessor != null && accessor.TryReadEmbeddedControllerByte(chip, profileID, register, index, accessKind, out value))
                {
                    return true;
                }
            }

            value = 0;

            return false;
        }

        /// <inheritdoc/>
        public bool TryWriteEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            byte value)
        {
            // Only accessors that explicitly support MMIO may participate; port-I/O and vendor-mailbox implementations
            // cannot safely reinterpret an MMIO request.
            foreach (var accessor in _accessors)
            {
                if (accessor != null && accessor.TryWriteEmbeddedControllerByte(chip, profileID, register, index, accessKind, value))
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool TryReadEmbeddedControllerMmioValue(
            EmbeddedControllerMmioReadKind kind,
            uint registerOffset,
            byte width,
            out ulong value)
        {
            foreach (var accessor in _accessors)
            {
                if (accessor is IEmbeddedControllerMmioAccess mmioAccess
                 && mmioAccess.TryReadEmbeddedControllerMmioValue(kind, registerOffset, width, out value))
                {
                    return true;
                }
            }

            value = 0;

            return false;
        }

        #endregion
    }
}
