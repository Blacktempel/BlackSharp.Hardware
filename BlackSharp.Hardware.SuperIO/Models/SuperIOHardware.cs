// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Reader;
using BlackSharp.Hardware.SuperIO.Reporting;
using System.Globalization;
using System.Runtime.ExceptionServices;

namespace BlackSharp.Hardware.SuperIO.Models
{
    /// <summary>
    /// Provides the super I/O hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SuperIOHardware :
        IHardware,
        IHardwareReportProvider,
        IFanControlController,
        IFanControlRefreshableHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardware"/> class.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="fanControlBackend">The fan control backend used by the operation.</param>
        public SuperIOHardware(MainboardChipDevice chip, SuperIOReader reader, SuperIOFanControlBackend fanControlBackend)
            : this(chip, reader, fanControlBackend, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardware"/> class.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="fanControlBackend">The fan control backend used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="chip"/> is <see langword="null"/>.
        /// </exception>
        public SuperIOHardware(
            MainboardChipDevice chip,
            SuperIOReader reader,
            SuperIOFanControlBackend fanControlBackend,
            SensorLifecycleOptions sensorLifecycleOptions)
        {
            _chip              = chip              ?? throw new ArgumentNullException(nameof(chip             ));
            _reader            = reader            ?? throw new ArgumentNullException(nameof(reader           ));
            _fanControlBackend = fanControlBackend ?? throw new ArgumentNullException(nameof(fanControlBackend));

            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);

            Refresh();

            RefreshFanControls();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the chip state associated with this instance.
        /// </summary>
        private readonly MainboardChipDevice              _chip;

        /// <summary>
        /// Stores the fan control backend state associated with this instance.
        /// </summary>
        private readonly SuperIOFanControlBackend         _fanControlBackend;
        private readonly List<MainboardFanControlChannel> _fanControls = new();

        /// <summary>
        /// Stores the set of fan-control channel IDs that have been changed successfully through this hardware instance.
        /// </summary>
        private readonly HashSet<string> _changedFanControlIDs = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly SuperIOReader                    _reader;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection        _sensors;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => HardwareIDUtilities.CombineSegments(HardwareIDSegments.SuperIO, _chip.Index.ToString(CultureInfo.InvariantCulture));

        /// <inheritdoc/>
        public string Name => _reader.Mainboard.ProductName;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.SuperIO;

        /// <inheritdoc/>
        public string Manufacturer => string.IsNullOrWhiteSpace(_reader.Mainboard.Manufacturer)
            ? _chip.Identity.VendorName
            : _reader.Mainboard.Manufacturer;

        /// <inheritdoc/>
        public string Model => _chip.Identity.ChipName;

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => _fanControls;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <summary>
        /// Attempts to restore each changed fan channel.
        /// </summary>
        /// <exception cref="AggregateException">Thrown when several channel restorations throw.</exception>
        /// <remarks>A single channel restoration exception is rethrown after all attempts.</remarks>
        public void Dispose()
        {
            List<Exception> failures = null;

            // Attempt each changed channel and keep failed channels eligible for a later retry.
            foreach (var control in _fanControls.Where(control => _changedFanControlIDs.Contains(control.ChannelID)).ToArray())
            {
                try
                {
                    if (_fanControlBackend.TryRestoreFanControl(control))
                    {
                        _changedFanControlIDs.Remove(control.ChannelID);
                    }
                }
                catch (Exception ex)
                {
                    (failures ??= new List<Exception>()).Add(ex);
                }
            }

            if (failures?.Count == 1)
            {
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
            }

            if (failures?.Count > 1)
            {
                throw new AggregateException(failures);
            }
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            return SuperIOHardwareReportBuilder.Build(_chip, _reader);
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            try
            {
                RefreshSensors();
            }
            catch
            {
                // Keep the previous sensor values when a sensor refresh fails.
            }
        }

        /// <inheritdoc/>
        public void RefreshFanControls()
        {
            try
            {
                // Fan-control topology and policy metadata are static for the lifetime of this hardware object. Let
                // supported providers refresh mutable register state without rebuilding channels and nested models.
                if (_fanControls.Count > 0
                 && _fanControlBackend.TryRefreshFanControlStates(_chip, _fanControls))
                {
                    return;
                }

                var controls = _fanControlBackend.GetFanControls(_chip);

                MainboardFanControlCollection.Synchronize(_fanControls, controls);
            }
            catch
            {
                // Preserve the previous control list when enumeration fails.
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Refreshes sensors.
        /// </summary>
        private void RefreshSensors()
        {
            var readings = _reader.ReadSensors(_chip);

            _sensors.Synchronize(
                readings,
                sensor => MainboardSensorIDUtilities.GetOrCreateID(sensor, HardwareIDSegments.SuperIO, _chip.Index));
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetAutomaticFanControl(IFanControl control)
        {
            RememberChangedFanControl(control);

            return ((IFanControlController)_fanControlBackend).TrySetAutomaticFanControl(control);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            RememberChangedFanControl(control);

            return ((IFanControlController)_fanControlBackend).TrySetFanControlMode(control, mode);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            RememberChangedFanControl(control);

            return ((IFanControlController)_fanControlBackend).TrySetManualFanDutyPercent(control, dutyPercent);
        }

        /// <summary>
        /// Remembers a fan-control channel changed successfully through this hardware instance.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        private void RememberChangedFanControl(IFanControl control)
        {
            if (control is MainboardFanControlChannel channel
             && _fanControls.Contains(channel))
            {
                _changedFanControlIDs.Add(channel.ChannelID);
            }
        }

        #endregion
    }
}
