// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.BoardProfiles;
using BlackSharp.Hardware.EmbeddedController.FanControl.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.EmbeddedController.FanControl
{
    /// <summary>
    /// Provides the embedded controller fan control backend implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class EmbeddedControllerFanControlBackend : IFanControlController
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public EmbeddedControllerFanControlBackend(IMainboardChipAccess access)
            : this(access, new EmbeddedControllerFanControlOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readerOptions">The reader options used by the operation.</param>
        public EmbeddedControllerFanControlBackend(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions readerOptions)
            : this(access, EmbeddedControllerFanControlOptions.FromReaderOptions(readerOptions))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public EmbeddedControllerFanControlBackend(IMainboardChipAccess access, EmbeddedControllerFanControlOptions options)
        {
            if (access == null)
            {
                throw new ArgumentNullException(nameof(access));
            }

            _options                            = options ?? new EmbeddedControllerFanControlOptions();
            _options.Mainboard                 ??= MainboardIdentity.Empty;
            _options.MainboardIdentityProvider ??= SuperIOReader.CreateDefaultMainboardIdentityProvider();
            _options.BoardProfiles             ??= EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles();
            _options.ExternalAccess            ??= EmbeddedControllerReader.CreateDefaultExternalAccess(access);
            _options.SmiAccess                 ??= EmbeddedControllerReader.CreateDefaultSmiAccess(access);

            // Profile selection needs a concrete board identity. Resolve it lazily so callers can still supply an
            // explicit identity for offline or remote scenarios.
            if (_options.Mainboard.IsEmpty)
            {
                _options.Mainboard = _options.MainboardIdentityProvider.GetMainboardIdentityOrEmpty();
            }

            var superIOOptions = new SuperIOFanControlOptions
            {
                Mainboard                           = _options.Mainboard,
                MainboardIdentityProvider           = _options.MainboardIdentityProvider,
                BoardProfiles                       = _options.BoardProfiles,
                EnableFanControlWrites              = _options.EnableFanControlWrites,
                EnableFanCurveWrites                = _options.EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = _options.EnableFanControlConfigurationWrites,
            };

            // Embedded-controller providers reuse the Super I/O orchestration layer for channel validation, write
            // permissions and curve handling; only the provider set differs.
            _backend = new SuperIOFanControlBackend(access, CreateDefaultProviders(_options), superIOOptions);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the backend state associated with this instance.
        /// </summary>
        private readonly SuperIOFanControlBackend            _backend;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly EmbeddedControllerFanControlOptions _options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _backend.Dispose();
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls()
        {
            return _backend.GetFanControls();
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(MainboardChipDevice chip)
        {
            return _backend.GetFanControls(chip);
        }

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDutyPercent(MainboardFanControlChannel channel, int dutyPercent)
        {
            return _backend.TrySetManualFanDutyPercent(channel, dutyPercent);
        }

        /// <summary>
        /// Attempts to set manual fan duty.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDuty(uint chipIndex, string channelID, byte duty)
        {
            return _backend.TrySetManualFanDuty(chipIndex, channelID, duty);
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(MainboardFanControlChannel channel, MainboardFanControlMode mode)
        {
            return _backend.TrySetFanControlMode(channel, mode);
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(uint chipIndex, string channelID, MainboardFanControlMode mode)
        {
            return _backend.TrySetFanControlMode(chipIndex, channelID, mode);
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(MainboardFanControlChannel channel)
        {
            return _backend.TrySetAutomaticFanControl(channel);
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(uint chipIndex, string channelID)
        {
            return _backend.TrySetAutomaticFanControl(chipIndex, channelID);
        }

        /// <summary>
        /// Attempts to set fan control curve point.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <param name="outputPercent">The output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurvePoint(
            MainboardFanControlChannel channel,
            int pointIndex,
            int temperatureCelsius,
            int outputPercent)
        {
            return _backend.TrySetFanControlCurvePoint(channel, pointIndex, temperatureCelsius, outputPercent);
        }

        /// <summary>
        /// Attempts to set fan control curve point.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurvePoint(
            uint chipIndex,
            string channelID,
            int pointIndex,
            byte temperature,
            byte output)
        {
            return _backend.TrySetFanControlCurvePoint(chipIndex, channelID, pointIndex, temperature, output);
        }

        /// <summary>
        /// Attempts to set fan control curve.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="points">The points used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurve(
            MainboardFanControlChannel channel,
            IReadOnlyList<MainboardFanControlCurvePoint> points)
        {
            return _backend.TrySetFanControlCurve(channel, points);
        }

        /// <summary>
        /// Attempts to set fan control curve percent.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <param name="outputPercent">The output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurvePercent(
            uint chipIndex,
            string channelID,
            IReadOnlyList<int> temperatureCelsius,
            IReadOnlyList<int> outputPercent)
        {
            return _backend.TrySetFanControlCurvePercent(chipIndex, channelID, temperatureCelsius, outputPercent);
        }

        /// <summary>
        /// Attempts to set fan control curve.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="points">The points used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurve(
            uint chipIndex,
            string channelID,
            IReadOnlyList<MainboardFanControlCurvePoint> points)
        {
            return _backend.TrySetFanControlCurve(chipIndex, channelID, points);
        }

        /// <summary>
        /// Attempts to set fan control configuration.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlConfiguration(
            MainboardFanControlChannel channel,
            MainboardFanControlConfiguration configuration)
        {
            return _backend.TrySetFanControlConfiguration(channel, configuration);
        }

        /// <summary>
        /// Attempts to set fan control configuration.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlConfiguration(
            uint chipIndex,
            string channelID,
            MainboardFanControlConfiguration configuration)
        {
            return _backend.TrySetFanControlConfiguration(chipIndex, channelID, configuration);
        }

        /// <summary>
        /// Attempts to restore fan control.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryRestoreFanControl(MainboardFanControlChannel channel)
        {
            return _backend.TryRestoreFanControl(channel);
        }

        /// <summary>
        /// Restores recorded channel states and provider-owned state for one chip.
        /// </summary>
        /// <param name="chipIndex">The chip index recorded during fan-control discovery.</param>
        /// <returns>Whether every requested restoration succeeds.</returns>
        public bool TryRestoreFanControls(uint chipIndex)
        {
            return _backend.TryRestoreFanControls(chipIndex);
        }

        /// <summary>
        /// Attempts to set fan control target temperature.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlTargetTemperature(MainboardFanControlChannel channel, int temperatureCelsius)
        {
            return _backend.TrySetFanControlTargetTemperature(channel, temperatureCelsius);
        }

        /// <summary>
        /// Attempts to set fan control target temperature.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlTargetTemperature(uint chipIndex, string channelID, int temperatureCelsius)
        {
            return _backend.TrySetFanControlTargetTemperature(chipIndex, channelID, temperatureCelsius);
        }

        /// <summary>
        /// Attempts to set fan control output limits percent.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="startOutputPercent">The start output percent used by the operation.</param>
        /// <param name="stopOutputPercent">The stop output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlOutputLimitsPercent(
            MainboardFanControlChannel channel,
            int? startOutputPercent,
            int? stopOutputPercent)
        {
            return _backend.TrySetFanControlOutputLimitsPercent(channel, startOutputPercent, stopOutputPercent);
        }

        /// <summary>
        /// Attempts to set fan control output limits percent.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="startOutputPercent">The start output percent used by the operation.</param>
        /// <param name="stopOutputPercent">The stop output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlOutputLimitsPercent(
            uint chipIndex,
            string channelID,
            int? startOutputPercent,
            int? stopOutputPercent)
        {
            return _backend.TrySetFanControlOutputLimitsPercent(chipIndex, channelID, startOutputPercent, stopOutputPercent);
        }

        /// <summary>
        /// Creates default providers.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The newly created default providers entries.</returns>
        public static IReadOnlyList<ISuperIOSensorProvider> CreateDefaultProviders(
            EmbeddedControllerFanControlOptions options)
        {
            options ??= new EmbeddedControllerFanControlOptions();

            return new ISuperIOSensorProvider[]
            {
                new DellBiosEmbeddedControllerFanControlProvider(),
                new DellSmiFanControlProvider(options),
                new AcpiEmbeddedControllerFanControlProvider(options),
                new AsusEmbeddedControllerFanControlProvider(),
            };
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        bool IFanControlController.TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            return ((IFanControlController)_backend).TrySetManualFanDutyPercent(control, dutyPercent);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            return ((IFanControlController)_backend).TrySetFanControlMode(control, mode);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetAutomaticFanControl(IFanControl control)
        {
            return ((IFanControlController)_backend).TrySetAutomaticFanControl(control);
        }

        #endregion
    }
}
