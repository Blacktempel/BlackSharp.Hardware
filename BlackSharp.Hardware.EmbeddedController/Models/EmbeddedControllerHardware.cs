// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.EmbeddedController.Reporting;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Models;
using System.Globalization;

namespace BlackSharp.Hardware.EmbeddedController.Models
{
    /// <summary>
    /// Provides the embedded controller hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class EmbeddedControllerHardware :
        IHardware,
        IHardwareReportProvider,
        IFanControlController,
        IFanControlRefreshableHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardware"/> class.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="fanControlBackend">The fan control backend used by the operation.</param>
        /// <param name="superIOFanControlBackend">The super I/O fan control backend used by the operation.</param>
        public EmbeddedControllerHardware(
            MainboardChipDevice chip,
            EmbeddedControllerReader reader,
            EmbeddedControllerFanControlBackend fanControlBackend,
            SuperIOFanControlBackend superIOFanControlBackend = null)
            : this(chip, reader, fanControlBackend, superIOFanControlBackend, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardware"/> class.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="fanControlBackend">The fan control backend used by the operation.</param>
        /// <param name="superIOFanControlBackend">The super I/O fan control backend used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="chip"/> is <see langword="null"/>.
        /// </exception>
        public EmbeddedControllerHardware(
            MainboardChipDevice chip,
            EmbeddedControllerReader reader,
            EmbeddedControllerFanControlBackend fanControlBackend,
            SuperIOFanControlBackend superIOFanControlBackend,
            SensorLifecycleOptions sensorLifecycleOptions)
        {
            _chip              = chip              ?? throw new ArgumentNullException(nameof(chip             ));
            _reader            = reader            ?? throw new ArgumentNullException(nameof(reader           ));
            _fanControlBackend = fanControlBackend ?? throw new ArgumentNullException(nameof(fanControlBackend));

            _superIOFanControlBackend = superIOFanControlBackend;
            _sensors                  = new SensorLifecycleCollection(sensorLifecycleOptions);

            Refresh();

            RefreshFanControls();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the chip state associated with this instance.
        /// </summary>
        private readonly MainboardChipDevice                       _chip;

        /// <summary>
        /// Stores the fan control backend state associated with this instance.
        /// </summary>
        private readonly EmbeddedControllerFanControlBackend       _fanControlBackend;

        /// <summary>
        /// Stores the known fan control controllers entries used by this component.
        /// </summary>
        private readonly Dictionary<string, IFanControlController> _fanControlControllers = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<MainboardFanControlChannel>          _fanControls           = new();

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly EmbeddedControllerReader                  _reader;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection                 _sensors;

        /// <summary>
        /// Stores the super I/O fan control backend state associated with this instance.
        /// </summary>
        private readonly SuperIOFanControlBackend                  _superIOFanControlBackend;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => HardwareIDUtilities.CombineSegments(HardwareIDSegments.EmbeddedController, _chip.Index.ToString(CultureInfo.InvariantCulture));

        /// <inheritdoc/>
        public string Name => _reader.Mainboard.ProductName;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.EmbeddedController;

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

        /// <inheritdoc/>
        public void Dispose()
        {
            try
            {
                _fanControlBackend.TryRestoreFanControls(_chip.Index);
            }
            finally
            {
                _superIOFanControlBackend?.TryRestoreFanControls(_chip.Index);
            }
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
                var controls       = new List<MainboardFanControlChannel>();
                var controlIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                var controllers = new Dictionary<string, IFanControlController>(StringComparer.OrdinalIgnoreCase);

                TryAddFanControls(
                    controls,
                    controlIndexes,
                    controllers,
                    () => _fanControlBackend.GetFanControls(_chip),
                    _fanControlBackend);

                if (_superIOFanControlBackend != null)
                {
                    TryAddFanControls(
                        controls,
                        controlIndexes,
                        controllers,
                        () => _superIOFanControlBackend.GetFanControls(_chip),
                        _superIOFanControlBackend);
                }

                MainboardFanControlCollection.Synchronize(_fanControls, controls);

                _fanControlControllers.Clear();

                foreach (var item in controllers)
                {
                    _fanControlControllers.Add(item.Key, item.Value);
                }
            }
            catch
            {
                // Preserve the previous control list and routing when enumeration fails.
            }
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            return EmbeddedControllerHardwareReportBuilder.Build(_chip, _reader);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Adds fan controls.
        /// </summary>
        /// <param name="controls">The controls used by the operation.</param>
        /// <param name="controlIndexes">The control indexes used by the operation.</param>
        /// <param name="controllers">The controllers used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="controller">The controller used by the operation.</param>
        internal static void AddFanControls(
            List<MainboardFanControlChannel> controls,
            Dictionary<string, int> controlIndexes,
            Dictionary<string, IFanControlController> controllers,
            IReadOnlyList<MainboardFanControlChannel> source,
            IFanControlController controller)
        {
            // Merge each provider channel by stable ID while preferring the implementation with a write path.
            foreach (var control in source)
            {
                var controlID = GetControlID(control);

                if (controlIndexes.TryGetValue(controlID, out var existingIndex))
                {
                    var existingControl  = controls[existingIndex];
                    var existingCanWrite = existingControl.HasWritePath;
                    var currentCanWrite  = control.HasWritePath;

                    // Providers may describe the same physical channel through read-only and writable paths. Keep one
                    // stable control ID but retain the implementation that can actually apply changes.
                    if (!existingCanWrite && currentCanWrite)
                    {
                        controls[existingIndex] = control;
                        controllers[controlID]  = controller;
                    }

                    continue;
                }

                controlIndexes.Add(controlID, controls.Count);
                controls.Add(control);
                controllers.Add(controlID, controller);
            }
        }

        /// <summary>
        /// Attempts to add fan controls.
        /// </summary>
        /// <param name="controls">The controls used by the operation.</param>
        /// <param name="controlIndexes">The control indexes used by the operation.</param>
        /// <param name="controllers">The controllers used by the operation.</param>
        /// <param name="getControls">The get controls used by the operation.</param>
        /// <param name="controller">The controller used by the operation.</param>
        internal static void TryAddFanControls(
            List<MainboardFanControlChannel> controls,
            Dictionary<string, int> controlIndexes,
            Dictionary<string, IFanControlController> controllers,
            Func<IReadOnlyList<MainboardFanControlChannel>> getControls,
            IFanControlController controller)
        {
            try
            {
                AddFanControls(controls, controlIndexes, controllers, getControls(), controller);
            }
            catch
            {
                // One unavailable control backend must not hide another supported backend.
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves control ID.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>The requested control ID.</returns>
        private static string GetControlID(IFanControl control)
        {
            return string.IsNullOrWhiteSpace(control.ID)
                 ? HardwareIDUtilities.CombineSegments(control.ControlType.ToString(), control.Name, control.SensorID)
                 : control.ID;
        }

        /// <summary>
        /// Retrieves fan control controller.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>The requested fan control controller.</returns>
        private IFanControlController GetFanControlController(IFanControl control)
        {
            var controlID = GetControlID(control);

            if (_fanControlControllers.TryGetValue(controlID, out var controller))
            {
                return controller;
            }

            return null;
        }

        /// <summary>
        /// Refreshes sensors.
        /// </summary>
        private void RefreshSensors()
        {
            var readings = _reader.ReadSensors(_chip);

            _sensors.Synchronize(
                readings,
                sensor => MainboardSensorIDUtilities.GetOrCreateID(sensor, HardwareIDSegments.EmbeddedController, _chip.Index));
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetAutomaticFanControl(IFanControl control)
        {
            var controller = GetFanControlController(control);

            return controller != null && controller.TrySetAutomaticFanControl(control);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            var controller = GetFanControlController(control);

            return controller != null && controller.TrySetFanControlMode(control, mode);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            var controller = GetFanControlController(control);

            return controller != null && controller.TrySetManualFanDutyPercent(control, dutyPercent);
        }

        #endregion
    }
}
