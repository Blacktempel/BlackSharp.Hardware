// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Models;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Synchronization;
using System.Diagnostics.CodeAnalysis;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Provides the driver mainboard chip access implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class DriverMainboardChipAccess : IMainboardChipAccess, IMainboardChipAccessLockProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverMainboardChipAccess"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public DriverMainboardChipAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        private readonly DriverDevice _device;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object       _detectionLock = new();

        /// <summary>
        /// Stores the detection requested state associated with this instance.
        /// </summary>
        private bool                  _detectionRequested;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the device.
        /// </summary>
        public DriverDevice Device => _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
        {
            chips = Array.Empty<MainboardChipDevice>();

            if (!TryEnsureMainboardChipDetection(out failure)
             || !_device.TryGetMainboardChipIdentificationResults(out var detectedChips, out failure))
            {
                return false;
            }

            var result = new List<MainboardChipDevice>(detectedChips.Count);

            HardwareLog.Debug($"Mainboard chip identification returned {detectedChips.Count} chip(s).");

            // Resolve every native chip result into its managed identity and transport description.
            for (int i = 0; i < detectedChips.Count; ++i)
            {
                var identity = MainboardChipNameResolver.Resolve(detectedChips[i]);
                var chip     = new MainboardChipDevice(detectedChips[i].ChipHandle, detectedChips[i], identity);

                result.Add(chip);

                HardwareLog.Debug($"Mainboard chip #{i} (handle=0x{detectedChips[i].ChipHandle:X8}): vendor={identity.VendorName}({identity.Vendor}), chip={identity.ChipName}({identity.Chip}), raw=0x{detectedChips[i].RawChipID:X8}, revision=0x{detectedChips[i].RawRevision:X}, access={detectedChips[i].AccessKind}, runtime=0x{detectedChips[i].RuntimeIndexPort:X4}/0x{detectedChips[i].RuntimeDataPort:X4}, bank=0x{detectedChips[i].RuntimeBankPort:X4}.");
            }

            chips = result;

            return true;
        }

        /// <inheritdoc/>
        public IDisposable AcquireIsaBusAccess()
        {
            return DriverHardwareAccessMutexes.AcquireIsaBusAccess();
        }

        /// <inheritdoc/>
        public bool TryReadRegister(
            uint chipIndex,
            MainboardChipRegisterSpace space,
            byte registerIndex,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            out byte value,
            out DriverIoctlFailure? failure)
        {
            if (!_device.TryReadMainboardChipRegister(chipIndex, space, registerIndex, bank, flags, out value, out failure))
            {
                return false;
            }

            HardwareLog.Trace($"Mainboard register read: chip=#{chipIndex}, space={space}, bank=0x{bank:X2}, register=0x{registerIndex:X2}, flags=0x{(uint)flags:X8}, value=0x{value:X2}.");

            return true;
        }

        /// <inheritdoc/>
        public bool TryWriteRegister(
            uint chipIndex,
            MainboardChipRegisterSpace space,
            byte registerIndex,
            byte value,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            out DriverIoctlFailure? failure)
        {
            HardwareLog.Debug($"Mainboard register write: chip=#{chipIndex}, space={space}, bank=0x{bank:X2}, register=0x{registerIndex:X2}, flags=0x{(uint)flags:X8}, value=0x{value:X2}.");

            return _device.TryWriteMainboardChipRegister(chipIndex, space, registerIndex, value, bank, flags, out failure);
        }

        #endregion

        #region Private

        /// <summary>
        /// Ensures mainboard chip detection.
        /// </summary>
        private bool TryEnsureMainboardChipDetection(out DriverIoctlFailure? failure)
        {
            failure = null;

            if (_detectionRequested)
            {
                return true;
            }

            lock (_detectionLock)
            {
                if (_detectionRequested)
                {
                    return true;
                }

                if (!_device.TryDetectMainboardChips(out var chipCount, out failure))
                {
                    return false;
                }

                HardwareLog.Debug($"Mainboard chip detection requested explicitly. Detected {chipCount} chip(s).");

                _detectionRequested = true;

                return true;
            }
        }

        #endregion
    }
}
