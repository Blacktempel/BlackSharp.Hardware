// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.EmbeddedController.FanControl.Dell
{
    /// <summary>
    /// Serializes Dell firmware fan-mode changes and per-fan speed requests.
    /// </summary>
    internal sealed class DellSmiFanControlSession : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Stores the SMI transport used by this fan-control session.
        /// </summary>
        /// <param name="access">The Dell firmware transport.</param>
        /// <exception cref="ArgumentNullException"><paramref name="access"/> is <see langword="null"/>.</exception>
        public DellSmiFanControlSession(ISmiCallAccess access)
        {
            Access = access ?? throw new ArgumentNullException(nameof(access));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the command that reads one fan's selected speed level.
        /// </summary>
        private const ushort ReadLevelCommand = 0x00A3;

        /// <summary>
        /// Identifies the command that writes one fan's selected speed level.
        /// </summary>
        internal const ushort WriteLevelCommand = 0x01A3;

        /// <summary>
        /// Identifies the primary command that disables firmware fan management.
        /// </summary>
        private const ushort DisableAutomaticCommand = 0x30A3;

        /// <summary>
        /// Identifies the primary command that enables firmware fan management.
        /// </summary>
        private const ushort EnableAutomaticCommand = 0x31A3;

        /// <summary>
        /// Identifies the alternate command that disables firmware fan management.
        /// </summary>
        private const ushort DisableAutomaticAlternateCommand = 0x34A3;

        /// <summary>
        /// Identifies the alternate command that enables firmware fan management.
        /// </summary>
        private const ushort EnableAutomaticAlternateCommand = 0x35A3;

        /// <summary>
        /// Defines the largest speed level accepted by manual requests.
        /// </summary>
        internal const int MaximumManualLevel = 2;

        /// <summary>
        /// Defines the byte range of current fan-level responses.
        /// </summary>
        private const ushort MaximumReportedLevel = byte.MaxValue;

        /// <summary>
        /// Defines the number of Dell fan slots inspected by this session.
        /// </summary>
        internal const byte FanSlotCount = 8;

        /// <summary>
        /// Serializes firmware mode and speed operations for this transport.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Holds the fan indices that returned recognized current-level readings.
        /// </summary>
        private readonly HashSet<byte> _knownFans = new();

        /// <summary>
        /// Holds the automatic command paired with the successful disable command.
        /// </summary>
        private ushort _automaticCommand;

        /// <summary>
        /// Holds the last successfully selected firmware fan-control mode.
        /// </summary>
        private MainboardFanControlMode _mode = MainboardFanControlMode.Unknown;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the firmware transport used by this session.
        /// </summary>
        public ISmiCallAccess Access { get; }

        /// <summary>
        /// Gets the last successfully selected global firmware fan-control mode.
        /// </summary>
        public MainboardFanControlMode CurrentMode
        {
            get
            {
                lock (_syncRoot)
                {
                    return _mode;
                }
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Attempts to read a recognized current speed level for one fan.
        /// </summary>
        /// <param name="fanIndex">The zero-based fan index.</param>
        /// <param name="level">Receives the reported speed level.</param>
        /// <returns>Whether the firmware reports the fan.</returns>
        public bool TryReadLevel(byte fanIndex, out byte level)
        {
            lock (_syncRoot)
            {
                level = 0;

                try
                {
                    if (!Access.TryExecuteSmiCall(ReadLevelCommand, fanIndex, out var result)
                     || result > MaximumReportedLevel
                     || result == ReadLevelCommand)
                    {
                        return false;
                    }

                    level = (byte)result;
                    _knownFans.Add(fanIndex);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Selects manual mode and writes the requested fan level.
        /// </summary>
        /// <remarks>
        /// First entry into manual mode sets all detected fans to their maximum standard level.
        /// </remarks>
        /// <param name="fanIndex">The zero-based fan index.</param>
        /// <param name="level">The manual fan level, from zero through two.</param>
        /// <returns>Whether both the mode selection and the speed write succeed.</returns>
        public bool TrySetLevel(byte fanIndex, int level)
        {
            lock (_syncRoot)
            {
                if (level < 0 || level > MaximumManualLevel || !TryReadLevel(fanIndex, out _))
                {
                    return false;
                }

                bool changedMode = _mode != MainboardFanControlMode.ManualDuty;

                if (!TryEnterManualMode())
                {
                    return false;
                }

                var argument = (ushort)(fanIndex | (level << 8));

                if (TryWrite(WriteLevelCommand, argument))
                {
                    return true;
                }

                if (changedMode)
                {
                    TrySetAutomatic();
                }

                return false;
            }
        }

        /// <summary>
        /// Selects global manual mode for an available fan.
        /// </summary>
        /// <remarks>
        /// First entry into manual mode sets all detected fans to their maximum standard level.
        /// </remarks>
        /// <param name="fanIndex">The zero-based fan index.</param>
        /// <returns>Whether the fan exists and manual mode is selected.</returns>
        public bool TrySetManual(byte fanIndex)
        {
            lock (_syncRoot)
            {
                return TryReadLevel(fanIndex, out _) && TryEnterManualMode();
            }
        }

        /// <summary>
        /// Restores global firmware fan management for all fans.
        /// </summary>
        /// <returns>Whether the firmware accepts the automatic command.</returns>
        public bool TrySetAutomatic()
        {
            lock (_syncRoot)
            {
                var command = _automaticCommand;

                if (command == 0)
                {
                    command = EnableAutomaticCommand;

                    if (!TryWrite(command, 0))
                    {
                        command = EnableAutomaticAlternateCommand;

                        if (!TryWrite(command, 0))
                        {
                            return false;
                        }
                    }
                }
                else if (!TryWrite(command, 0))
                {
                    return false;
                }

                _automaticCommand = command;
                _mode             = MainboardFanControlMode.AutomaticTemperature;

                return true;
            }
        }

        /// <summary>
        /// Attempts to restore firmware fan management when this session selected manual mode.
        /// </summary>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_mode == MainboardFanControlMode.ManualDuty)
                {
                    TrySetAutomatic();
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Selects a disable command, records its automatic command and initializes detected fans to maximum.
        /// </summary>
        /// <returns>Whether manual mode and the initial fan levels were set.</returns>
        private bool TryEnterManualMode()
        {
            if (_mode == MainboardFanControlMode.ManualDuty)
            {
                return true;
            }

            if (!TryCollectAvailableFans(out var fans))
            {
                return false;
            }

            ushort command   = DisableAutomaticCommand;
            ushort automatic = EnableAutomaticCommand;

            if (_automaticCommand == EnableAutomaticAlternateCommand)
            {
                command   = DisableAutomaticAlternateCommand;
                automatic = EnableAutomaticAlternateCommand;
            }

            if (!TryWrite(command, 0))
            {
                if (command == DisableAutomaticAlternateCommand || !TryWrite(DisableAutomaticAlternateCommand, 0))
                {
                    return false;
                }

                automatic = EnableAutomaticAlternateCommand;
            }

            _automaticCommand = automatic;
            _mode             = MainboardFanControlMode.ManualDuty;

            if (!TryInitializeFanLevels(fans))
            {
                TrySetAutomatic();
                return false;
            }

            return true;
        }

        /// <summary>
        /// Queries Dell fan slots and collects the currently available fans.
        /// </summary>
        /// <param name="fans">Receives the available fan indices.</param>
        /// <returns>Whether at least one fan is available and all previously recognized fans still respond.</returns>
        private bool TryCollectAvailableFans(out byte[] fans)
        {
            var available = new List<byte>();

            // Query each Dell fan slot and collect valid readings, rejecting a lost known fan.
            for (byte fan = 0; fan < FanSlotCount; ++fan)
            {
                if (TryReadLevel(fan, out _))
                {
                    available.Add(fan);
                }
                else if (_knownFans.Contains(fan))
                {
                    fans = Array.Empty<byte>();
                    return false;
                }
            }

            fans = available.ToArray();
            return fans.Length > 0;
        }

        /// <summary>
        /// Sets each supplied fan to its maximum standard level.
        /// </summary>
        /// <param name="fans">The fan indices collected by read-only discovery.</param>
        /// <returns>Whether every maximum-level write succeeds.</returns>
        private bool TryInitializeFanLevels(IReadOnlyList<byte> fans)
        {
            // Write the maximum standard level to each fan collected by discovery.
            foreach (var fan in fans)
            {
                if (!TryWrite(WriteLevelCommand, (ushort)(fan | (MaximumManualLevel << 8))))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Submits a firmware write and converts transport exceptions to failure.
        /// </summary>
        /// <param name="command">The Dell SMI command.</param>
        /// <param name="argument">The command argument.</param>
        /// <returns>Whether the transport accepts the write.</returns>
        private bool TryWrite(ushort command, ushort argument)
        {
            try
            {
                return Access.TryWriteSmiCall(command, argument);
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }
}
