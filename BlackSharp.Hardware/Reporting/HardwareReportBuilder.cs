// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Driver.Configuration;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Internal;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Platform.Startup.Security;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Reporting
{
    /// <summary>
    /// Provides the hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class HardwareReportBuilder
    {
        #region Fields

        /// <summary>
        /// Defines the fixed empty value value used by this component.
        /// </summary>
        private const string EmptyValue           = "(empty)";

        /// <summary>
        /// Defines the fixed hardware separator value used by this component.
        /// </summary>
        private const string HardwareSeparator    =
            "================================================================================";

        /// <summary>
        /// Defines the fixed null value value used by this component.
        /// </summary>
        private const string NullValue            = "(null)";

        /// <summary>
        /// Defines the fixed SMBIOS hardware header value used by this component.
        /// </summary>
        private static readonly string SMBIOSHardwareHeader =
            $"================================================================================{Environment.NewLine}" +
            $"==================================== SMBIOS ===================================={Environment.NewLine}" +
            $"================================================================================";

        #endregion

        #region Public

        /// <summary>
        /// Formats the hardware tree plus driver, provider and monitor diagnostics.
        /// </summary>
        /// <param name="driverError">The last driver error, if available.</param>
        /// <param name="hardware">The hardware roots to include.</param>
        /// <param name="driverOptions">The active driver configuration, if available.</param>
        /// <param name="driver">The driver used for native diagnostics, or <see langword="null"/> when unavailable.</param>
        /// <param name="driverOpenDiagnostic">The diagnostic captured around the driver open attempt.</param>
        /// <param name="providerDiagnostics">The provider discovery results, if available.</param>
        /// <param name="monitorTimingDiagnostics">The measured monitor timings, if available.</param>
        /// <param name="lastDriverOpenDurationMilliseconds">
        /// The duration of the last driver open attempt in milliseconds, if measured.
        /// </param>
        /// <param name="options">The driver diagnostics and execution identities to include.</param>
        /// <param name="smbiosSection">The collected SMBIOS section, or <see langword="null"/> to omit SMBIOS data.</param>
        /// <returns>The formatted hardware report.</returns>
        public static string Build(
            string driverError,
            IReadOnlyList<IHardware> hardware,
            DriverOptions driverOptions,
            DriverDevice driver,
            DriverOpenDiagnostic driverOpenDiagnostic,
            IReadOnlyList<HardwareProviderDiagnostic> providerDiagnostics,
            HardwareMonitorTimingDiagnostic monitorTimingDiagnostics,
            long? lastDriverOpenDurationMilliseconds,
            HardwareReportOptions options,
            SMBIOSReportSection smbiosSection = null)
        {
            // Filter SMBIOS hardware once and use the same view for counts and detail output. Otherwise the report
            // header could advertise items that were intentionally omitted below.
            var hardwareItems = hardware ?? Array.Empty<IHardware>();
            var reportHardwareItems = smbiosSection != null
                ? hardwareItems
                : hardwareItems
                    .Where(item => !IsSMBIOSHardware(item))
                    .ToArray();

            var builder = new StringBuilder();

            // Emit summary counts before platform diagnostics so truncated reports still describe their hardware
            // scope and can be compared quickly.
            builder.AppendLine(CreateExecutableHeader());
            builder.AppendLine("BlackSharp Hardware Report");
            builder.AppendLine("GeneratedUtc: "     + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            AppendTextProperty(builder, 0, "DriverError", driverError);
            builder.AppendLine("HardwareCount: "    + CountHardware   (reportHardwareItems).ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("SensorCount: "      + CountSensors    (reportHardwareItems).ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("ControlCount: "     + CountControls   (reportHardwareItems).ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("InformationCount: " + CountInformation(reportHardwareItems).ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("StateCount: "       + CountState      (reportHardwareItems).ToString(CultureInfo.InvariantCulture));
            builder.AppendLine();

            AppendExecutionContext(builder, options);

            builder.AppendLine();

            AppendDriverStatus(
                builder,
                driverError,
                driverOptions,
                driver,
                driverOpenDiagnostic,
                lastDriverOpenDurationMilliseconds,
                options.IncludeSMBusDiagnostics);

            builder.AppendLine();

            AppendHardwareMonitorDiagnostics(builder, monitorTimingDiagnostics);

            builder.AppendLine();

            AppendProviderDiagnostics(builder, providerDiagnostics);

            if (smbiosSection != null)
            {
                // Raw SMBIOS is a machine-level diagnostic section and is independent of the hardware tree nodes.
                builder.AppendLine();

                smbiosSection.AppendTo(builder);
            }

            builder.AppendLine();

            if (reportHardwareItems.Count == 0)
            {
                builder.AppendLine("No hardware discovered.");

                return FormatReportText(builder, options);
            }

            int  hardwareIndex       = 0;
            bool smbiosHeaderWritten = false;

            // A single running index and SMBIOS-section flag are shared through recursion to keep separators correct
            // across root and child hardware nodes.
            foreach (var item in reportHardwareItems)
            {
                AppendHardware(builder, item, 0, string.Empty, ref hardwareIndex, ref smbiosHeaderWritten);
            }

            return FormatReportText(builder, options);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes append control for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendControl(StringBuilder builder, IControl control, int indentationLevel)
        {
            if (control == null)
            {
                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "- Control"                                                                      );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeType: " + control.GetType().FullName                                     );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(control.ID               ) + ": " + FormatText(control.ID  )              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(control.Name             ) + ": " + FormatText(control.Name)              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(control.ControlType      ) + ": " + FormatControlType(control.ControlType));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(control.CanWrite         ) + ": " + control.CanWrite                      );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(control.IsWriteRestricted) + ": " + control.IsWriteRestricted             );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(control.WriteSafetyNote  ) + ": " + FormatText(control.WriteSafetyNote)   );

            if (control is not IFanControl fanControl)
            {
                // Generic control metadata is complete for non-fan control implementations.
                return;
            }

            // Fan controls expose capability, current mode and the sensor they affect as a nested detail block.
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "FanControl"                                                                                       );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.SensorID           ) + ": " + FormatText(fanControl.SensorID                    ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.CurrentDutyPercent ) + ": " + FormatNullableNumber(fanControl.CurrentDutyPercent));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.CurrentMode        ) + ": " + FormatFanControlMode(fanControl.CurrentMode       ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.SupportedModes     ) + ": " + FormatSupportedModes(fanControl.SupportedModes    ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.CanSetManualDuty   ) + ": " + fanControl.CanSetManualDuty                        );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.CanSetAutomaticMode) + ": " + fanControl.CanSetAutomaticMode                     );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.CanSetCurvePoints  ) + ": " + fanControl.CanSetCurvePoints                       );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(fanControl.CanSetConfiguration) + ": " + fanControl.CanSetConfiguration                     );

            if (control is MainboardFanControlChannel mainboardFanControl)
            {
                // Mainboard controls retain raw register and transport details needed to diagnose unsafe or rejected
                // write configurations.
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ChannelID          ) + ": " + FormatText(mainboardFanControl.ChannelID                      ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ControlFamily      ) + ": " + FormatText(mainboardFanControl.ControlFamily                  ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ProfileName        ) + ": " + FormatText(mainboardFanControl.ProfileName                    ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.CurrentDutyRaw     ) + ": " + FormatNullableByte(mainboardFanControl.CurrentDutyRaw         ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ManualDutyRaw      ) + ": " + FormatNullableByte(mainboardFanControl.ManualDutyRaw          ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ManualDutyPercent  ) + ": " + FormatNullableNumber(mainboardFanControl.ManualDutyPercent    ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.CurrentDutyRegister) + ": " + FormatNullableRegister(mainboardFanControl.CurrentDutyRegister));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ManualDutyRegister ) + ": " + FormatNullableRegister(mainboardFanControl.ManualDutyRegister ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.ModeRegister       ) + ": " + FormatNullableRegister(mainboardFanControl.ModeRegister       ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.FanControlTransport) + ": " + FormatText(mainboardFanControl.FanControlTransport            ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(mainboardFanControl.FanControlWriteKind) + ": " + FormatText(mainboardFanControl.FanControlWriteKind            ));
            }
        }

        /// <summary>
        /// Processes append driver options for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        internal static void AppendDriverOptions(StringBuilder builder, DriverOptions options)
        {
            StringBuilderUtilities.AppendLine(builder, 1, "Options");

            if (options == null)
            {
                StringBuilderUtilities.AppendLine(builder, 2, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.ServiceName                   ) + ": " + FormatText(options.ServiceName             ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DisplayName                   ) + ": " + FormatText(options.DisplayName             ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DevicePath                    ) + ": " + FormatText(options.DevicePath              ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DriverFileName                ) + ": " + FormatText(options.DriverFileName          ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DriverResourceFileName        ) + ": " + FormatText(options.DriverResourceFileName  ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.StopServiceOnDispose          ) + ": " + options.StopServiceOnDispose                );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DeleteExtractedDriverOnDispose) + ": " + options.DeleteExtractedDriverOnDispose      );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DeleteServiceOnDispose        ) + ": " + options.DeleteServiceOnDispose              );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.ExpectedDriverHash            ) + ": " + FormatText(options.ExpectedDriverHash      ));

            // Linux specific options.
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.LinuxLibraryFileName                ) + ": " + FormatText(options.LinuxLibraryFileName        ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.LinuxLibraryResourceFileName        ) + ": " + FormatText(options.LinuxLibraryResourceFileName));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.DeleteExtractedLinuxLibraryOnDispose) + ": " + options.DeleteExtractedLinuxLibraryOnDispose    );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(options.ExpectedLinuxLibraryHash            ) + ": " + FormatText(options.ExpectedLinuxLibraryHash    ));
        }

        /// <summary>
        /// Appends process and platform details.
        /// </summary>
        /// <param name="builder">The report buffer.</param>
        /// <param name="options">The execution identities to include.</param>
        internal static void AppendExecutionContext(StringBuilder builder, HardwareReportOptions options)
        {
            builder.AppendLine("ExecutionContext");

            if (options.IncludeComputerName)
            {
                StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.MachineName) + ": " + FormatText(Environment.MachineName));
            }

            if (options.IncludeUserName)
            {
                StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.UserName) + ": " + FormatText(Environment.UserName));
            }

            StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.CurrentDirectory           ) + ": " + FormatText(Environment.CurrentDirectory));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(AppContext.BaseDirectory               ) + ": " + FormatText(AppContext.BaseDirectory    ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.OSVersion                  ) + ": " + Environment.OSVersion                   );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(RuntimeInformation.OSDescription       ) + ": " + RuntimeInformation.OSDescription        );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(RuntimeInformation.OSArchitecture      ) + ": " + RuntimeInformation.OSArchitecture       );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(RuntimeInformation.ProcessArchitecture ) + ": " + RuntimeInformation.ProcessArchitecture  );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(RuntimeInformation.FrameworkDescription) + ": " + RuntimeInformation.FrameworkDescription );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.Is64BitOperatingSystem     ) + ": " + Environment.Is64BitOperatingSystem      );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.Is64BitProcess             ) + ": " + Environment.Is64BitProcess              );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(Environment.ProcessorCount             ) + ": " + Environment.ProcessorCount              );
            StringBuilderUtilities.AppendLine(builder, 1, "IsElevated: " + GetElevatedStatus()                                                             );

            AppendProcess(builder);
        }

        /// <summary>
        /// Processes append hardware for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="depth">The depth used by the operation.</param>
        /// <param name="parentHardwareID">The parent hardware identifier.</param>
        /// <param name="hardwareIndex">The hardware index used by the operation.</param>
        /// <param name="smbiosHeaderWritten">The SMBIOS header written used by the operation.</param>
        internal static void AppendHardware(
            StringBuilder builder,
            IHardware hardware,
            int depth,
            string parentHardwareID,
            ref int hardwareIndex,
            ref bool smbiosHeaderWritten)
        {
            if (hardware == null)
            {
                return;
            }

            var sensors     = hardware.Sensors     ?? Array.Empty<ISensor>();
            var information = hardware.Information ?? Array.Empty<IHardwareInformation>();
            var state       = hardware is IHardwareStateProvider stateProvider ? stateProvider.State ?? Array.Empty<IHardwareState>() : Array.Empty<IHardwareState>();
            var controls    = hardware.Controls    ?? Array.Empty<IControl>();
            var subHardware = hardware.SubHardware ?? Array.Empty<IHardware>();

            // SMBIOS-derived nodes form a dedicated report section. All other nodes retain ordinary separators even
            // when SMBIOS nodes appear midway through a recursively flattened tree.
            if (IsSMBIOSHardware(hardware) && !smbiosHeaderWritten)
            {
                if (hardwareIndex > 0)
                {
                    builder.AppendLine();
                }

                builder.AppendLine(SMBIOSHardwareHeader);
                builder.AppendLine();

                smbiosHeaderWritten = true;
            }
            else if (hardwareIndex > 0)
            {
                builder.AppendLine();
                builder.AppendLine(HardwareSeparator);
                builder.AppendLine();
            }

            ++hardwareIndex;

            StringBuilderUtilities.AppendLine(builder, 0, "Hardware: " + FormatText(hardware.Name)                                        );
            StringBuilderUtilities.AppendLine(builder, 1, "RuntimeType: " + hardware.GetType().FullName                                   );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(hardware.ID          ) + ": " + FormatText(hardware.ID  )                );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(hardware.Name        ) + ": " + FormatText(hardware.Name)                );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(hardware.HardwareType) + ": " + FormatHardwareType(hardware.HardwareType));
            StringBuilderUtilities.AppendLine(builder, 1, "TreeDepth: " + depth.ToString(CultureInfo.InvariantCulture)                    );

            if (!string.IsNullOrWhiteSpace(parentHardwareID))
            {
                StringBuilderUtilities.AppendLine(builder, 1, "ParentHardwareID: " + parentHardwareID);
            }

            StringBuilderUtilities.AppendLine(builder, 1, nameof(hardware.Manufacturer) + ": " + FormatText(hardware.Manufacturer       ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(hardware.Model       ) + ": " + FormatText(hardware.Model              ));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(hardware.SerialNumber) + ": " + FormatText(hardware.SerialNumber       ));
            StringBuilderUtilities.AppendLine(builder, 1, "InformationCount: " + information.Count.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, "StateCount: "       + state      .Count.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, "SensorCount: "      + sensors    .Count.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, "ControlCount: "     + controls   .Count.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, "SubHardwareCount: " + subHardware.Count.ToString(CultureInfo.InvariantCulture));

            if (information.Count > 0)
            {
                StringBuilderUtilities.AppendLine(builder, 1, "Information");

                // Preserve the provider's information ordering because related hierarchical items are often grouped.
                foreach (var item in information)
                {
                    AppendInformation(builder, item, 2);
                }
            }

            if (state.Count > 0)
            {
                StringBuilderUtilities.AppendLine(builder, 1, "State");

                foreach (var item in state)
                {
                    AppendState(builder, item, 2);
                }
            }

            if (sensors.Count > 0)
            {
                StringBuilderUtilities.AppendLine(builder, 1, "Sensors");

                // Sensor order is part of the provider's presentation contract.
                foreach (var sensor in sensors)
                {
                    AppendSensor(builder, sensor, 2);
                }
            }

            if (controls.Count > 0)
            {
                StringBuilderUtilities.AppendLine(builder, 1, "Controls");

                foreach (var control in controls)
                {
                    AppendControl(builder, control, 2);
                }
            }

            if (hardware is IHardwareReportProvider reportProvider)
            {
                // Append implementation-specific diagnostics after common fields so parsers can always consume the
                // stable report prefix first.
                AppendHardwareSpecificReport(builder, reportProvider, 1);
            }

            var hardwareID = string.IsNullOrWhiteSpace(hardware.ID)
                ? hardware.Name
                : hardware.ID;

            // Flatten children depth-first while carrying parent identity explicitly for reconstructing the tree.
            foreach (var child in subHardware)
            {
                AppendHardware(builder, child, depth + 1, hardwareID, ref hardwareIndex, ref smbiosHeaderWritten);
            }
        }

        /// <summary>
        /// Processes append hardware specific report for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="reportProvider">The report provider used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendHardwareSpecificReport(
            StringBuilder builder,
            IHardwareReportProvider reportProvider,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "HardwareSpecificReport");

            string report;

            // One provider report must not prevent the global diagnostic report from being generated.
            try
            {
                report = reportProvider.GetReport();
            }
            catch (Exception ex)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Failed: " + ex.GetType().Name + ": " + ex.Message);
                return;
            }

            if (string.IsNullOrWhiteSpace(report))
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, EmptyValue);
                return;
            }

            foreach (var line in StringUtilities.SplitLines(report))
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, line);
            }
        }

        /// <summary>
        /// Processes append information for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendInformation(StringBuilder builder, IHardwareInformation information, int indentationLevel)
        {
            if (information == null)
            {
                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "- Information"                                                                                        );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeType: " + information.GetType().FullName                                                       );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(information.ID             ) + ": " + FormatText(information.ID      )                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(information.Name           ) + ": " + FormatText(information.Name    )                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(information.Category       ) + ": " + FormatText(information.Category)                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(information.InformationKind) + ": " + FormatHardwareInformationKind(information.InformationKind));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(information.Value          ) + ": " + FormatText(information.Value   )                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(information.RawValue       ) + ": " + FormatText(information.RawValue)                          );

            var children = information.Children ?? Array.Empty<IHardwareInformation>();

            // Information forms a tree with provider-defined depth; recurse using the same record format so raw and
            // normalized values remain adjacent at every level.
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ChildCount: " + children.Count.ToString(CultureInfo.InvariantCulture));

            foreach (var child in children)
            {
                AppendInformation(builder, child, indentationLevel + 1);
            }
        }

        /// <summary>
        /// Processes append state for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendState(StringBuilder builder, IHardwareState state, int indentationLevel)
        {
            if (state == null)
            {
                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "- State"                                                                );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeType: " + state.GetType().FullName                               );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(state.ID       ) + ": " + FormatText(state.ID      )              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(state.Name     ) + ": " + FormatText(state.Name    )              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(state.StateKind) + ": " + FormatHardwareStateKind(state.StateKind));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(state.Value    ) + ": " + FormatText(state.Value   )              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(state.RawValue ) + ": " + FormatText(state.RawValue)              );

            var children = state.Children ?? Array.Empty<IHardwareState>();

            // Emit an explicit child count even for leaves, making truncated diagnostic reports detectable.
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ChildCount: " + children.Count.ToString(CultureInfo.InvariantCulture));

            foreach (var child in children)
            {
                AppendState(builder, child, indentationLevel + 1);
            }
        }

        /// <summary>
        /// Processes append hardware monitor diagnostics for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="diagnostics">The diagnostics used by the operation.</param>
        internal static void AppendHardwareMonitorDiagnostics(StringBuilder builder, HardwareMonitorTimingDiagnostic diagnostics)
        {
            builder.AppendLine("HardwareMonitorDiagnostics");

            if (diagnostics == null)
            {
                StringBuilderUtilities.AppendLine(builder, 1, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastOpenDurationMilliseconds                  ) + ": " + FormatNullableInt64(diagnostics.LastOpenDurationMilliseconds             )                );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastProviderInitializationDurationMilliseconds) + ": " + FormatNullableInt64(diagnostics.LastProviderInitializationDurationMilliseconds)           );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastProviderInitializationProviderCount       ) + ": " + diagnostics.LastProviderInitializationProviderCount.ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastProviderInitializationParallelism         ) + ": " + diagnostics.LastProviderInitializationParallelism  .ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastProviderDiscoveryDurationMilliseconds     ) + ": " + FormatNullableInt64(diagnostics.LastProviderDiscoveryDurationMilliseconds)                );
            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastProviderDiscoveryProviderCount            ) + ": " + diagnostics.LastProviderDiscoveryProviderCount     .ToString(CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 1, nameof(diagnostics.LastProviderDiscoveryParallelism              ) + ": " + diagnostics.LastProviderDiscoveryParallelism       .ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Processes append driver status for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="driverError">The driver error used by the operation.</param>
        /// <param name="driverOptions">The driver options used by the operation.</param>
        /// <param name="driver">The driver used by the operation.</param>
        /// <param name="driverOpenDiagnostic">The diagnostic captured around the driver open attempt.</param>
        /// <param name="lastDriverOpenDurationMilliseconds">
        /// The last driver open duration milliseconds used by the operation.
        /// </param>
        /// <param name="includeSMBusDiagnostics">Whether to query SMBus inventory through the open driver.</param>
        internal static void AppendDriverStatus(
            StringBuilder builder,
            string driverError,
            DriverOptions driverOptions,
            DriverDevice driver,
            DriverOpenDiagnostic driverOpenDiagnostic,
            long? lastDriverOpenDurationMilliseconds,
            bool includeSMBusDiagnostics)
        {
            builder.AppendLine("HAWK");
            StringBuilderUtilities.AppendLine(builder, 1, "IsOpen: " + (driver != null)                                                             );
            AppendTextProperty(builder, 1, "DriverError", driverError);
            StringBuilderUtilities.AppendLine(builder, 1, "LastOpenDurationMilliseconds: " + FormatNullableInt64(lastDriverOpenDurationMilliseconds));

            if (driver != null)
            {
                // Native paths and backend errors are intentionally diagnostic-only and belong in the report even
                // when sensor providers opened successfully.
                StringBuilderUtilities.AppendLine(builder, 1, "BackendType: "      + FormatText(driver.Backend.GetType().FullName));
                StringBuilderUtilities.AppendLine(builder, 1, "BackendAvailable: " + driver.Backend.IsAvailable                   );
                StringBuilderUtilities.AppendLine(builder, 1, "HandleIsInvalid: "  + driver.IsHandleInvalid                       );

                StringBuilderUtilities.AppendLine(builder, 1, nameof(driver.ExtractedNativeFilePath) + ": " + FormatText(driver.ExtractedNativeFilePath));
                StringBuilderUtilities.AppendLine(builder, 1, nameof(driver.ExtractedDriverPath    ) + ": " + FormatText(driver.ExtractedDriverPath    ));

                StringBuilderUtilities.AppendLine(builder, 1, "Version: " + GetDriverVersion(driver));

                if (includeSMBusDiagnostics)
                {
                    AppendSMBusIdentification(builder, driver, 1);
                }
            }

            AppendDriverOptions(builder, driverOptions);
            AppendDriverOpenDiagnostic(builder, driverOpenDiagnostic);
        }

        /// <summary>
        /// Appends diagnostics captured around the most recent Windows driver open attempt.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="diagnostic">The diagnostic used by the operation.</param>
        internal static void AppendDriverOpenDiagnostic(StringBuilder builder, DriverOpenDiagnostic diagnostic)
        {
            StringBuilderUtilities.AppendLine(builder, 1, "WindowsOpenDiagnostic");

            if (diagnostic == null)
            {
                StringBuilderUtilities.AppendLine(builder, 2, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.StartedUtc                 ) + ": " + diagnostic.StartedUtc  .ToString("O", CultureInfo.InvariantCulture)   );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.CompletedUtc               ) + ": " + diagnostic.CompletedUtc.ToString("O", CultureInfo.InvariantCulture)   );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.Succeeded                  ) + ": " + diagnostic.Succeeded                                                  );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ServiceName                ) + ": " + FormatText(diagnostic.ServiceName )                                   );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.DriverPath                 ) + ": " + FormatText(diagnostic.DriverPath  )                                   );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ExpectedHash               ) + ": " + FormatText(diagnostic.ExpectedHash)                                   );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ActualHash                 ) + ": " + FormatText(diagnostic.ActualHash  )                                   );
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.NativeErrorCode            ) + ": " + FormatNullableWindowsErrorCode(diagnostic.NativeErrorCode            ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ServiceCurrentState        ) + ": " + FormatNullableUInt32          (diagnostic.ServiceCurrentState        ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ServiceWin32ExitCode       ) + ": " + FormatNullableWindowsErrorCode(diagnostic.ServiceWin32ExitCode       ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ServiceSpecificExitCode    ) + ": " + FormatNullableWindowsErrorCode(diagnostic.ServiceSpecificExitCode    ));
            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ServiceStatusQueryErrorCode) + ": " + FormatNullableWindowsErrorCode(diagnostic.ServiceStatusQueryErrorCode));
            AppendTextProperty(builder, 2, nameof(diagnostic.Error), diagnostic.Error);

            StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.InitializationResult));

            if (diagnostic.InitializationResult.HasValue)
            {
                var result = diagnostic.InitializationResult.Value;

                StringBuilderUtilities.AppendLine(builder, 3, nameof(result.Size   ) + ": "   + result.Size   .ToString(CultureInfo.InvariantCulture)                      );
                StringBuilderUtilities.AppendLine(builder, 3, nameof(result.Version) + ": "   + result.Version.ToString(CultureInfo.InvariantCulture)                      );
                StringBuilderUtilities.AppendLine(builder, 3, nameof(result.State  ) + ": "   + result.State                                                               );
                StringBuilderUtilities.AppendLine(builder, 3, nameof(result.Stage  ) + ": "   + result.Stage                                                               );
                StringBuilderUtilities.AppendLine(builder, 3, nameof(result.Status ) + ": 0x" + unchecked((uint)result.Status).ToString("X8", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, 3, nameof(result.Attempt) + ": "   + result.Attempt.ToString(CultureInfo.InvariantCulture)                      );
            }
            else
            {
                StringBuilderUtilities.AppendLine(builder, 3, NullValue);
            }

            AppendWindowsMemoryDiagnostic(builder, "MemoryBefore", diagnostic.MemoryBefore, 2);
            AppendWindowsMemoryDiagnostic(builder, "MemoryAfter" , diagnostic.MemoryAfter , 2);

            AppendWindowsSignatureDiagnostic     (builder, diagnostic.Signature     );
            AppendWindowsCodeIntegrityDiagnostic (builder, diagnostic.CodeIntegrity );
            AppendWindowsSecurityPolicyDiagnostic(builder, diagnostic.SecurityPolicy);

            AppendWindowsEvents(builder, "CodeIntegrityEvents", diagnostic.CodeIntegrityEvents, 2);
            AppendWindowsEvents(builder, "SystemEvents"       , diagnostic.SystemEvents       , 2);
            AppendWindowsEvents(builder, "CollectionErrors"   , diagnostic.CollectionErrors   , 2);
        }

        /// <summary>
        /// Appends one native Windows memory snapshot.
        /// </summary>
        internal static void AppendWindowsMemoryDiagnostic(
            StringBuilder builder,
            string name,
            WindowsMemoryDiagnostic diagnostic,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, name);

            if (diagnostic == null)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.TimestampUtc          ) + ": " + diagnostic.TimestampUtc          .ToString("O", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.CommitTotalBytes      ) + ": " + diagnostic.CommitTotalBytes      .ToString(     CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.CommitLimitBytes      ) + ": " + diagnostic.CommitLimitBytes      .ToString(     CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.CommitPeakBytes       ) + ": " + diagnostic.CommitPeakBytes       .ToString(     CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.PhysicalAvailableBytes) + ": " + diagnostic.PhysicalAvailableBytes.ToString(     CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.KernelPagedBytes      ) + ": " + diagnostic.KernelPagedBytes      .ToString(     CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(diagnostic.KernelNonpagedBytes   ) + ": " + diagnostic.KernelNonpagedBytes   .ToString(     CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends Authenticode and certificate-chain diagnostics.
        /// </summary>
        internal static void AppendWindowsSignatureDiagnostic(StringBuilder builder, WindowsSignatureDiagnostic diagnostic)
        {
            StringBuilderUtilities.AppendLine(builder, 2, "Signature");

            if (diagnostic == null)
            {
                StringBuilderUtilities.AppendLine(builder, 3, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.WinVerifyTrustCompleted) + ": " + diagnostic.WinVerifyTrustCompleted);

            StringBuilderUtilities.AppendLine(
                builder,
                3,
                nameof(diagnostic.WinVerifyTrustStatus) + ": " + (diagnostic.WinVerifyTrustCompleted
                    ? "0x" + unchecked((uint)diagnostic.WinVerifyTrustStatus).ToString("X8", CultureInfo.InvariantCulture)
                    : NullValue));

            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.IsTrusted           ) + ": " + diagnostic.IsTrusted                                 );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SignerSubject       ) + ": " + FormatText(diagnostic.SignerSubject   )              );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SignerIssuer        ) + ": " + FormatText(diagnostic.SignerIssuer    )              );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SignerThumbprint    ) + ": " + FormatText(diagnostic.SignerThumbprint)              );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SignerNotBeforeUtc  ) + ": " + FormatNullableDateTime(diagnostic.SignerNotBeforeUtc));
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SignerNotAfterUtc   ) + ": " + FormatNullableDateTime(diagnostic.SignerNotAfterUtc ));
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.ChainBuildSucceeded ) + ": " + diagnostic.ChainBuildSucceeded                       );

            AppendWindowsEvents(builder, nameof(diagnostic.ChainStatus  ), diagnostic.ChainStatus  , 3);
            AppendWindowsEvents(builder, nameof(diagnostic.ChainElements), diagnostic.ChainElements, 3);
        }

        /// <summary>
        /// Appends native SystemCodeIntegrityInformation values.
        /// </summary>
        internal static void AppendWindowsCodeIntegrityDiagnostic(
            StringBuilder builder,
            WindowsCodeIntegrityDiagnostic diagnostic)
        {
            StringBuilderUtilities.AppendLine(builder, 2, "CodeIntegrity");

            if (diagnostic == null)
            {
                StringBuilderUtilities.AppendLine(builder, 3, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.QueryStatus               ) + ": 0x" + unchecked((uint)diagnostic.QueryStatus).ToString("X8", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.Options                   ) + ": 0x" +                 diagnostic.Options     .ToString("X8", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.Enabled                   ) + ": " + diagnostic.Enabled                    );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.TestSigningEnabled        ) + ": " + diagnostic.TestSigningEnabled         );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.UmciEnabled               ) + ": " + diagnostic.UmciEnabled                );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.HvciKernelModeEnabled     ) + ": " + diagnostic.HvciKernelModeEnabled      );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.HvciKernelModeAuditEnabled) + ": " + diagnostic.HvciKernelModeAuditEnabled );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.HvciStrictModeEnabled     ) + ": " + diagnostic.HvciStrictModeEnabled      );
        }

        /// <summary>
        /// Appends Secure Boot and Windows Lockdown Policy diagnostics.
        /// </summary>
        internal static void AppendWindowsSecurityPolicyDiagnostic(
            StringBuilder builder,
            WindowsSecurityPolicyDiagnostic diagnostic)
        {
            StringBuilderUtilities.AppendLine(builder, 2, "SecurityPolicy");

            if (diagnostic == null)
            {
                StringBuilderUtilities.AppendLine(builder, 3, NullValue);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SecureBootEnabled) + ": "   + FormatNullableBool(diagnostic.SecureBootEnabled)  );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.SecureBootSource ) + ": "   + FormatText(diagnostic.SecureBootSource)           );
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.WdacQueryStatus  ) + ": 0x" + unchecked((uint)diagnostic.WdacQueryStatus) .ToString("X8", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.WdacLockdownState) + ": 0x" +                 diagnostic.WdacLockdownState.ToString("X8", CultureInfo.InvariantCulture));
            StringBuilderUtilities.AppendLine(builder, 3, nameof(diagnostic.WdacMode         ) + ": "   + FormatText(diagnostic.WdacMode)                   );
        }

        /// <summary>
        /// Appends a text list item while keeping every line within the item's indentation scope.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        /// <param name="value">The text value to append.</param>
        internal static void AppendTextListItem(StringBuilder builder, int indentationLevel, string value)
        {
            var lines = SplitTextLines(FormatText(value));

            StringBuilderUtilities.AppendLine(builder, indentationLevel, "- " + lines[0]);

            for (int i = 1; i < lines.Length; ++i)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, lines[i]);
            }
        }

        /// <summary>
        /// Appends a named text property and indents multiline values as one cohesive block.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The property value.</param>
        internal static void AppendTextProperty(StringBuilder builder, int indentationLevel, string name, string value)
        {
            var lines = SplitTextLines(FormatText(value));

            if (lines.Length == 1)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel, name + ": " + lines[0]);

                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel, name + ":");

            foreach (var line in lines)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, line);
            }
        }

        /// <summary>
        /// Appends a named collection of Windows diagnostic records.
        /// </summary>
        internal static void AppendWindowsEvents(
            StringBuilder builder,
            string name,
            IReadOnlyList<string> values,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, name);

            if (values == null || values.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, EmptyValue);

                return;
            }

            foreach (var value in values)
            {
                AppendTextListItem(builder, indentationLevel + 1, value);
            }
        }

        /// <summary>
        /// Processes append process for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        internal static void AppendProcess(StringBuilder builder)
        {
            StringBuilderUtilities.AppendLine(builder, 1, "Process");

            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    StringBuilderUtilities.AppendLine(builder, 2, nameof(process.ProcessName ) + ": " + FormatText(process.ProcessName)                            );
                    StringBuilderUtilities.AppendLine(builder, 2, "MainModuleFileName: " + GetProcessMainModuleFileName(process)                                   );
                    StringBuilderUtilities.AppendLine(builder, 2, "StartTimeLocal: "     + GetProcessStartTime         (process)                                   );
                    StringBuilderUtilities.AppendLine(builder, 2, nameof(process.WorkingSet64) + ": " + process.WorkingSet64.ToString(CultureInfo.InvariantCulture));
                }
            }
            catch (Exception ex)
            {
                StringBuilderUtilities.AppendLine(builder, 2, "Failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Processes append provider diagnostics for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="providerDiagnostics">The provider diagnostics used by the operation.</param>
        internal static void AppendProviderDiagnostics(
            StringBuilder builder,
            IReadOnlyList<HardwareProviderDiagnostic> providerDiagnostics)
        {
            builder.AppendLine("ProviderDiagnostics");

            if (providerDiagnostics == null || providerDiagnostics.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, 1, EmptyValue);

                return;
            }

            // Render every provider diagnostic with its initialization outcome and timing information.
            foreach (var diagnostic in providerDiagnostics)
            {
                // Keep every provider, including skipped and driver-optional ones, so absence of hardware can be
                // distinguished from a provider that was never attempted.
                StringBuilderUtilities.AppendLine(builder, 1, "- Provider: " + diagnostic.Name                                                                                                            );
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.RequiresDriver                        ) + ": " + diagnostic.RequiresDriver                                                );
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.IsActive                              ) + ": " + diagnostic.IsActive                                                      );
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.WasSkipped                            ) + ": " + diagnostic.WasSkipped                                                    );
                AppendTextProperty(builder, 2, nameof(diagnostic.SkipReason), diagnostic.SkipReason);
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.ProviderType                          ) + ": " + FormatText            (diagnostic.ProviderType                          ));
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastInitializationSucceeded           ) + ": " + FormatNullableBool    (diagnostic.LastInitializationSucceeded           ));
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastInitializationTimestampUtc        ) + ": " + FormatNullableDateTime(diagnostic.LastInitializationTimestampUtc        ));
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastInitializationDurationMilliseconds) + ": " + FormatNullableInt64   (diagnostic.LastInitializationDurationMilliseconds));
                AppendTextProperty(builder, 2, nameof(diagnostic.LastInitializationError), diagnostic.LastInitializationError);
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.DiscoveryCount                        ) + ": " + diagnostic.DiscoveryCount.ToString(CultureInfo.InvariantCulture         ));
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastDiscoverySucceeded                ) + ": " + FormatNullableBool    (diagnostic.LastDiscoverySucceeded                ));
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastDiscoveryTimestampUtc             ) + ": " + FormatNullableDateTime(diagnostic.LastDiscoveryTimestampUtc             ));
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastDiscoveryDurationMilliseconds     ) + ": " + FormatNullableInt64   (diagnostic.LastDiscoveryDurationMilliseconds     ));
                AppendTextProperty(builder, 2, nameof(diagnostic.LastDiscoveryError), diagnostic.LastDiscoveryError);
                StringBuilderUtilities.AppendLine(builder, 2, nameof(diagnostic.LastHardwareCount                     ) + ": " + diagnostic.LastHardwareCount.ToString(CultureInfo.InvariantCulture      ));

                AppendPerformanceMeasurements(builder, diagnostic.LastDiscoveryMeasurements, 2);
            }
        }

        /// <summary>
        /// Processes append performance measurements for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="measurements">The measurements used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendPerformanceMeasurements(
            StringBuilder builder,
            IReadOnlyList<HardwarePerformanceMeasurement> measurements,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "LastDiscoveryMeasurements");

            if (measurements == null || measurements.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, EmptyValue);

                return;
            }

            foreach (var measurement in measurements)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- " + measurement.Name + ": " + measurement.DurationMilliseconds.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// Processes append SMBus identification for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="driver">The driver used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendSMBusIdentification(StringBuilder builder, DriverDevice driver, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "SMBusIdentification");

            // Keep the passive PCI inventory separate from usable transports. It includes controllers whose
            // protocol has not been verified and which must never be treated as active by default.
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "PciCandidates");

            try
            {
                if (!driver.TryGetSMBusCandidateResults(out var candidates, out var failure))
                {
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "Failed: " + failure);

                    candidates = Array.Empty<SMBusIdentificationResult>();
                }

                if (candidates.Count == 0)
                {
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, EmptyValue);
                }

                foreach (var candidate in candidates)
                {
                    var descriptor = candidate.Descriptor;

                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "- Candidate"                                                                              );
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 3, "VerificationStatus: " + (descriptor.Type == SMBusType.Unknown ? "Unknown" : "Verified")   );
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 3, "Type: "               + descriptor.Type                                                   );
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 3, "VendorID: 0x"         + descriptor.VendorID  .ToString("X4", CultureInfo.InvariantCulture));
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 3, "DeviceID: 0x"         + descriptor.DeviceID  .ToString("X4", CultureInfo.InvariantCulture));
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 3, "PCIAddress: 0x"       + candidate .PCIAddress.ToString("X8", CultureInfo.InvariantCulture));
                }
            }
            catch (Exception ex)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "Failed: " + ex.GetType().Name + ": " + ex.Message);
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "ActiveControllers");

            // SMBus discovery crosses the driver boundary and can fail independently of the rest of
            // the report, so capture its error inline instead of aborting report construction.
            IReadOnlyList<SMBusIdentificationResult> controllers;

            try
            {
                if (!driver.TryGetSMBusIdentificationResults(out controllers, out var failure))
                {
                    StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Failed: " + failure);
                    return;
                }
            }
            catch (Exception ex)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "Failed: " + ex.GetType().Name + ": " + ex.Message);

                return;
            }

            if (controllers.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, EmptyValue);

                return;
            }

            // Render the identity and capabilities of every SMBus controller returned by the driver.
            foreach (var controller in controllers)
            {
                var descriptor = controller.Descriptor;

                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Controller"                                                                                         );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(controller.DriverIndex) + ": " + controller.DriverIndex.ToString(CultureInfo.InvariantCulture)  );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(descriptor.Type       ) + ": " + descriptor.Type                                                );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(descriptor.Name       ) + ": " + FormatText(GetSMBusDescriptorName(descriptor.Name))            );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "VendorID: 0x"            + descriptor.VendorID           .ToString("X4", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "DeviceID: 0x"            + descriptor.DeviceID           .ToString("X4", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "PCIAddress: 0x"          + controller.PCIAddress         .ToString("X8", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "PCICommand: 0x"          + controller.PCICommand         .ToString("X4", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(controller.IsIOEnabled) + ": " + controller.IsIOEnabled                                         );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "PCIBaseOffset: 0x"       + descriptor.PCIBaseOffset      .ToString("X2", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "RawSMBusBaseAddress: 0x" + controller.RawSMBusBaseAddress.ToString("X4", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, "SMBusBaseAddress: 0x"    + controller.SMBusBaseAddress   .ToString("X4", CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// Processes append sensor for the hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendSensor(StringBuilder builder, ISensor sensor, int indentationLevel)
        {
            if (sensor == null)
            {
                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel    , "- Sensor"                                                                );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "RuntimeType: " + sensor.GetType().FullName                               );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(sensor.ID        ) + ": " + FormatText          (sensor.ID        ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(sensor.Name      ) + ": " + FormatText          (sensor.Name      ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(sensor.SensorType) + ": " + FormatSensorType    (sensor.SensorType));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(sensor.Value     ) + ": " + FormatNullableNumber(sensor.Value     ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(sensor.Unit      ) + ": " + FormatText          (sensor.Unit      ));
        }

        /// <summary>
        /// Processes count controls for the hardware report builder component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The value produced by count controls.</returns>
        internal static int CountControls(IEnumerable<IHardware> hardware)
        {
            return CountHardwareContent(hardware, item => item.Controls?.Count ?? 0);
        }

        /// <summary>
        /// Processes count hardware for the hardware report builder component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The value produced by count hardware.</returns>
        internal static int CountHardware(IEnumerable<IHardware> hardware)
        {
            return CountHardwareContent(hardware, item => 1);
        }

        /// <summary>
        /// Processes count hardware content for the hardware report builder component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="countItem">The count item used by the operation.</param>
        /// <returns>The value produced by count hardware content.</returns>
        internal static int CountHardwareContent(IEnumerable<IHardware> hardware, Func<IHardware, int> countItem)
        {
            int count = 0;

            // Count information entries across every hardware item and its nested children.
            foreach (var item in hardware)
            {
                if (item == null)
                {
                    continue;
                }

                count += countItem(item);

                count += CountHardwareContent(item.SubHardware ?? Array.Empty<IHardware>(), countItem);
            }

            return count;
        }

        /// <summary>
        /// Processes count information for the hardware report builder component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The value produced by count information.</returns>
        internal static int CountInformation(IEnumerable<IHardware> hardware)
        {
            int count = 0;

            // Count information entries across every hardware item and its nested children.
            foreach (var item in hardware)
            {
                if (item == null)
                {
                    continue;
                }

                // Information entries have their own child hierarchy in addition to hardware subtrees.
                count += CountInformationItems(item.Information ?? Array.Empty<IHardwareInformation>());
                count += CountInformation     (item.SubHardware ?? Array.Empty<IHardware>());
            }

            return count;
        }

        /// <summary>
        /// Processes count information items for the hardware report builder component.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <returns>The value produced by count information items.</returns>
        internal static int CountInformationItems(IEnumerable<IHardwareInformation> information)
        {
            return CountTreeItems(information, item => item.Children ?? Array.Empty<IHardwareInformation>());
        }

        /// <summary>
        /// Processes count state for the hardware report builder component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The value produced by count state.</returns>
        internal static int CountState(IEnumerable<IHardware> hardware)
        {
            int count = 0;

            // Count state entries across every hardware item and its nested children.
            foreach (var item in hardware)
            {
                if (item == null)
                {
                    continue;
                }

                if (item is IHardwareStateProvider stateProvider)
                {
                    count += CountStateItems(stateProvider.State ?? Array.Empty<IHardwareState>());
                }

                count += CountState(item.SubHardware ?? Array.Empty<IHardware>());
            }

            return count;
        }

        /// <summary>
        /// Processes count state items for the hardware report builder component.
        /// </summary>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by count state items.</returns>
        internal static int CountStateItems(IEnumerable<IHardwareState> state)
        {
            return CountTreeItems(state, item => item.Children ?? Array.Empty<IHardwareState>());
        }

        /// <summary>
        /// Processes count tree items for the hardware report builder component.
        /// </summary>
        /// <typeparam name="TItem">The item type.</typeparam>
        /// <param name="items">The items used by the operation.</param>
        /// <param name="getChildren">The get children used by the operation.</param>
        /// <returns>The value produced by count tree items.</returns>
        internal static int CountTreeItems<TItem>(
            IEnumerable<TItem> items,
            Func<TItem, IEnumerable<TItem>> getChildren)
            where TItem : class
        {
            int count = 0;

            // Use the supplied child selector for both information and state trees without assuming a concrete type.
            foreach (var item in items)
            {
                if (item == null)
                {
                    continue;
                }

                ++count;

                count += CountTreeItems(getChildren(item), getChildren);
            }

            return count;
        }

        /// <summary>
        /// Processes count sensors for the hardware report builder component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The value produced by count sensors.</returns>
        internal static int CountSensors(IEnumerable<IHardware> hardware)
        {
            return CountHardwareContent(hardware, item => item.Sensors?.Count ?? 0);
        }

        /// <summary>
        /// Creates detailed version.
        /// </summary>
        /// <param name="assembly">The assembly used by the operation.</param>
        /// <returns>A new detailed version instance.</returns>
        internal static string CreateDetailedVersion(Assembly assembly)
        {
            if (assembly == null)
            {
                return "(unknown version)";
            }

            // Prefer a stable numeric assembly version and then append informational build metadata when present.
            var    version = assembly.GetName().Version;
            string detailedVersion;

            if (version == null)
            {
                detailedVersion = "(unknown version)";
            }
            else if (version.Build >= 0)
            {
                detailedVersion = "v" + version.ToString(3);
            }
            else
            {
                detailedVersion = "v" + version;
            }

            var versionalInformation = assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;

            if (!string.IsNullOrWhiteSpace(versionalInformation))
            {
                detailedVersion += " (" + versionalInformation + ")";
            }

            return detailedVersion;
        }

        /// <summary>
        /// Creates executable header.
        /// </summary>
        /// <returns>A new executable header instance.</returns>
        internal static string CreateExecutableHeader()
        {
            var assembly       = Assembly.GetEntryAssembly();
            var executableName = assembly?.GetName().Name;

            if (string.IsNullOrWhiteSpace(executableName))
            {
                executableName = "(unknown executable)";
            }

            return "Executable: " + executableName + " " + CreateDetailedVersion(assembly);
        }

        /// <summary>
        /// Formats nullable number.
        /// </summary>
        /// <param name="value">The value to use for format nullable number.</param>
        /// <returns>The formatted nullable number text.</returns>
        internal static string FormatNullableNumber(double? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "0.##########", NullValue);
        }

        /// <summary>
        /// Formats nullable byte.
        /// </summary>
        /// <param name="value">The value to use for format nullable byte.</param>
        /// <returns>The formatted nullable byte text.</returns>
        internal static string FormatNullableByte(byte? value)
        {
            return value.HasValue
                 ? StringUtilities.FormatHex(value.Value)
                 : NullValue;
        }

        /// <summary>
        /// Formats nullable register.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The formatted nullable register text.</returns>
        internal static string FormatNullableRegister(ushort? register)
        {
            return register.HasValue
                 ? StringUtilities.FormatHex(register.Value)
                 : NullValue;
        }

        /// <summary>
        /// Formats nullable bool.
        /// </summary>
        /// <param name="value">The value to use for format nullable bool.</param>
        /// <returns>The formatted nullable bool text.</returns>
        internal static string FormatNullableBool(bool? value)
        {
            return value.HasValue ? value.Value.ToString() : NullValue;
        }

        /// <summary>
        /// Formats nullable date time.
        /// </summary>
        /// <param name="value">The value to use for format nullable date time.</param>
        /// <returns>The formatted nullable date time text.</returns>
        internal static string FormatNullableDateTime(DateTime? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "O", NullValue);
        }

        /// <summary>
        /// Formats nullable Int64.
        /// </summary>
        /// <param name="value">The value to use for format nullable Int64.</param>
        /// <returns>The formatted nullable Int64 text.</returns>
        internal static string FormatNullableInt64(long? value)
        {
            return StringUtilities.FormatNullableInvariant(value, null, NullValue);
        }

        /// <summary>
        /// Formats a nullable unsigned service state.
        /// </summary>
        /// <param name="value">The service state to format.</param>
        /// <returns>The state or the report's null marker.</returns>
        internal static string FormatNullableUInt32(uint? value)
        {
            return value.HasValue
                 ? value.Value.ToString(CultureInfo.InvariantCulture)
                 : NullValue;
        }

        /// <summary>
        /// Formats a nullable signed Win32 error code in decimal and hexadecimal.
        /// </summary>
        /// <param name="value">The Win32 error code to format.</param>
        /// <returns>The formatted error code or the report's null marker.</returns>
        internal static string FormatNullableWindowsErrorCode(int? value)
        {
            return value.HasValue
                 ? value.Value.ToString(CultureInfo.InvariantCulture)
                   + " (0x" + unchecked((uint)value.Value).ToString("X8", CultureInfo.InvariantCulture) + ")"
                 : NullValue;
        }

        /// <summary>
        /// Formats a nullable unsigned Win32 error code in decimal and hexadecimal.
        /// </summary>
        /// <param name="value">The Win32 error code to format.</param>
        /// <returns>The formatted error code or the report's null marker.</returns>
        internal static string FormatNullableWindowsErrorCode(uint? value)
        {
            return value.HasValue
                 ? value.Value.ToString(CultureInfo.InvariantCulture)
                   + " (0x" + value.Value.ToString("X8", CultureInfo.InvariantCulture) + ")"
                 : NullValue;
        }

        /// <summary>
        /// Formats control type.
        /// </summary>
        /// <param name="value">The value to use for format control type.</param>
        /// <returns>The formatted control type text.</returns>
        internal static string FormatControlType(ControlType value)
        {
            return value switch
            {
                ControlType.Unknown           => nameof(ControlType.Unknown          ),
                ControlType.Brightness        => nameof(ControlType.Brightness       ),
                ControlType.Clock             => nameof(ControlType.Clock            ),
                ControlType.Fan               => nameof(ControlType.Fan              ),
                ControlType.PowerLimit        => nameof(ControlType.PowerLimit       ),
                ControlType.Pump              => nameof(ControlType.Pump             ),
                ControlType.TemperatureTarget => nameof(ControlType.TemperatureTarget),
                ControlType.Voltage           => nameof(ControlType.Voltage          ),
                ControlType.Other             => nameof(ControlType.Other            ),
                _                             => FormatUnknownEnumValue(value),
            };
        }

        /// <summary>
        /// Formats fan control mode.
        /// </summary>
        /// <param name="value">The value to use for format fan control mode.</param>
        /// <returns>The formatted fan control mode text.</returns>
        internal static string FormatFanControlMode(FanControlMode value)
        {
            return value switch
            {
                FanControlMode.Unknown    => nameof(FanControlMode.Unknown   ),
                FanControlMode.Automatic  => nameof(FanControlMode.Automatic ),
                FanControlMode.Curve      => nameof(FanControlMode.Curve     ),
                FanControlMode.ManualDuty => nameof(FanControlMode.ManualDuty),
                FanControlMode.Off        => nameof(FanControlMode.Off       ),
                _                         => FormatUnknownEnumValue(value),
            };
        }

        /// <summary>
        /// Formats hardware information kind.
        /// </summary>
        /// <param name="value">The value to use for format hardware information kind.</param>
        /// <returns>The formatted hardware information kind text.</returns>
        internal static string FormatHardwareInformationKind(HardwareInformationKind value)
        {
            return value switch
            {
                HardwareInformationKind.Unknown     => nameof(HardwareInformationKind.Unknown    ),
                HardwareInformationKind.Boolean     => nameof(HardwareInformationKind.Boolean    ),
                HardwareInformationKind.Bytes       => nameof(HardwareInformationKind.Bytes      ),
                HardwareInformationKind.DateTime    => nameof(HardwareInformationKind.DateTime   ),
                HardwareInformationKind.Enumeration => nameof(HardwareInformationKind.Enumeration),
                HardwareInformationKind.Flags       => nameof(HardwareInformationKind.Flags      ),
                HardwareInformationKind.Handle      => nameof(HardwareInformationKind.Handle     ),
                HardwareInformationKind.Identifier  => nameof(HardwareInformationKind.Identifier ),
                HardwareInformationKind.Integer     => nameof(HardwareInformationKind.Integer    ),
                HardwareInformationKind.List        => nameof(HardwareInformationKind.List       ),
                HardwareInformationKind.Number      => nameof(HardwareInformationKind.Number     ),
                HardwareInformationKind.Text        => nameof(HardwareInformationKind.Text       ),
                HardwareInformationKind.Version     => nameof(HardwareInformationKind.Version    ),
                HardwareInformationKind.Other       => nameof(HardwareInformationKind.Other      ),
                _                                   => FormatUnknownEnumValue(value),
            };
        }

        /// <summary>
        /// Formats hardware state kind.
        /// </summary>
        /// <param name="value">The value to use for format hardware state kind.</param>
        /// <returns>The formatted hardware state kind text.</returns>
        internal static string FormatHardwareStateKind(HardwareStateKind value)
        {
            return value switch
            {
                HardwareStateKind.Unknown     => nameof(HardwareStateKind.Unknown    ),
                HardwareStateKind.Boolean     => nameof(HardwareStateKind.Boolean    ),
                HardwareStateKind.Enumeration => nameof(HardwareStateKind.Enumeration),
                HardwareStateKind.Identifier  => nameof(HardwareStateKind.Identifier ),
                HardwareStateKind.Integer     => nameof(HardwareStateKind.Integer    ),
                HardwareStateKind.List        => nameof(HardwareStateKind.List       ),
                HardwareStateKind.Number      => nameof(HardwareStateKind.Number     ),
                HardwareStateKind.Text        => nameof(HardwareStateKind.Text       ),
                HardwareStateKind.Other       => nameof(HardwareStateKind.Other      ),
                _                             => FormatUnknownEnumValue(value),
            };
        }

        /// <summary>
        /// Formats hardware type.
        /// </summary>
        /// <param name="value">The value to use for format hardware type.</param>
        /// <returns>The formatted hardware type text.</returns>
        internal static string FormatHardwareType(HardwareType value)
        {
            return value switch
            {
                HardwareType.Unknown             => nameof(HardwareType.Unknown            ),
                HardwareType.ACPI                => nameof(HardwareType.ACPI               ),
                HardwareType.AuxiliaryController => nameof(HardwareType.AuxiliaryController),
                HardwareType.Battery             => nameof(HardwareType.Battery            ),
                HardwareType.Chipset             => nameof(HardwareType.Chipset            ),
                HardwareType.Cooling             => nameof(HardwareType.Cooling            ),
                HardwareType.CPU                 => nameof(HardwareType.CPU                ),
                HardwareType.Display             => nameof(HardwareType.Display            ),
                HardwareType.EmbeddedController  => nameof(HardwareType.EmbeddedController ),
                HardwareType.Firmware            => nameof(HardwareType.Firmware           ),
                HardwareType.GPU                 => nameof(HardwareType.GPU                ),
                HardwareType.Memory              => nameof(HardwareType.Memory             ),
                HardwareType.Network             => nameof(HardwareType.Network            ),
                HardwareType.PowerMonitor        => nameof(HardwareType.PowerMonitor       ),
                HardwareType.PSU                 => nameof(HardwareType.PSU                ),
                HardwareType.Storage             => nameof(HardwareType.Storage            ),
                HardwareType.SuperIO             => nameof(HardwareType.SuperIO            ),
                HardwareType.UPS                 => nameof(HardwareType.UPS                ),
                HardwareType.Other               => nameof(HardwareType.Other              ),
                _                                => FormatUnknownEnumValue(value),
            };
        }

        /// <summary>
        /// Formats sensor type.
        /// </summary>
        /// <param name="value">The value to use for format sensor type.</param>
        /// <returns>The formatted sensor type text.</returns>
        internal static string FormatSensorType(SensorType value)
        {
            return value switch
            {
                SensorType.Unknown     => nameof(SensorType.Unknown    ),
                SensorType.Capacity    => nameof(SensorType.Capacity   ),
                SensorType.Clock       => nameof(SensorType.Clock      ),
                SensorType.Current     => nameof(SensorType.Current    ),
                SensorType.Data        => nameof(SensorType.Data       ),
                SensorType.Energy      => nameof(SensorType.Energy     ),
                SensorType.Fan         => nameof(SensorType.Fan        ),
                SensorType.Flow        => nameof(SensorType.Flow       ),
                SensorType.Humidity    => nameof(SensorType.Humidity   ),
                SensorType.Level       => nameof(SensorType.Level      ),
                SensorType.Load        => nameof(SensorType.Load       ),
                SensorType.Noise       => nameof(SensorType.Noise      ),
                SensorType.Power       => nameof(SensorType.Power      ),
                SensorType.Pressure    => nameof(SensorType.Pressure   ),
                SensorType.Temperature => nameof(SensorType.Temperature),
                SensorType.Throughput  => nameof(SensorType.Throughput ),
                SensorType.Time        => nameof(SensorType.Time       ),
                SensorType.Voltage     => nameof(SensorType.Voltage    ),
                SensorType.Other       => nameof(SensorType.Other      ),
                _                      => FormatUnknownEnumValue(value),
            };
        }

        /// <summary>
        /// Formats supported modes.
        /// </summary>
        /// <param name="modes">The modes used by the operation.</param>
        /// <returns>The formatted supported modes text.</returns>
        internal static string FormatSupportedModes(IReadOnlyList<FanControlMode> modes)
        {
            if (modes == null || modes.Count == 0)
            {
                return EmptyValue;
            }

            return string.Join(", ", modes.Select(FormatFanControlMode).ToArray());
        }

        /// <summary>
        /// Formats unknown enum value.
        /// </summary>
        /// <typeparam name="TEnum">The enum type.</typeparam>
        /// <param name="value">The value to use for format unknown enum value.</param>
        /// <returns>The formatted unknown enum value text.</returns>
        internal static string FormatUnknownEnumValue<TEnum>(TEnum value)
            where TEnum : struct, Enum
        {
            return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats text.
        /// </summary>
        /// <param name="value">The value to use for format text.</param>
        /// <returns>The formatted text text.</returns>
        internal static string FormatText(string value)
        {
            return StringUtilities.FormatNullOrEmpty(value, NullValue, EmptyValue);
        }

        /// <summary>
        /// Retrieves driver version.
        /// </summary>
        /// <param name="driver">The driver used by the operation.</param>
        /// <returns>The requested driver version.</returns>
        internal static string GetDriverVersion(DriverDevice driver)
        {
            try
            {
                if (!driver.TryGetVersion(out var version, out var failure))
                {
                    return "Failed: " + failure;
                }

                return "v"
                    + version.Major.ToString(CultureInfo.InvariantCulture)
                    + "."
                    + version.Minor.ToString(CultureInfo.InvariantCulture)
                    + "."
                    + version.Patch.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                return "Failed: " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        /// <summary>
        /// Retrieves elevated status.
        /// </summary>
        /// <returns>The requested elevated status.</returns>
        internal static string GetElevatedStatus()
        {
            if (!PlatformOperatingSystem.IsLinux() && !PlatformOperatingSystem.IsWindows())
            {
                return "(not available)";
            }

            try
            {
                return ProcessPrivilege.IsElevated.ToString();
            }
            catch (Exception ex)
            {
                return "Unknown (" + ex.GetType().Name + ": " + ex.Message + ")";
            }
        }

        /// <summary>
        /// Retrieves process main module file name.
        /// </summary>
        /// <param name="process">The process used by the operation.</param>
        /// <returns>The requested process main module file name.</returns>
        internal static string GetProcessMainModuleFileName(Process process)
        {
            try
            {
                return FormatText(process.MainModule?.FileName);
            }
            catch (Exception ex)
            {
                return "Unknown (" + ex.GetType().Name + ": " + ex.Message + ")";
            }
        }

        /// <summary>
        /// Retrieves process start time.
        /// </summary>
        /// <param name="process">The process used by the operation.</param>
        /// <returns>The requested process start time.</returns>
        internal static string GetProcessStartTime(Process process)
        {
            try
            {
                return process.StartTime.ToString("O", CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                return "Unknown (" + ex.GetType().Name + ": " + ex.Message + ")";
            }
        }

        /// <summary>
        /// Retrieves SMBus descriptor name.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested SMBus descriptor name.</returns>
        internal static string GetSMBusDescriptorName(byte[] name)
        {
            if (name == null)
            {
                return null;
            }

            var length = Array.IndexOf(name, (byte)0);

            if (length < 0)
            {
                length = name.Length;
            }

            return Encoding.ASCII.GetString(name, 0, length).Trim();
        }

        /// <summary>
        /// Determines whether SMBIOS hardware.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSMBIOSHardware(IHardware hardware)
        {
            return !string.IsNullOrWhiteSpace(hardware?.ID)
                && hardware.ID.StartsWith("SMBIOS", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Splits text independently of the newline convention used by its source.
        /// </summary>
        /// <param name="value">The text value to split.</param>
        /// <returns>The individual text lines.</returns>
        internal static string[] SplitTextLines(string value)
        {
            return value.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        }

        #endregion

        #region Private

        /// <summary>
        /// Formats the report buffer with the configured execution identities.
        /// </summary>
        /// <param name="builder">The populated report buffer.</param>
        /// <param name="options">The execution identities to include.</param>
        /// <returns>The formatted hardware report.</returns>
        private static string FormatReportText(StringBuilder builder, HardwareReportOptions options)
        {
            var text = builder.ToString();

            if (options.IncludeComputerName && options.IncludeUserName)
            {
                return text;
            }

            return HardwareReportPrivacy.MaskIdentities(
                text,
                options.IncludeComputerName ? null : Environment.MachineName,
                options.IncludeUserName     ? null : Environment.UserName,
                options.IncludeUserName     ? null : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        }

        #endregion
    }
}
