// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.EmbeddedController.Models;
using System.Runtime.CompilerServices;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.EmbeddedControllerHardwareProvider>;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Decodes Legion readings and serializes one logical writer per shared driver device.
    /// </summary>
    internal sealed class DriverLenovoLegionEcAccess : ILenovoLegionEcAccess
    {
        #region Constructor

        /// <summary>
        /// Stores the caller-owned driver device used for raw EC operations.
        /// </summary>
        /// <param name="device">The caller-owned native device.</param>
        private DriverLenovoLegionEcAccess(DriverDevice device)
        {
            _device = device;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Shares logical ownership across providers using the same driver device instance.
        /// </summary>
        private static readonly ConditionalWeakTable<DriverDevice, DriverLenovoLegionEcAccess> s_instances = new();

        /// <summary>
        /// Stores the caller-owned device whose native handle retains captured fan tables.
        /// </summary>
        private readonly DriverDevice               _device;

        /// <summary>
        /// Serializes raw queries, conversions and logical-owner changes for this device.
        /// </summary>
        private readonly object                     _synchronization = new();

        /// <summary>
        /// Decodes profile units and retains exact successful percentage requests.
        /// </summary>
        private readonly LenovoLegionEcStateDecoder _decoder         = new();

        /// <summary>
        /// Identifies the logical caller with native write attempts still awaiting restoration.
        /// </summary>
        private Guid                                _ownerSessionID;

        /// <summary>
        /// Identifies this adapter's fan write attempts that may still require restoration.
        /// </summary>
        private uint                                _pendingFanMask;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryReadState(Guid sessionID, out LenovoLegionEcState state)
        {
            lock (_synchronization)
            {
                state = null;

                if (!TryReadPacket(out var packet))
                {
                    return false;
                }

                var pending = sessionID != Guid.Empty && sessionID == _ownerSessionID ? _pendingFanMask : 0;

                state = _decoder.Decode(packet, pending);

                return true;
            }
        }

        /// <inheritdoc/>
        public bool TrySetDuty(Guid sessionID, byte fanIndex, byte dutyPercent, out bool restorationPending)
        {
            lock (_synchronization)
            {
                restorationPending = false;

                if (sessionID == Guid.Empty || fanIndex > 1 || dutyPercent > 100
                 || (_ownerSessionID != Guid.Empty && _ownerSessionID != sessionID))
                {
                    return false;
                }

                if (!TryReadPacket(out var packet))
                {
                    return false;
                }

                var maximumRaw = fanIndex == 0 ? packet.Fan1MaximumRaw : packet.Fan2MaximumRaw;

                if (!LenovoLegionEcStateDecoder.TryGetRawTarget(maximumRaw, dutyPercent, out var targetRaw))
                {
                    HardwareLog.Warn(
                        $"Lenovo Legion EC target has no valid original maximum: fan={fanIndex}, maximumRaw={maximumRaw}.");

                    return false;
                }

                // Retain ownership before the native attempt because a failed write can leave a partial table update.
                _ownerSessionID     = sessionID;
                _pendingFanMask    |= 1U << fanIndex;

                restorationPending = true;

                if (!_device.TrySetLenovoLegionFanTarget(fanIndex, targetRaw, maximumRaw, out var failure))
                {
                    HardwareLog.Warn(
                        $"Lenovo Legion EC raw target write failed: fan={fanIndex}, targetRaw={targetRaw}, "
                      + $"expectedMaximumRaw={maximumRaw}. {failure}");

                    // A completed rollback has no remaining manual bit; an unavailable recovery query retains the attempt.
                    if (TryReadPacket(out _))
                    {
                        restorationPending = _ownerSessionID == sessionID && (_pendingFanMask & (1U << fanIndex)) != 0;
                    }

                    return false;
                }

                _decoder.RememberTarget(fanIndex, dutyPercent, targetRaw, maximumRaw);

                return true;
            }
        }

        /// <inheritdoc/>
        public bool TryRestore(Guid sessionID, byte fanIndex)
        {
            lock (_synchronization)
            {
                if (sessionID == Guid.Empty || fanIndex > 1
                 || (_ownerSessionID != Guid.Empty && _ownerSessionID != sessionID))
                {
                    return false;
                }

                if (_ownerSessionID == Guid.Empty || (_pendingFanMask & (1U << fanIndex)) == 0)
                {
                    return true;
                }

                if (!_device.TryRestoreLenovoLegionFan(fanIndex, out var failure))
                {
                    HardwareLog.Warn($"Lenovo Legion EC raw table restoration failed: fan={fanIndex}. {failure}");

                    return false;
                }

                _pendingFanMask &= ~(1U << fanIndex);
                _decoder.ForgetTarget(fanIndex);

                if (_pendingFanMask == 0)
                {
                    ForgetOwner();
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public bool TryRelease(Guid sessionID)
        {
            lock (_synchronization)
            {
                if (sessionID == Guid.Empty || (_ownerSessionID != Guid.Empty && _ownerSessionID != sessionID))
                {
                    return false;
                }

                if (_ownerSessionID == Guid.Empty)
                {
                    return true;
                }

                if (!_device.TryReleaseLenovoLegionFanControl(out var failure))
                {
                    HardwareLog.Warn($"Lenovo Legion EC raw session release failed. {failure}");

                    return false;
                }

                ForgetOwner();

                return true;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Returns the adapter that coordinates logical writers for the supplied device instance.
        /// </summary>
        /// <param name="device">The caller-owned native device.</param>
        /// <returns>The shared adapter.</returns>
        /// <exception cref="ArgumentNullException">
        /// The supplied device is null.
        /// </exception>
        internal static DriverLenovoLegionEcAccess GetShared(DriverDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            return s_instances.GetValue(device, CreateAdapter);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the adapter retained by the weak device-keyed table.
        /// </summary>
        /// <param name="device">The caller-owned native device.</param>
        /// <returns>The adapter for this device.</returns>
        private static DriverLenovoLegionEcAccess CreateAdapter(DriverDevice device)
        {
            return new DriverLenovoLegionEcAccess(device);
        }

        /// <summary>
        /// Queries raw telemetry and removes local pending bits that the native controller no longer reports.
        /// </summary>
        /// <param name="packet">Receives the raw response on success.</param>
        /// <returns>Whether the native query and packet validation succeeded.</returns>
        private bool TryReadPacket(out LenovoLegionEcPacket packet)
        {
            if (!_device.TryReadLenovoLegionEcState(out packet, out var failure))
            {
                HardwareLog.Debug($"Lenovo Legion EC raw state query failed. {failure}");

                return false;
            }

            _pendingFanMask &= packet.ManualMask;

            if (_pendingFanMask == 0)
            {
                ForgetOwner();
            }

            return true;
        }

        /// <summary>
        /// Clears the logical owner, pending attempts and cached exact target percentages.
        /// </summary>
        private void ForgetOwner()
        {
            _ownerSessionID = Guid.Empty;
            _pendingFanMask = 0;

            _decoder.ForgetTargets();
        }

        #endregion
    }
}
