// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Monitoring
{
    /// <summary>
    /// Captures the first restorable state of fan controls and restores it before their owner is released.
    /// </summary>
    public sealed class FanControlStateRestorer
    {
        #region Fields

        /// <summary>
        /// Stores captured control modes and optional manual targets awaiting restoration.
        /// </summary>
        private readonly List<FanControlRestoreState> _states = new();

        /// <summary>
        /// Serializes snapshot capture and updates to the restoration list.
        /// </summary>
        private readonly object                      _syncRoot = new();

        /// <summary>
        /// Records whether a restoration pass is using the captured states.
        /// </summary>
        private bool _restoring;

        #endregion

        #region Public

        /// <summary>
        /// Captures the first restorable state observed for a fan control.
        /// </summary>
        /// <param name="control">The fan control whose current mode and target are captured.</param>
        /// <returns><see langword="true"/> when the state is already captured or can be restored later.</returns>
        public bool TryCapture(IFanControl control)
        {
            if (control == null)
            {
                return false;
            }

            lock (_syncRoot)
            {
                if (_restoring)
                {
                    return true;
                }

                // Check if the state for this control is already captured by reference or by ID (if available).
                if (_states.Any(state =>
                    ReferenceEquals(state.Control, control)
                 || (!string.IsNullOrWhiteSpace(control.ID)
                  && string.Equals(state.Control.ID, control.ID, StringComparison.OrdinalIgnoreCase))))
                {
                    return true;
                }

                int? dutyPercent = null;

                // Capture the active manual target, falling back to the available duty reading.
                switch (control.CurrentMode)
                {
                    case FanControlMode.ManualDuty:
                    {
                        var targetPercent = control.ManualDutyPercent ?? control.CurrentDutyPercent;

                        if (!control.CanSetManualDuty
                         || !targetPercent.HasValue
                         || double.IsNaN(targetPercent.Value)
                         || double.IsInfinity(targetPercent.Value))
                        {
                            return false;
                        }

                        dutyPercent = Math.Min(
                            100,
                            Math.Max(0, (int)Math.Round(targetPercent.Value)));
                    } break;
                    case FanControlMode.Automatic:
                    {
                        if (!control.CanSetAutomaticMode)
                        {
                            return false;
                        }
                    } break;
                    case FanControlMode.Curve:
                    case FanControlMode.Off:
                    {
                        if (control.SupportedModes?.Contains(control.CurrentMode) != true)
                        {
                            return false;
                        }
                    } break;
                    default:
                        return false;
                }

                _states.Add(new FanControlRestoreState(control, control.CurrentMode, dutyPercent));

                return true;
            }
        }

        /// <summary>
        /// Restores every captured fan-control state through its owning controller.
        /// </summary>
        /// <param name="controller">The controller receiving the saved mode and manual-target commands.</param>
        /// <param name="controls">The current controls owned by the controller.</param>
        /// <returns><see langword="true"/> when every captured state was restored; otherwise, <see langword="false"/>.</returns>
        public bool TryRestore(IFanControlController controller, IEnumerable<IControl> controls)
        {
            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            if (controls == null)
            {
                throw new ArgumentNullException(nameof(controls));
            }

            var liveControls = controls.OfType<IFanControl>().ToArray();

            FanControlRestoreState[] states;
            var failedStates = new List<FanControlRestoreState>();

            lock (_syncRoot)
            {
                states = _states.ToArray();
                _restoring = true;
            }

            bool succeeded = true;

            try
            {
                // Restore each saved control mode and target in reverse capture order.
                for (int i = states.Length - 1; i >= 0; --i)
                {
                    var state = states[i];

                    var control = liveControls.FirstOrDefault(item => ReferenceEquals(item, state.Control))
                        ?? liveControls.FirstOrDefault(item =>
                            !string.IsNullOrWhiteSpace(state.Control.ID)
                         && string.Equals(item.ID, state.Control.ID, StringComparison.OrdinalIgnoreCase));

                    if (control == null)
                    {
                        succeeded = false;

                        failedStates.Add(state);
                        continue;
                    }

                    try
                    {
                        if (!Restore(controller, control, state))
                        {
                            succeeded = false;

                            failedStates.Add(state);
                        }
                    }
                    catch
                    {
                        succeeded = false;

                        failedStates.Add(state);
                    }
                }
            }
            finally
            {
                lock (_syncRoot)
                {
                    _states.Clear();
                    _states.AddRange(failedStates);

                    _restoring = false;
                }
            }

            return succeeded;
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies a captured mode and its optional manual target through the supplied controller.
        /// </summary>
        /// <param name="controller">The controller receiving the restoration command.</param>
        /// <param name="control">The current control matching the saved state.</param>
        /// <param name="state">The captured mode and manual target.</param>
        /// <returns>Whether the matching restoration command succeeded.</returns>
        private static bool Restore(
            IFanControlController controller,
            IFanControl control,
            FanControlRestoreState state)
        {
            switch (state.Mode)
            {
                case FanControlMode.ManualDuty when state.DutyPercent.HasValue:
                    return controller.TrySetManualFanDutyPercent(control, state.DutyPercent.Value);
                case FanControlMode.Automatic:
                    return controller.TrySetAutomaticFanControl(control);
                case FanControlMode.Curve:
                case FanControlMode.Off:
                    return controller.TrySetFanControlMode(control, state.Mode);
                default:
                    return false;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores a control reference, captured mode and optional manual target.
        /// </summary>
        private sealed class FanControlRestoreState
        {
            #region Constructor

            /// <summary>
            /// Stores the supplied control reference, mode and manual target.
            /// </summary>
            /// <param name="control">The captured control reference.</param>
            /// <param name="mode">The captured operating mode.</param>
            /// <param name="dutyPercent">The captured manual target, or null for other modes.</param>
            public FanControlRestoreState(IFanControl control, FanControlMode mode, int? dutyPercent)
            {
                Control     = control;
                Mode        = mode;
                DutyPercent = dutyPercent;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the captured control reference.
            /// </summary>
            public IFanControl Control { get; }

            /// <summary>
            /// Gets the captured manual target, or null for other modes.
            /// </summary>
            public int? DutyPercent { get; }

            /// <summary>
            /// Gets the captured operating mode.
            /// </summary>
            public FanControlMode Mode { get; }

            #endregion
        }

        #endregion
    }
}
