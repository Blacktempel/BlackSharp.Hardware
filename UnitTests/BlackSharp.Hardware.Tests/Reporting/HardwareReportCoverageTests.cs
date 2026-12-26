// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Configuration;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Internal;
using BlackSharp.Hardware.Reporting;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Tests.Reporting
{
    /// <summary>
    /// Checks hardware-tree report text plus driver/provider diagnostics using test doubles.
    /// </summary>
    [TestClass]
    public sealed class HardwareReportCoverageTests
    {
        #region Public

        /// <summary>
        /// Checks hardware-tree counts, nested report text and driver diagnostic formatting.
        /// </summary>
        [TestMethod]
        public void Build_ProjectsCompleteNestedHardwareTree()
        {
            // Arrange
            // Create information fixtures for declared kinds, nested entries, unknown values and null entries.
            var information = Enum.GetValues(typeof(HardwareInformationKind))
                .Cast<HardwareInformationKind>()
                .Select((kind, index) => (IHardwareInformation)new HardwareInformation(
                    "info/" + index,
                    "Information " + index,
                    "Category",
                    kind,
                    index.ToString(),
                    "raw"))
                .Concat(new IHardwareInformation[]
                {
                    new HardwareInformation(
                        "info/list",
                        "Nested information",
                        "Category",
                        new IHardwareInformation[]
                        {
                            new HardwareInformation("info/child", "Child", "Category", HardwareInformationKind.Text, "Value"),
                            null,
                        }),
                    new HardwareInformation("info/unknown", "Unknown", "Category", (HardwareInformationKind)12345, "Value"),
                    null,
                })
                .ToArray();

            // Create state fixtures with nested, unknown-kind and null entries.
            var state = Enum.GetValues(typeof(HardwareStateKind))
                .Cast<HardwareStateKind>()
                .Select((kind, index) => (IHardwareState)new HardwareState(
                    "state/" + index,
                    "State " + index,
                    kind,
                    index.ToString(),
                    "raw"))
                .Concat(new IHardwareState[]
                {
                    new HardwareState(
                        "state/list",
                        "Nested state",
                        new IHardwareState[]
                        {
                            new HardwareState("state/child", "Child", HardwareStateKind.Text, "Value"),
                            null,
                        }),
                    new HardwareState("state/unknown", "Unknown", (HardwareStateKind)12345, "Value"),
                    null,
                })
                .ToArray();

            // Create sensor fixtures with present/missing values plus an unknown-type NaN reading.
            var sensors = Enum.GetValues(typeof(SensorType))
                .Cast<SensorType>()
                .Select((type, index) => (ISensor)new ReportSensor(
                    "sensor/" + index,
                    "Sensor " + index,
                    type,
                    index % 2 == 0 ? index : null,
                    index % 2 == 0 ? "unit" : null))
                .Concat(new ISensor[]
                {
                    new ReportSensor("sensor/unknown", null, (SensorType)12345, double.NaN, null),
                    null,
                })
                .ToArray();

            // Create generic controls plus fan-specific records with optional register metadata.
            var controls = Enum.GetValues(typeof(ControlType))
                .Cast<ControlType>()
                .Select((type, index) => (IControl)new ReportControl(
                    "control/" + index,
                    "Control " + index,
                    type))
                .Concat(new IControl[]
                {
                    new ReportControl("control/unknown", null, (ControlType)12345),
                    new ReportFanControl(),
                    new MainboardFanControlChannel
                    {
                        ChipIndex           = 1,
                        ChannelID           = "PWM1",
                        SensorID            = "FAN1",
                        Name                = "Mainboard fan",
                        ControlFamily       = "Family",
                        ProfileName         = "Profile",
                        CurrentDutyRaw      = 1,
                        ManualDutyRaw       = 2,
                        ManualDutyPercent   = 50,
                        CurrentDutyRegister = 0x10,
                        ManualDutyRegister  = 0x11,
                        ModeRegister        = 0x12,
                        FanControlTransport = "Runtime",
                        FanControlWriteKind = "Register",
                        SupportedModes      = Array.Empty<MainboardFanControlMode>(),
                    },
                    null,
                })
                .ToArray();

            var nested = new ReportHardware(
                "hardware/child",
                "Child hardware",
                HardwareType.Storage,
                Array.Empty<IHardwareInformation>(),
                Array.Empty<IHardwareState>(),
                Array.Empty<ISensor>(),
                Array.Empty<IControl>(),
                Array.Empty<IHardware>(),
                "Child report");

            var richHardware = new ReportHardware(
                string.Empty,
                "Rich hardware",
                (HardwareType)12345,
                information,
                state,
                sensors,
                controls,
                new IHardware[] { nested, null },
                "Line one\r\nLine two");

            var emptyReportHardware = new ReportHardware(
                "hardware/empty-report",
                "Empty report",
                HardwareType.Other,
                null,
                null,
                null,
                null,
                null,
                string.Empty);

            var failingReportHardware = new ReportHardware(
                "hardware/failing-report",
                "Failing report",
                HardwareType.Other,
                Array.Empty<IHardwareInformation>(),
                Array.Empty<IHardwareState>(),
                Array.Empty<ISensor>(),
                Array.Empty<IControl>(),
                Array.Empty<IHardware>(),
                null,
                true);

            // Create an empty hardware record for every declared category.
            var enumHardware = Enum.GetValues(typeof(HardwareType))
                .Cast<HardwareType>()
                .Select((type, index) => (IHardware)new ReportHardware(
                    "hardware/type/" + index,
                    "Hardware " + index,
                    type,
                    Array.Empty<IHardwareInformation>(),
                    Array.Empty<IHardwareState>(),
                    Array.Empty<ISensor>(),
                    Array.Empty<IControl>(),
                    Array.Empty<IHardware>(),
                    null))
                .ToArray();

            var hardware = new IHardware[]
            {
                null,
                richHardware,
                emptyReportHardware,
                failingReportHardware,
            }.Concat(enumHardware).ToArray();

            var successfulProvider = new HardwareProviderDiagnostic("Successful", false);
            var failedProvider     = new HardwareProviderDiagnostic("Failed", true);
            var skippedProvider    = new HardwareProviderDiagnostic("Skipped", true);

            successfulProvider.MarkInitialized(new EmptyProvider(), TimeSpan.FromMilliseconds(1));
            successfulProvider.MarkDiscoverySucceeded(2, TimeSpan.FromMilliseconds(3));

            successfulProvider.SetDiscoveryMeasurements(new[]
            {
                new HardwarePerformanceMeasurement("Probe", 4),
                null,
            });

            failedProvider.MarkInitializationFailed(new InvalidOperationException("Initialization failed."), TimeSpan.FromMilliseconds(5));
            failedProvider.MarkDiscoveryFailed(new IOException("Discovery failed."), TimeSpan.FromMilliseconds(6));

            failedProvider.SetDiscoveryMeasurements(null);

            skippedProvider.MarkSkipped("No driver");

            var memory           = new WindowsMemoryDiagnostic();
            var signature        = new WindowsSignatureDiagnostic();
            var codeIntegrity    = new WindowsCodeIntegrityDiagnostic();
            var securityPolicy   = new WindowsSecurityPolicyDiagnostic();
            var driverDiagnostic = new DriverOpenDiagnostic();

            // Populate diagnostic fixtures through their public properties for report projection.
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.TimestampUtc), DateTimeOffset.UtcNow);
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.CommitTotalBytes), 1UL);
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.CommitLimitBytes), 2UL);
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.CommitPeakBytes), 3UL);
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.PhysicalAvailableBytes), 4UL);
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.KernelPagedBytes), 5UL);
            SetProperty(memory, nameof(WindowsMemoryDiagnostic.KernelNonpagedBytes), 6UL);
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.WinVerifyTrustCompleted), true);
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.WinVerifyTrustStatus), -1);
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.IsTrusted), true);
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.SignerSubject), "Subject");
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.SignerIssuer), "Issuer");
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.SignerThumbprint), "Thumbprint");
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.SignerNotBeforeUtc), (DateTime?)DateTime.UtcNow.AddDays(-1));
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.SignerNotAfterUtc), (DateTime?)DateTime.UtcNow.AddDays(1));
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.ChainBuildSucceeded), true);
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.ChainStatus), (IReadOnlyList<string>)new[] { "Valid", null });
            SetProperty(signature, nameof(WindowsSignatureDiagnostic.ChainElements), (IReadOnlyList<string>)new[] { "Leaf", "Root" });
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.QueryStatus), -1);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.Options), 0xFFU);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.Enabled), true);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.TestSigningEnabled), true);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.UmciEnabled), true);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.HvciKernelModeEnabled), true);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.HvciKernelModeAuditEnabled), true);
            SetProperty(codeIntegrity, nameof(WindowsCodeIntegrityDiagnostic.HvciStrictModeEnabled), true);
            SetProperty(securityPolicy, nameof(WindowsSecurityPolicyDiagnostic.SecureBootEnabled), (bool?)true);
            SetProperty(securityPolicy, nameof(WindowsSecurityPolicyDiagnostic.SecureBootSource), "Firmware");
            SetProperty(securityPolicy, nameof(WindowsSecurityPolicyDiagnostic.WdacQueryStatus), -1);
            SetProperty(securityPolicy, nameof(WindowsSecurityPolicyDiagnostic.WdacLockdownState), 7U);
            SetProperty(securityPolicy, nameof(WindowsSecurityPolicyDiagnostic.WdacMode), "Enforced");
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.StartedUtc), DateTimeOffset.UtcNow.AddSeconds(-1));
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.CompletedUtc), DateTimeOffset.UtcNow);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.ServiceName), "HAWK");
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.DriverPath), "driver.sys");
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.ExpectedHash), "expected");
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.ActualHash), "actual");
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.Succeeded), true);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.Error), string.Empty);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.NativeErrorCode), (int?)1450);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.ServiceCurrentState), (uint?)1);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.ServiceWin32ExitCode), (uint?)1450);

            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.InitializationResult), (DriverInitializationResult?)new DriverInitializationResult
            {
                Size    = 1,
                Version = 2,
                Status  = -1,
                Attempt = 3,
            });

            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.MemoryBefore), memory);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.MemoryAfter), memory);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.Signature), signature);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.CodeIntegrity), codeIntegrity);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.SecurityPolicy), securityPolicy);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.CodeIntegrityEvents), (IReadOnlyList<string>)new[] { "Code integrity event" });
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.SystemEvents), (IReadOnlyList<string>)new[] { "System event" });
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.CollectionErrors), (IReadOnlyList<string>)new[] { "Collection error" });

            // Act
            var report = HardwareReportBuilder.Build(
                string.Empty,
                hardware,
                new DriverOptions(),
                null,
                driverDiagnostic,
                new[] { successfulProvider, failedProvider, skippedProvider },
                new HardwareMonitorTimingDiagnostic
                {
                    LastOpenDurationMilliseconds                   = 1,
                    LastProviderInitializationDurationMilliseconds = 2,
                    LastProviderInitializationProviderCount        = 3,
                    LastProviderInitializationParallelism          = 4,
                    LastProviderDiscoveryDurationMilliseconds      = 5,
                    LastProviderDiscoveryProviderCount             = 6,
                    LastProviderDiscoveryParallelism               = 7,
                },
                8,
                new HardwareReportOptions());

            // Assert
            StringAssert.Contains(report, "Hardware: Rich hardware");
            StringAssert.Contains(report, "ParentHardwareID: Rich hardware");
            StringAssert.Contains(report, "Line one");
            StringAssert.Contains(report, "Line two");
            StringAssert.Contains(report, "Failed: InvalidOperationException: Report failed.");
            StringAssert.Contains(report, "InformationCount:");
            StringAssert.Contains(report, "StateCount:");
            StringAssert.Contains(report, "SensorCount:");
            StringAssert.Contains(report, "ControlCount:");
            StringAssert.Contains(report, "NativeErrorCode: 1450 (0x000005AA)");
            StringAssert.Contains(report, "ServiceCurrentState: 1");
            StringAssert.Contains(report, "ServiceWin32ExitCode: 1450 (0x000005AA)");

            // Act
            var nullReport = HardwareReportBuilder.Build(
                null,
                null,
                null,
                null,
                new DriverOpenDiagnostic(),
                null,
                null,
                null,
                new HardwareReportOptions());

            // Assert
            StringAssert.Contains(nullReport, "No hardware discovered.");
            StringAssert.Contains(nullReport, "MemoryBefore");
            StringAssert.Contains(nullReport, "(null)");

            // Act
            var smbiosReport = HardwareReportBuilder.Build(
                null,
                new IHardware[]
                {
                    new ReportHardware(
                        "SMBIOS/Test",
                        "SMBIOS test",
                        HardwareType.Firmware,
                        Array.Empty<IHardwareInformation>(),
                        Array.Empty<IHardwareState>(),
                        Array.Empty<ISensor>(),
                        Array.Empty<IControl>(),
                        Array.Empty<IHardware>(),
                        null),
                },
                null,
                null,
                null,
                null,
                null,
                null,
                new HardwareReportOptions { IncludeSMBIOSData = true },
                new SMBIOSReportSection(SMBIOSData.Empty));

            // Assert
            StringAssert.Contains(smbiosReport, "TableLength: 0");
            StringAssert.Contains(smbiosReport, "SMBIOS test");
        }

        /// <summary>
        /// Verifies that a category filter preserves selected descendants.
        /// The report counts only the devices it displays.
        /// </summary>
        [TestMethod]
        public void Build_PromotesSelectedDescendantsAndCountsVisibleDevices()
        {
            // Arrange
            var sensor = new ReportSensor("sensor/0", "Selected temperature", SensorType.Temperature, 42, "°C");

            var child  = new ReportHardware("gpu/child", "Selected child" , HardwareType.GPU    , null, null, new[] { sensor }, null, null            , "Selected details");
            var bridge = new ReportHardware("storage/0", "Excluded bridge", HardwareType.Storage, null, null, new[] { sensor }, null, new[] { child  }, "Excluded details");
            var device = new ReportHardware("gpu/0"    , "Selected device", HardwareType.GPU    , null, null, null            , null, new[] { bridge }, null);
            var root   = new ReportHardware("cpu/0"    , "Excluded root"  , HardwareType.CPU    , null, null, null            , null, new[] { device }, null);

            var options = new HardwareReportOptions { HardwareTypes = new[] { HardwareType.GPU } };

            // Act
            var report = HardwareReportBuilder.Build(
                null, new[] { root }, null, null, null, null, null, null, options);

            // Assert
            StringAssert.Contains(report, "HardwareCount: 2");
            StringAssert.Contains(report, "SensorCount: 1");
            StringAssert.Contains(report, "SubHardwareCount: 1");
            StringAssert.Contains(report, "TreeDepth: 0");
            StringAssert.Contains(report, "TreeDepth: 1");
            StringAssert.Contains(report, "ParentHardwareID: gpu/0");
            StringAssert.Contains(report, "Selected details");

            Assert.IsFalse(report.Contains("Excluded"));
            Assert.IsFalse(report.Contains("cpu/0"));
            Assert.IsFalse(report.Contains("storage/0"));
        }

        /// <summary>
        /// Verifies that partial reports omit unrelated provider details.
        /// </summary>
        [TestMethod]
        public void Build_FiltersProviderDiagnosticsAndFirmware()
        {
            // Arrange
            var providers = new[]
            {
                new HardwareProviderDiagnostic("Graphics" , false, new[] { HardwareType.GPU }),
                new HardwareProviderDiagnostic("Processor", false, new[] { HardwareType.CPU }),
                new HardwareProviderDiagnostic("Combined" , false, new[] { HardwareType.GPU, HardwareType.CPU }),
                new HardwareProviderDiagnostic("Custom"   , false),
            };

            var options = new HardwareReportOptions
            {
                HardwareTypes     = new[] { HardwareType.GPU },
                IncludeSMBIOSData = true,
            };

            // Act
            var report = HardwareReportBuilder.Build(
                null, null, null, null, null, providers, null, null, options, new SMBIOSReportSection(SMBIOSData.Empty));

            // Assert
            StringAssert.Contains(report, "- Provider: Graphics");

            Assert.IsFalse(report.Contains("- Provider: Processor"));
            Assert.IsFalse(report.Contains("- Provider: Combined"));
            Assert.IsFalse(report.Contains("- Provider: Custom"));
            Assert.IsFalse(report.Contains("TableLength:"));
            Assert.IsFalse(report.Contains("HardwareMonitorDiagnostics"));
        }

        /// <summary>
        /// Verifies that an empty selection excludes every device.
        /// </summary>
        [TestMethod]
        public void Build_EmptySelectionExcludesHardware()
        {
            // Arrange
            var device  = new ReportHardware("gpu/0", "Graphics", HardwareType.GPU, null, null, null, null, null, null);
            var options = new HardwareReportOptions { HardwareTypes = Array.Empty<HardwareType>() };

            // Act
            var report = HardwareReportBuilder.Build(
                null, new[] { device }, null, null, null, null, null, null, options);

            // Assert
            StringAssert.Contains(report, "HardwareCount: 0");
            Assert.IsFalse(report.Contains("Hardware: Graphics"));
        }

        /// <summary>
        /// Verifies that a report retains its original category selection.
        /// </summary>
        [TestMethod]
        public void Clone_CopiesCategorySelection()
        {
            // Arrange
            var options = new HardwareReportOptions { HardwareTypes = new[] { HardwareType.GPU } };

            // Act
            var copy = options.Clone();

            options.HardwareTypes[0] = HardwareType.CPU;

            // Assert
            Assert.AreEqual(HardwareType.GPU, copy.HardwareTypes[0]);
        }

        /// <summary>
        /// Checks indentation of multiline errors, skip reasons and collection-error entries.
        /// </summary>
        [TestMethod]
        public void Build_IndentsMultilineDiagnosticValuesAsCohesiveBlocks()
        {
            // Arrange
            var diagnosticText = "Info:\r\nFailure message\r\n\r\nDetails:\r\n   at Test.Method()";
            var provider       = new HardwareProviderDiagnostic("Test", true);
            var driverDiagnostic = new DriverOpenDiagnostic();

            provider.MarkSkipped(diagnosticText);

            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.Error), diagnosticText);
            SetProperty(driverDiagnostic, nameof(DriverOpenDiagnostic.CollectionErrors), (IReadOnlyList<string>)new[] { diagnosticText });

            // Act
            var report = HardwareReportBuilder.Build(
                diagnosticText,
                Array.Empty<IHardware>(),
                new DriverOptions(),
                null,
                driverDiagnostic,
                new[] { provider },
                null,
                null,
                new HardwareReportOptions());

            // Assert
            var newline = Environment.NewLine;

            StringAssert.Contains(report, "DriverError:" + newline + "  Info:" + newline + "  Failure message");
            StringAssert.Contains(report, "    Error:" + newline + "      Info:" + newline + "      Failure message");
            StringAssert.Contains(report, "    SkipReason:" + newline + "      Info:" + newline + "      Failure message");
            StringAssert.Contains(report, "      - Info:" + newline + "        Failure message");
            Assert.IsTrue(report.IndexOf(newline + "Info:" + newline, StringComparison.Ordinal) < 0);
            Assert.IsTrue(report.IndexOf(newline + "Details:" + newline, StringComparison.Ordinal) < 0);
        }

        /// <summary>
        /// Checks null placeholders, hexadecimal values, version prefixes and SMBus name termination.
        /// Also checks the driver-version failure placeholder.
        /// </summary>
        [TestMethod]
        public void FormattingHelpersHandleNullAndBinaryBoundaryValues()
        {
            // Act and assert
            Assert.AreEqual("(unknown version)", HardwareReportBuilder.CreateDetailedVersion(null));

            Assert.IsTrue(HardwareReportBuilder.CreateDetailedVersion(typeof(HardwareReportCoverageTests).Assembly).StartsWith("v", StringComparison.Ordinal));

            Assert.AreEqual("(null)" , HardwareReportBuilder.FormatNullableByte(null)               );
            Assert.AreEqual("0x2A"   , HardwareReportBuilder.FormatNullableByte(42)                  );
            Assert.AreEqual("(null)" , HardwareReportBuilder.FormatNullableRegister(null)           );
            Assert.AreEqual("0x1234" , HardwareReportBuilder.FormatNullableRegister(0x1234)         );
            Assert.AreEqual("(empty)", HardwareReportBuilder.FormatSupportedModes(null)             );

            Assert.IsNull(HardwareReportBuilder.GetSMBusDescriptorName(null));

            Assert.AreEqual("ABC", HardwareReportBuilder.GetSMBusDescriptorName(new byte[] { (byte)'A', (byte)'B', (byte)'C', 0, (byte)'X' }));
            Assert.AreEqual("ABC", HardwareReportBuilder.GetSMBusDescriptorName(new byte[] { (byte)'A', (byte)'B', (byte)'C' })              );

            StringAssert.StartsWith(HardwareReportBuilder.GetDriverVersion(null), "Failed: NullReferenceException:");
        }

        /// <summary>
        /// Checks backend availability, a failed version result and the SMBus identification section.
        /// </summary>
        [TestMethod]
        public void Build_ContainsAvailableDriverBackendAndNativeCallFailures()
        {
            // Arrange
            var backend = new FailingNativeHardwareBackend();

            using var driver = new DriverDevice(backend);

            // Act
            var report = HardwareReportBuilder.Build(
                "Driver report",
                Array.Empty<IHardware>(),
                new DriverOptions(),
                driver,
                null,
                Array.Empty<HardwareProviderDiagnostic>(),
                null,
                null,
                new HardwareReportOptions { IncludeSMBusDiagnostics = true });

            // Assert
            StringAssert.Contains(report, "BackendType:");
            StringAssert.Contains(report, "BackendAvailable: True");
            StringAssert.Contains(report, "Version: Failed:");
            StringAssert.Contains(report, "SMBusIdentification");
        }

        /// <summary>
        /// Verifies that disabling SMBus diagnostics skips its native queries.
        /// </summary>
        [TestMethod]
        public void Build_SkipsUnselectedSMBusDiagnostics()
        {
            // Arrange
            var backend = new FailingNativeHardwareBackend();

            using var driver = new DriverDevice(backend);

            // Act
            var restrictedReport = HardwareReportBuilder.Build(
                null, Array.Empty<IHardware>(), null, driver, null, null, null, null,
                new HardwareReportOptions());

            int callsWithSMBusExcluded = backend.ControlCallCount;
            var standardReport = HardwareReportBuilder.Build(
                null, Array.Empty<IHardware>(), null, driver, null, null, null, null,
                new HardwareReportOptions { IncludeSMBusDiagnostics = true });

            // Assert
            StringAssert.Contains(restrictedReport, "Version:");
            Assert.IsTrue(restrictedReport.IndexOf("SMBusIdentification", StringComparison.Ordinal) < 0);

            StringAssert.Contains(standardReport, "SMBusIdentification");
            Assert.AreEqual(callsWithSMBusExcluded * 2 + 2, backend.ControlCallCount);
        }

        /// <summary>
        /// Verifies that the report options control the two execution identities.
        /// </summary>
        /// <param name="includeComputerName">Whether to include the computer name.</param>
        /// <param name="includeUserName">Whether to include the user name.</param>
        [TestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public async Task ReportMethodsControlEachExecutionIdentity(bool includeComputerName, bool includeUserName)
        {
            // Arrange
            var options = new HardwareReportOptions
            {
                IncludeComputerName = includeComputerName,
                IncludeUserName     = includeUserName,
            };

            using var monitor = HardwareMonitor.Create().WithRediscoveryInterval(TimeSpan.Zero).Open();

            // Act
            var report          = monitor.GetReport(options);
            var asyncReport     = await monitor.GetReportAsync(options, CancellationToken.None);
            var refreshedReport = await monitor.RefreshAndGetReportAsync(options, CancellationToken.None);

            // Assert
            var newline = Environment.NewLine;

            // Check that each report method applies the same identity options.
            foreach (var result in new[] { report, asyncReport, refreshedReport })
            {
                Assert.AreEqual(includeComputerName, result.IndexOf(newline + "  MachineName:", StringComparison.Ordinal) >= 0);
                Assert.AreEqual(includeUserName    , result.IndexOf(newline + "  UserName:"   , StringComparison.Ordinal) >= 0);
            }
        }

        /// <summary>
        /// Verifies profile paths and computer-qualified locations are masked. Hardware serials remain present.
        /// </summary>
        [TestMethod]
        public void MaskIdentities_ReplacesPathIdentitiesAndKeepsHardwareSerial()
        {
            // Arrange
            const string Input = @"C:\Profiles\collector-test\trace.txt; /home/Ada/log.txt; \\TEST-HOST\share; https://TEST-HOST:443/report; TEST-HOST\Ada; SerialNumber: Ada";
            const string Expected = @"<user-profile>\trace.txt; /home/<user>/log.txt; \\<computer>\share; https://<computer>:443/report; <computer>\<user>; SerialNumber: Ada";

            // Act
            var result = HardwareReportPrivacy.MaskIdentities(Input, "Test-Host", "Ada", @"C:\Profiles\collector-test");

            // Assert
            Assert.AreEqual(Expected, result);
        }

        /// <summary>
        /// Verifies independent masking of computer and user names in diagnostic paths.
        /// </summary>
        /// <param name="hideComputerName">Whether to mask the computer name.</param>
        /// <param name="hideUserName">Whether to mask the user name.</param>
        [TestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void MaskIdentities_ControlsEachPathIdentity(bool hideComputerName, bool hideUserName)
        {
            // Arrange
            const string Computer = "Collector-PC";
            const string Account  = "CollectorUser";
            const string Input    = @"\\Collector-PC\Reports; C:\Users\CollectorUser\Desktop\Report.txt";

            var expectedComputer = hideComputerName ? "<computer>" : Computer;
            var expectedAccount  = hideUserName ? "<user>" : Account;

            // Act
            var result = HardwareReportPrivacy.MaskIdentities(
                Input, hideComputerName ? Computer : null, hideUserName ? Account : null, null);

            // Assert
            Assert.AreEqual($@"\\{expectedComputer}\Reports; C:\Users\{expectedAccount}\Desktop\Report.txt", result);
        }

        /// <summary>
        /// Verifies profile directories are masked when the active account differs from the profile owner.
        /// </summary>
        [TestMethod]
        public void MaskIdentities_MasksOtherProfileDirectoriesWhenUserNameIsExcluded()
        {
            // Arrange
            const string Input    = @"C:\Users\Original User\Desktop\Report.txt; /home/original-user/report.txt; SerialNumber: original-user";
            const string Expected = @"C:\Users\<user>\Desktop\Report.txt; /home/<user>/report.txt; SerialNumber: original-user";

            // Act
            var result = HardwareReportPrivacy.MaskIdentities(Input, null, "Administrator", @"C:\Users\Administrator");

            // Assert
            Assert.AreEqual(Expected, result);
        }

        /// <summary>
        /// Verifies masking of computer and account fields in Windows event XML.
        /// </summary>
        /// <param name="hideComputerName">Whether to mask the event computer field.</param>
        /// <param name="hideUserName">Whether to mask the event account field.</param>
        [TestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void MaskIdentities_ControlsEachWindowsEventIdentity(bool hideComputerName, bool hideUserName)
        {
            // Arrange
            const string Input = "<Event><Computer>Collector-PC.example</Computer><Data Name='SubjectUserName'>CollectorUser</Data><Data Name='DriverName'>HAWK</Data></Event>";

            var expectedComputer = hideComputerName ? "(hidden)" : "Collector-PC.example";
            var expectedAccount  = hideUserName ? "(hidden)" : "CollectorUser";

            // Act
            var result = HardwareReportPrivacy.MaskIdentities(
                Input, hideComputerName ? "Collector-PC" : null, hideUserName ? "CollectorUser" : null, null);

            // Assert
            Assert.AreEqual($"<Event><Computer>{expectedComputer}</Computer><Data Name='SubjectUserName'>{expectedAccount}</Data><Data Name='DriverName'>HAWK</Data></Event>", result);
        }

        /// <summary>
        /// Verifies that a discovered PCI candidate is not formatted as an active SMBus controller.
        /// </summary>
        [TestMethod]
        public void ReportSeparatesUnverifiedCandidatesFromActiveControllers()
        {
            // Arrange
            var name = new byte[32];

            Encoding.ASCII.GetBytes("Test SMBus").CopyTo(name, 0);

            using var driver = new DriverDevice(new SMBusReportBackend(
                new[]
                {
                    new SMBusIdentificationResult
                    {
                        PCIAddress = 0x00030010U,
                        Descriptor = new SMBusDescriptor
                        {
                            Type     = SMBusType.Unknown,
                            VendorID = 0x8086,
                            DeviceID = 0xBEEF,
                            Name     = new byte[32],
                        },
                    },
                },
                new[]
                {
                    new SMBusIdentificationResult
                    {
                        PCIAddress          = 0x00000020U,
                        PCICommand          = 0x0001,
                        RawSMBusBaseAddress = 0x5001,
                        SMBusBaseAddress    = 0x5000,
                        IsIOEnabled         = true,
                        DriverIndex         = 2U,
                        Descriptor          = new SMBusDescriptor
                        {
                            Type          = SMBusType.I801_Any,
                            VendorID      = 0x8086,
                            DeviceID      = 0x1234,
                            PCIBaseOffset = 0x20,
                            Name          = name,
                        },
                    },
                }));

            var output = new StringBuilder();

            // Act
            HardwareReportBuilder.AppendSMBusIdentification(output, driver, 0);

            // Assert
            var report      = output.ToString();
            var activeIndex = report.IndexOf("ActiveControllers", StringComparison.Ordinal);

            Assert.IsTrue(activeIndex > 0);

            var candidates = report.Substring(0, activeIndex);
            var active     = report.Substring(activeIndex);

            StringAssert.Contains(candidates, "PciCandidates");
            StringAssert.Contains(candidates, "VerificationStatus: Unknown");
            StringAssert.Contains(candidates, "DeviceID: 0xBEEF");
            StringAssert.Contains(candidates, "PCIAddress: 0x00030010");
            StringAssert.Contains(active, "DriverIndex: 2");
            StringAssert.Contains(active, "Name: Test SMBus");
            StringAssert.Contains(active, "DeviceID: 0x1234");
            StringAssert.Contains(active, "IsIOEnabled: True");
            StringAssert.Contains(active, "RawSMBusBaseAddress: 0x5001");
            StringAssert.Contains(active, "SMBusBaseAddress: 0x5000");
            Assert.IsFalse(active.Contains("0xBEEF"));
        }

        /// <summary>
        /// Verifies that both empty inventories report a successful query with zero discovered controllers.
        /// </summary>
        [TestMethod]
        public void ReportDistinguishesEmptySMBusInventoriesFromQueryFailures()
        {
            // Arrange
            using var driver = new DriverDevice(new SMBusReportBackend(
                Array.Empty<SMBusIdentificationResult>(), Array.Empty<SMBusIdentificationResult>()));

            var output = new StringBuilder();

            // Act
            HardwareReportBuilder.AppendSMBusIdentification(output, driver, 0);

            // Assert
            var report = output.ToString();

            StringAssert.Contains(report, "PciCandidates");
            StringAssert.Contains(report, "ActiveControllers");
            Assert.IsFalse(report.Contains("- Controller"));
            Assert.IsFalse(report.Contains("Failed:"));
        }

        /// <summary>
        /// Verifies that report generation preserves both SMBus query errors when the driver is already closed.
        /// </summary>
        [TestMethod]
        public void ReportRecordsBothSMBusQueryErrorsAfterDriverDisposal()
        {
            // Arrange
            var driver = new DriverDevice(new FailingNativeHardwareBackend());
            var output = new StringBuilder();

            driver.Dispose();

            // Act
            HardwareReportBuilder.AppendSMBusIdentification(output, driver, 0);

            // Assert
            var report      = output.ToString();
            var activeIndex = report.IndexOf("ActiveControllers", StringComparison.Ordinal);

            Assert.IsTrue(activeIndex > 0);
            StringAssert.Contains(report.Substring(0, activeIndex), "Failed: ObjectDisposedException:");
            StringAssert.Contains(report.Substring(activeIndex), "Failed: ObjectDisposedException:");
        }

        /// <summary>
        /// Verifies that a collected SMBIOS error is included.
        /// </summary>
        [TestMethod]
        public void Build_IncludesSMBIOSCollectionError()
        {
            // Arrange
            var section = new SMBIOSReportSection(new IOException("Synthetic firmware read error."));

            // Act
            var report = HardwareReportBuilder.Build(
                null, Array.Empty<IHardware>(), null, null, null, null, null, null,
                new HardwareReportOptions { IncludeSMBIOSData = true }, section);

            // Assert
            StringAssert.Contains(report, "Failed: IOException: Synthetic firmware read error.");

            Assert.IsFalse(report.Contains("TableLength:"));
        }

        #endregion

        #region Private

        /// <summary>
        /// Assigns a named diagnostic property through reflection.
        /// </summary>
        /// <typeparam name="T">The type of the supplied property value.</typeparam>
        /// <param name="target">The diagnostic object whose public property is assigned.</param>
        /// <param name="propertyName">The property name resolved on the object's runtime type.</param>
        /// <param name="value">The property value passed to reflection.</param>
        private static void SetProperty<T>(object target, string propertyName, T value)
        {
            target.GetType().GetProperty(propertyName).SetValue(target, value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies scripted SMBus inventories through the driver size/read contract.
        /// </summary>
        private sealed class SMBusReportBackend : NativeHardwareBackend
        {
            #region Constructor

            /// <summary>
            /// Stores the passive candidates followed by the active controller list.
            /// </summary>
            /// <param name="candidates">The PCI candidates.</param>
            /// <param name="controllers">The active controllers.</param>
            internal SMBusReportBackend(SMBusIdentificationResult[] candidates, SMBusIdentificationResult[] controllers)
            {
                _inventories = new Queue<SMBusIdentificationResult[]>(new[] { candidates, controllers });
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the remaining lists returned to the report reader.
            /// </summary>
            private readonly Queue<SMBusIdentificationResult[]> _inventories;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                var inventory  = _inventories.Peek();
                var recordSize = Marshal.SizeOf<SMBusIdentificationResult>();

                bytesReturned = (uint)(inventory.Length * recordSize);
                errorCode     = 0;

                if (outputBuffer == IntPtr.Zero && bytesReturned > 0)
                {
                    return true;
                }

                Assert.IsTrue(outputBufferSize >= bytesReturned);

                // Write each record into its corresponding slot in the driver's output buffer.
                for (int index = 0; index < inventory.Length; ++index)
                {
                    Marshal.StructureToPtr(inventory[index], IntPtr.Add(outputBuffer, index * recordSize), false);
                }

                _inventories.Dequeue();

                return true;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion
        }

        /// <summary>
        /// Provides configurable hardware data for report tests.
        /// </summary>
        sealed class ReportHardware : IHardware, IHardwareStateProvider, IHardwareReportProvider
        {
            #region Constructor

            /// <summary>
            /// Retains the supplied hardware records with optional custom-report failure.
            /// </summary>
            /// <param name="id">The hardware identifier.</param>
            /// <param name="name">The hardware display name.</param>
            /// <param name="hardwareType">The hardware category, including unknown enum values.</param>
            /// <param name="information">The information list retained as supplied, including null.</param>
            /// <param name="state">The state list retained as supplied, including null.</param>
            /// <param name="sensors">The sensor list retained as supplied, including null.</param>
            /// <param name="controls">The control list retained as supplied, including null.</param>
            /// <param name="subHardware">The child-hardware list retained as supplied, including null.</param>
            /// <param name="report">The custom report text, including null.</param>
            /// <param name="throwReport">Whether GetReport throws an InvalidOperationException.</param>
            public ReportHardware(
                string id,
                string name,
                HardwareType hardwareType,
                IReadOnlyList<IHardwareInformation> information,
                IReadOnlyList<IHardwareState> state,
                IReadOnlyList<ISensor> sensors,
                IReadOnlyList<IControl> controls,
                IReadOnlyList<IHardware> subHardware,
                string report,
                bool throwReport = false)
            {
                ID           = id;
                Name         = name;
                HardwareType = hardwareType;
                Information  = information;
                State        = state;
                Sensors      = sensors;
                Controls     = controls;
                SubHardware  = subHardware;
                _report      = report;
                _throwReport = throwReport;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Custom report text returned when report failure is disabled.
            /// </summary>
            readonly string _report;

            /// <summary>
            /// Whether GetReport throws its configured test exception.
            /// </summary>
            readonly bool _throwReport;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name { get; }

            /// <inheritdoc/>
            public HardwareType HardwareType { get; }

            /// <inheritdoc/>
            public string Manufacturer => null;

            /// <inheritdoc/>
            public string Model => string.Empty;

            /// <inheritdoc/>
            public string SerialNumber => "SERIAL";

            /// <inheritdoc/>
            public IReadOnlyList<IHardwareInformation> Information { get; }

            /// <inheritdoc/>
            public IReadOnlyList<IHardwareState> State { get; }

            /// <inheritdoc/>
            public IReadOnlyList<ISensor> Sensors { get; }

            /// <inheritdoc/>
            public IReadOnlyList<IControl> Controls { get; }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> SubHardware { get; }

            #endregion

            #region Public

            /// <summary>
            /// Returns the supplied report text or throws the configured test exception.
            /// </summary>
            /// <returns>The supplied report text, including null.</returns>
            /// <exception cref="InvalidOperationException">The fixture was configured to fail report generation.</exception>
            public string GetReport()
            {
                if (_throwReport)
                {
                    throw new InvalidOperationException("Report failed.");
                }

                return _report;
            }

            /// <summary>
            /// Leaves the fixture's configured hardware records unchanged.
            /// </summary>
            public void Refresh()
            {
            }

            #endregion
        }

        /// <summary>
        /// Provides a sensor record for report tests.
        /// </summary>
        sealed class ReportSensor : ISensor
        {
            #region Constructor

            /// <summary>
            /// Retains a sensor identity, type, reading and unit for report projection.
            /// </summary>
            /// <param name="id">The sensor identifier.</param>
            /// <param name="name">The sensor display name, including null.</param>
            /// <param name="sensorType">The sensor type, including unknown enum values.</param>
            /// <param name="value">The reading, including null or NaN.</param>
            /// <param name="unit">The unit text, including null.</param>
            public ReportSensor(string id, string name, SensorType sensorType, double? value, string unit)
            {
                ID         = id;
                Name       = name;
                SensorType = sensorType;
                Value      = value;
                Unit       = unit;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name { get; }

            /// <inheritdoc/>
            public SensorType SensorType { get; }

            /// <inheritdoc/>
            public double? Value { get; }

            /// <inheritdoc/>
            public string Unit { get; }

            #endregion
        }

        /// <summary>
        /// Provides a generic control record for report tests.
        /// </summary>
        class ReportControl : IControl
        {
            #region Constructor

            /// <summary>
            /// Retains a control identity with its reported type.
            /// </summary>
            /// <param name="id">The control identifier.</param>
            /// <param name="name">The control display name, including null.</param>
            /// <param name="controlType">The control type, including unknown enum values.</param>
            public ReportControl(string id, string name, ControlType controlType)
            {
                ID          = id;
                Name        = name;
                ControlType = controlType;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name { get; }

            /// <inheritdoc/>
            public ControlType ControlType { get; }

            /// <inheritdoc/>
            public bool CanWrite => true;

            /// <inheritdoc/>
            public bool IsWriteRestricted => false;

            /// <inheritdoc/>
            public string WriteSafetyNote => null;

            #endregion
        }

        /// <summary>
        /// Supplies fan capability flags plus unknown mode values for report formatting.
        /// </summary>
        sealed class ReportFanControl : ReportControl, IFanControl
        {
            #region Constructor

            /// <summary>
            /// Initializes the fixed fan-control identity.
            /// </summary>
            public ReportFanControl()
                : base("control/fan", "Fan control", ControlType.Fan)
            {
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string SensorID => "sensor/fan";

            /// <inheritdoc/>
            public double? CurrentDutyPercent => null;

            /// <inheritdoc/>
            public double? ManualDutyPercent => null;

            /// <inheritdoc/>
            public FanControlMode CurrentMode => (FanControlMode)12345;

            /// <inheritdoc/>
            public IReadOnlyList<FanControlMode> SupportedModes => Enum.GetValues(typeof(FanControlMode))
                .Cast<FanControlMode>()
                .Concat(new[] { (FanControlMode)12345 })
                .ToArray();

            /// <inheritdoc/>
            public bool CanSetManualDuty => true;

            /// <inheritdoc/>
            public bool CanSetAutomaticMode => true;

            /// <inheritdoc/>
            public bool CanSetCurvePoints => true;

            /// <inheritdoc/>
            public bool CanSetConfiguration => true;

            #endregion
        }

        /// <summary>
        /// Provides an empty provider for report diagnostic metadata.
        /// </summary>
        sealed class EmptyProvider : IHardwareProvider
        {
            #region Public

            /// <summary>
            /// Returns an empty hardware list.
            /// </summary>
            /// <returns>An empty hardware list.</returns>
            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                return Array.Empty<IHardware>();
            }

            #endregion
        }

        /// <summary>
        /// Reports backend availability. Rejects native control requests.
        /// </summary>
        internal sealed class FailingNativeHardwareBackend : NativeHardwareBackend
        {
            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => "native-backend";

            /// <summary>
            /// Gets the number of control requests received by the fixture.
            /// </summary>
            public int ControlCallCount { get; private set; }

            #endregion

            #region Public

            /// <summary>
            /// Rejects the control request with zero returned bytes plus error code five.
            /// </summary>
            /// <param name="controlCode">The unused control code.</param>
            /// <param name="inputBuffer">The unused input pointer.</param>
            /// <param name="inputBufferSize">The unused input length.</param>
            /// <param name="outputBuffer">The unused output pointer.</param>
            /// <param name="outputBufferSize">The unused output capacity.</param>
            /// <param name="bytesReturned">Receives zero.</param>
            /// <param name="errorCode">Receives five.</param>
            /// <returns>False for every request.</returns>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                ++ControlCallCount;

                bytesReturned = 0;
                errorCode     = 5;

                return false;
            }

            /// <summary>
            /// Performs no cleanup because the fixture owns no native resources.
            /// </summary>
            public override void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
