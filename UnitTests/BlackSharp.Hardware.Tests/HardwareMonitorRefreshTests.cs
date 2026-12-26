// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Reporting;

namespace BlackSharp.Hardware.Tests
{
    /// <summary>
    /// Checks refresh scheduling, provider rediscovery and fan-control restoration.
    /// </summary>
    [TestClass]
    public class HardwareMonitorRefreshTests
    {
        #region Public

        /// <summary>
        /// Verifies that captured manual targets take precedence over measured duty during restoration.
        /// </summary>
        [TestMethod]
        public void FanStateRestorationUsesCapturedManualTarget()
        {
            // Arrange
            var control = new TestFanControl(true, true)
            {
                ManualDutyPercent = 33,
            };

            var hardware = new TestHardware("Example", controls: new IControl[] { control });
            var restorer = new FanControlStateRestorer();

            // Act
            var captured = restorer.TryCapture(control);

            control.ManualDutyPercent = 64;

            var restored = restorer.TryRestore(hardware, hardware.Controls);

            // Assert
            Assert.IsTrue(captured);
            Assert.IsTrue(restored);

            Assert.AreSame(control, hardware.LastManualControl);

            Assert.AreEqual(33, hardware.LastManualDutyPercent);
        }

        /// <summary>
        /// Verifies that failed control enumeration preserves saved states and permits subsequent captures.
        /// </summary>
        [TestMethod]
        public void FanStateRestorationRecoversFromEnumerationFailure()
        {
            // Arrange
            var first = new TestFanControl(true, true) { ID = "first", ManualDutyPercent = 33 };
            var next  = new TestFanControl(true, true) { ID = "next",  ManualDutyPercent = 64 };

            var hardware = new TestHardware("Example");
            var restorer = new FanControlStateRestorer();

            var failingControls = Enumerable.Repeat<IControl>(first, 1)
                .Select<IControl, IControl>(_ => throw new InvalidOperationException("Enumeration failed."));

            restorer.TryCapture(first);

            // Act and assert the failed enumeration.
            Assert.ThrowsExactly<InvalidOperationException>(() => restorer.TryRestore(hardware, failingControls));

            // Act
            var captured = restorer.TryCapture(next);
            var nextPass = restorer.TryRestore(hardware, new IControl[] { next });
            var nextDuty = hardware.LastManualDutyPercent;
            var lastPass = restorer.TryRestore(hardware, new IControl[] { first });

            // Assert
            Assert.IsTrue(captured);
            Assert.IsFalse(nextPass);

            Assert.AreEqual(64, nextDuty);

            Assert.IsTrue(lastPass);

            Assert.AreEqual(33, hardware.LastManualDutyPercent);
        }

        /// <summary>
        /// Checks discovery metadata plus a separate result list for each diagnostics request.
        /// </summary>
        [TestMethod]
        public void GetProviderDiagnosticsReturnsDetachedDiscoveryResults()
        {
            // Arrange
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Example", new TestHardwareProvider(new TestHardware("Example device")))
                .Open();

            // Act
            var diagnostics  = monitor.GetProviderDiagnostics();
            var nextSnapshot = monitor.GetProviderDiagnostics();

            // Assert
            Assert.HasCount(1, diagnostics);

            Assert.AreEqual("Example", diagnostics[0].Name);

            Assert.IsTrue(diagnostics[0].InitializationSucceeded);
            Assert.IsTrue(diagnostics[0].DiscoverySucceeded);

            Assert.AreEqual(1, diagnostics[0].HardwareCount);

            Assert.AreNotSame(diagnostics, nextSnapshot);
        }

        /// <summary>
        /// Checks per-sensor Trace records from individual/batched hardware trees.
        /// Checks that a subsequent refresh at Error level leaves the log length unchanged.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void TraceRefreshRecordsSensorsAndStopsAtHigherLogLevels()
        {
            // Arrange
            var assemblyName = typeof(TestHardware).Assembly.GetName().Name;
            var previousLevel = HardwareAssemblyLogging.GetLogger(assemblyName).LogLevel;

            var logFilePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            var primarySensor = new TestSensor("primary", 42.5);
            var missingSensor = new TestSensor("missing", null);

            var childSensor = new TestSensor("child", 17);
            var batchSensor = new TestSensor("batch", 29);

            var child = new TestHardware("Child")
            {
                Sensors              = new[] { childSensor },
                LastRefreshSucceeded = false,
            };

            var primary = new TestHardware("Primary")
            {
                Sensors     = new[] { primarySensor, missingSensor },
                SubHardware = new[] { child },
            };

            var batch = new TestHardware("Batch")
            {
                Sensors = new[] { batchSensor },
            };

            try
            {
                HardwareAssemblyLogging.ConfigureFilePath(assemblyName, logFilePath);
                HardwareAssemblyLogging.SetLogLevel(LogLevel.Trace);

                using var monitor = HardwareMonitor.Create()
                    .WithProvider("Individual", new TestHardwareProvider(primary))
                    .WithProvider("Batch", new BatchRefreshHardwareProvider(batch))
                    .Open();

                // Act
                monitor.Refresh();
                var traceContent = File.ReadAllText(logFilePath);

                HardwareAssemblyLogging.SetLogLevel(LogLevel.Error);

                var previousLength = new FileInfo(logFilePath).Length;
                monitor.Refresh();

                // Assert
                Assert.IsTrue(traceContent.Contains("ID='primary'", StringComparison.Ordinal)
                    && traceContent.Contains("value=42.5", StringComparison.Ordinal));
                Assert.IsTrue(traceContent.Contains("ID='missing'", StringComparison.Ordinal)
                    && traceContent.Contains("value=<unavailable>", StringComparison.Ordinal));

                StringAssert.Contains(traceContent, "ID='child'");
                StringAssert.Contains(traceContent, "ID='batch'");
                StringAssert.Contains(traceContent, "unsuccessful refresh");

                Assert.AreEqual(previousLength, new FileInfo(logFilePath).Length);
            }
            finally
            {
                HardwareAssemblyLogging.ConfigureFilePath(assemblyName, null);
                HardwareAssemblyLogging.SetLogLevel(previousLevel);

                File.Delete(logFilePath);
            }
        }

        /// <summary>
        /// Checks that another hardware item still refreshes when one refresh throws.
        /// </summary>
        [TestMethod]
        public void Refresh_ContinuesWhenSingleHardwareItemFails()
        {
            // Arrange
            var failedHardware    = new TestHardware("Failed", () => throw new InvalidOperationException());
            var refreshedHardware = new TestHardware("Refreshed");

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(failedHardware, refreshedHardware))
                .Open();

            // Act
            monitor.Refresh();

            // Assert
            Assert.AreEqual(1, failedHardware.RefreshCount   );
            Assert.AreEqual(1, refreshedHardware.RefreshCount);
        }

        /// <summary>
        /// Checks an unchanged discovery count after a failed sensor refresh, followed by removal through explicit rediscovery.
        /// </summary>
        [TestMethod]
        public void FailedSensorRefreshDoesNotTriggerHardwareRediscovery()
        {
            // Arrange
            var hardware = new TestHardware("Intermittent");
            var provider = new ChangeableHardwareProvider(hardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.Zero)
                .WithProvider("Test", provider)
                .Open();

            provider.SetHardware();
            hardware.LastRefreshSucceeded = false;

            // Act
            monitor.Refresh();

            // Assert
            Assert.IsFalse(SpinWait.SpinUntil(() => provider.DiscoverCount > 1, TimeSpan.FromMilliseconds(500)));

            Assert.AreEqual(1, monitor.Hardware.Count);

            Assert.AreSame(hardware, monitor.Hardware[0]);

            // Act
            monitor.Rediscover();

            // Assert
            Assert.AreEqual(2, provider.DiscoverCount);
            Assert.AreEqual(0, monitor.Hardware.Count);
        }

        /// <summary>
        /// Checks that the asynchronous refresh/report request refreshes hardware once.
        /// Verifies a nonempty report plus refresh/report timing values.
        /// </summary>
        /// <returns>A task that completes after checking the refresh/report result.</returns>
        [TestMethod]
        public async Task RefreshAndGetReportAsync_RefreshesBeforeBuildingReport()
        {
            // Arrange
            var hardware = new TestHardware("Refreshed");

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(hardware))
                .Open();

            // Act
            var report = await monitor.RefreshAndGetReportAsync(
                new HardwareReportOptions { IncludeSMBIOSData = false }, CancellationToken.None);

            // Assert
            Assert.AreEqual(1, hardware.RefreshCount);

            Assert.IsFalse(string.IsNullOrEmpty(report));

            Assert.IsTrue(monitor.LastRefreshDurationMilliseconds.HasValue);
            Assert.IsTrue(monitor.LastReportBuildDurationMilliseconds.HasValue);
        }

        /// <summary>
        /// Checks the reported refresh parallelism plus execution of both hardware refreshes.
        /// </summary>
        [TestMethod]
        public void Refresh_UsesConfiguredHardwareParallelism()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");

            var expectedLimit = Math.Min(2, Environment.ProcessorCount);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(firstHardware, secondHardware))
                .Open();

            // Act
            monitor.Refresh();

            // Assert
            Assert.AreEqual(1            , firstHardware.RefreshCount    );
            Assert.AreEqual(1            , secondHardware.RefreshCount   );
            Assert.AreEqual(expectedLimit, monitor.LastRefreshParallelism);
        }

        /// <summary>
        /// Verifies that refresh updates fan controls after hardware refresh.
        /// </summary>
        [TestMethod]
        public void Refresh_UpdatesFanControlsAfterHardwareRefresh()
        {
            // Arrange
            var events = new List<string>();

            var hardware = new TestHardware(
                "FanControl",
                () => events.Add("refresh"),
                () => events.Add("fan-controls"));

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(hardware))
                .Open();

            // Act
            monitor.Refresh();

            // Assert
            CollectionAssert.AreEqual(
                new[] { "refresh", "fan-controls" },
                events);
        }

        /// <summary>
        /// Verifies that refresh uses provider batch and updates fan controls.
        /// </summary>
        [TestMethod]
        public void Refresh_UsesProviderBatchAndUpdatesFanControls()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new BatchRefreshHardwareProvider(firstHardware, secondHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Batch", provider)
                .Open();

            // Act
            monitor.Refresh();

            // Assert
            Assert.AreEqual(1, provider.BatchRefreshCount);

            CollectionAssert.AreEquivalent(
                new[] { firstHardware.ID, secondHardware.ID },
                provider.LastRefreshedHardwareIDs.ToArray());

            Assert.AreEqual(0, firstHardware.RefreshCount            );
            Assert.AreEqual(0, secondHardware.RefreshCount           );
            Assert.AreEqual(1, firstHardware.RefreshFanControlsCount );
            Assert.AreEqual(1, secondHardware.RefreshFanControlsCount);
        }

        /// <summary>
        /// Verifies that a failed batch refresh leaves rediscovery scheduling unchanged.
        /// </summary>
        [TestMethod]
        public void FailedBatchRefreshDoesNotTriggerHardwareRediscovery()
        {
            // Arrange
            var hardware = new TestHardware("Intermittent");
            var provider = new BatchRefreshHardwareProvider(hardware)
            {
                ThrowOnRefresh = true,
            };

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Batch", provider)
                .Open();

            // Act
            monitor.Refresh();

            // Assert
            Assert.IsFalse(SpinWait.SpinUntil(() => provider.DiscoverCount > 1, TimeSpan.FromMilliseconds(500)));

            Assert.AreEqual(1, monitor.Hardware.Count);

            Assert.AreSame(hardware, monitor.Hardware[0]);
        }

        /// <summary>
        /// Checks that hardware from a healthy provider is retained when another discovery throws.
        /// </summary>
        [TestMethod]
        public void Open_ContinuesWhenSingleProviderDiscoveryFails()
        {
            // Arrange
            var discoveredHardware = new TestHardware("Discovered");

            // Act
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Failed", new TestHardwareProvider(() => throw new InvalidOperationException()))
                .WithProvider("Discovered", new TestHardwareProvider(discoveredHardware))
                .Open();

            // Assert
            Assert.AreEqual(1, monitor.Hardware.Count);

            Assert.AreSame(discoveredHardware, monitor.Hardware[0]);
        }

        /// <summary>
        /// Checks retained hardware plus report diagnostics when another provider factory throws.
        /// </summary>
        [TestMethod]
        public void Open_ContinuesWhenSingleProviderInitializationFails()
        {
            // Arrange
            var discoveredHardware = new TestHardware("Discovered");

            // Act
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Failed", new FailingProviderFactory())
                .WithProvider("Discovered", new TestHardwareProvider(discoveredHardware))
                .Open();

            // Assert
            Assert.AreEqual(1, monitor.Hardware.Count);

            Assert.AreSame(discoveredHardware, monitor.Hardware[0]);

            // Act
            var report = monitor.GetReport(new HardwareReportOptions { IncludeSMBIOSData = false });

            // Assert
            StringAssert.Contains(report, "- Provider: Failed");
            StringAssert.Contains(report, "LastInitializationSucceeded: False");
            StringAssert.Contains(report, "DllNotFoundException");
        }

        /// <summary>
        /// Checks that both providers' hardware remains available when one provider's diagnostics throw.
        /// </summary>
        [TestMethod]
        public void Open_ContinuesWhenProviderDiagnosticsFail()
        {
            // Arrange
            var faultyProviderHardware  = new TestHardware("Faulty diagnostics");
            var healthyProviderHardware = new TestHardware("Healthy");

            // Act
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Faulty diagnostics", new FaultyDiagnosticHardwareProvider(faultyProviderHardware))
                .WithProvider("Healthy", new TestHardwareProvider(healthyProviderHardware))
                .Open();

            // Assert
            Assert.AreEqual(2, monitor.Hardware.Count);

            CollectionAssert.Contains(monitor.Hardware.ToArray(), faultyProviderHardware);
            CollectionAssert.Contains(monitor.Hardware.ToArray(), healthyProviderHardware);
        }

        /// <summary>
        /// Checks reported discovery parallelism plus one discovery call for each provider.
        /// </summary>
        [TestMethod]
        public void Open_UsesConfiguredProviderDiscoveryParallelism()
        {
            // Arrange
            var firstProvider  = new TestHardwareProvider(new TestHardware("First"));
            var secondProvider = new TestHardwareProvider(new TestHardware("Second"));

            var expectedLimit = Math.Min(2, Environment.ProcessorCount);

            // Act
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("First" , firstProvider)
                .WithProvider("Second", secondProvider)
                .Open();

            // Assert
            Assert.AreEqual(2, monitor.Hardware.Count);
            Assert.AreEqual(1, firstProvider.DiscoverCount);
            Assert.AreEqual(1, secondProvider.DiscoverCount);

            var report = monitor.GetReport(new HardwareReportOptions { IncludeSMBIOSData = false });
            StringAssert.Contains(report, $"LastProviderDiscoveryParallelism: {expectedLimit}{Environment.NewLine}");
        }

        /// <summary>
        /// Checks reported initialization parallelism plus hardware from both provider factories.
        /// </summary>
        [TestMethod]
        public void Open_UsesConfiguredProviderInitializationParallelism()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");

            var expectedLimit = Math.Min(2, Environment.ProcessorCount);

            // Act
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("First" , new TestHardwareProvider(firstHardware))
                .WithProvider("Second", new TestHardwareProvider(secondHardware))
                .Open();

            // Assert
            CollectionAssert.AreEquivalent(new IHardware[] { firstHardware, secondHardware }, monitor.Hardware.ToArray());

            var report = monitor.GetReport(new HardwareReportOptions { IncludeSMBIOSData = false });
            StringAssert.Contains(report, $"LastProviderInitializationParallelism: {expectedLimit}{Environment.NewLine}");
        }

        /// <summary>
        /// Checks ID ordering for matching hardware names/categories after opening the monitor and rediscovering.
        /// </summary>
        [TestMethod]
        public void HardwareWithSameTypeAndNameIsSortedByID()
        {
            // Arrange
            var secondHardware = new TestHardware("Identical", id: "Test/Identical/2");
            var firstHardware  = new TestHardware("Identical", id: "Test/Identical/1");

            // Act
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(secondHardware, firstHardware))
                .Open();

            // Assert
            CollectionAssert.AreEqual(
                new[] { firstHardware.ID, secondHardware.ID },
                monitor.Hardware.Select(item => item.ID).ToArray());

            // Act
            monitor.Rediscover();

            // Assert
            CollectionAssert.AreEqual(
                new[] { firstHardware.ID, secondHardware.ID },
                monitor.Hardware.Select(item => item.ID).ToArray());
        }

        /// <summary>
        /// Verifies that provider rediscovery requests automatically raise global added and removed events.
        /// </summary>
        [TestMethod]
        public void ProviderRediscovery_RaisesGlobalEvents()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new ChangeableHardwareProvider(firstHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", provider)
                .Open();

            var changes = new List<HardwareChangedEventArgs<IHardware>>();

            var addition = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var removal  = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            monitor.HardwareChanged += (_, e) =>
            {
                lock (changes)
                {
                    changes.Add(e);
                }

                if (e.ChangeType == HardwareChangeType.Added)
                {
                    addition.TrySetResult(true);
                }
                else if (e.ChangeType == HardwareChangeType.Removed)
                {
                    removal.TrySetResult(true);
                }
            };

            provider.SetHardware(firstHardware, secondHardware);

            // Act
            provider.SignalRediscoveryRequested();

            // Assert
            Assert.IsTrue(addition.Task.Wait(TimeSpan.FromSeconds(5)));

            lock (changes)
            {
                Assert.AreEqual(1                       , changes.Count        );
                Assert.AreEqual(HardwareChangeType.Added, changes[0].ChangeType);

                Assert.AreSame(secondHardware, changes[0].Hardware);
            }

            Assert.AreEqual(2, monitor.Hardware.Count);

            // Arrange the next scan with the first hardware item removed.
            provider.SetHardware(secondHardware);

            // Act
            provider.SignalRediscoveryRequested();

            // Assert
            Assert.IsTrue(removal.Task.Wait(TimeSpan.FromSeconds(5)));

            lock (changes)
            {
                Assert.AreEqual(2                         , changes.Count        );
                Assert.AreEqual(HardwareChangeType.Removed, changes[1].ChangeType);

                Assert.AreSame(firstHardware, changes[1].Hardware);
            }

            Assert.AreEqual(1, monitor.Hardware.Count);

            Assert.AreSame(secondHardware, monitor.Hardware[0]);
        }

        /// <summary>
        /// Checks that asynchronous rediscovery reports the newly added hardware.
        /// </summary>
        /// <returns>A task that completes after checking the added-hardware event.</returns>
        [TestMethod]
        public async Task RediscoverAsync_RaisesGlobalHardwareEvent()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new ChangeableHardwareProvider(firstHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", provider)
                .Open();

            HardwareChangedEventArgs<IHardware> detectedChange = null;

            monitor.HardwareChanged += (_, e) => detectedChange = e;

            provider.SetHardware(firstHardware, secondHardware);

            // Act
            await monitor.RediscoverAsync(CancellationToken.None);

            // Assert
            Assert.IsNotNull(detectedChange);

            Assert.AreEqual(HardwareChangeType.Added, detectedChange.ChangeType);

            Assert.AreSame(secondHardware, detectedChange.Hardware);
        }

        /// <summary>
        /// Verifies that periodic rediscovery raises a global hardware event independently of provider events.
        /// </summary>
        /// <returns>A task that completes after the hardware event has been verified.</returns>
        [TestMethod]
        [DoNotParallelize]
        public async Task PeriodicRediscoveryRaisesGlobalHardwareEventWithoutProviderSignal()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new ChangeableHardwareProvider(firstHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.FromMilliseconds(100))
                .WithProvider("Test", provider)
                .Open();

            var changeDetected = new TaskCompletionSource<HardwareChangedEventArgs<IHardware>>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            monitor.HardwareChanged += (_, e) => changeDetected.TrySetResult(e);

            // Act
            provider.SetHardware(firstHardware, secondHardware);

            await Task.WhenAny(changeDetected.Task, Task.Delay(TimeSpan.FromSeconds(15)));

            // Assert
            Assert.IsTrue(changeDetected.Task.IsCompleted, "Periodic rediscovery did not report the hardware change.");

            var detectedChange = await changeDetected.Task;

            Assert.AreEqual(HardwareChangeType.Added, detectedChange.ChangeType);

            Assert.AreSame(secondHardware, detectedChange.Hardware);
        }

        /// <summary>
        /// Verifies that the rediscovery interval can change on an open monitor.
        /// </summary>
        /// <returns>A task that completes after checking notifications with the timer disabled and enabled.</returns>
        [TestMethod]
        [DoNotParallelize]
        public async Task RediscoveryIntervalCanBeChangedWhileMonitorIsOpen()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new ChangeableHardwareProvider(firstHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.Zero)
                .WithProvider("Test", provider)
                .Open();

            var changeDetected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            monitor.HardwareChanged += (_, _) => changeDetected.TrySetResult(true);

            // Act
            provider.SetHardware(firstHardware, secondHardware);

            var disabled = await Task.WhenAny(changeDetected.Task, Task.Delay(TimeSpan.FromMilliseconds(300)));

            monitor.RediscoveryInterval = TimeSpan.FromMilliseconds(100);

            await Task.WhenAny(changeDetected.Task, Task.Delay(TimeSpan.FromSeconds(15)));

            // Assert
            Assert.AreNotSame(changeDetected.Task, disabled, "The disabled timer must not report hardware changes.");

            Assert.IsTrue(changeDetected.Task.IsCompleted, "The enabled timer did not report the hardware change.");
        }

        /// <summary>
        /// Verifies that a completed periodic scan skips a provider that does not support rediscovery.
        /// </summary>
        [TestMethod]
        public void PeriodicRediscoverySkipsProvidersWithoutPeriodicMarker()
        {
            // Arrange
            var provider = new TestHardwareProvider(new TestHardware("Static"));
            var initial  = new TestHardware("Initial");
            var added    = new TestHardware("Added");
            var periodic = new ChangeableHardwareProvider(initial);
            var observed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.FromMilliseconds(100))
                .WithProvider("Static", provider)
                .WithProvider("Periodic", periodic)
                .Open();

            monitor.HardwareChanged += (_, e) =>
            {
                if (e.ChangeType == HardwareChangeType.Added && ReferenceEquals(e.Hardware, added))
                {
                    observed.TrySetResult(true);
                }
            };

            // Act
            periodic.SetHardware(initial, added);

            // Assert
            Assert.IsTrue(observed.Task.Wait(TimeSpan.FromSeconds(15)));
            Assert.AreEqual(1, provider.DiscoverCount);
        }

        /// <summary>
        /// Verifies that only the provider with a short interval is rediscovered automatically.
        /// </summary>
        /// <returns>A task that completes after comparing periodic and explicit discovery counts.</returns>
        [TestMethod]
        [DoNotParallelize]
        public async Task PeriodicRediscoveryHonorsProviderIntervals()
        {
            // Arrange
            var fast = new ChangeableHardwareProvider(new TestHardware("Fast"));
            var slow = new ChangeableHardwareProvider(new TestHardware("Slow"));

            using var monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.FromHours(1))
                .WithProviderRediscoveryInterval("fast", TimeSpan.FromMilliseconds(100))
                .WithProvider("Fast", fast)
                .WithProvider("Slow", slow)
                .Open();

            // Act
            await Task.WhenAny(fast.Rediscovered, Task.Delay(TimeSpan.FromSeconds(15)));

            var fastWasRediscovered = fast.Rediscovered.IsCompleted;
            var fastPeriodicCount   = fast.DiscoverCount;
            var slowPeriodicCount   = slow.DiscoverCount;

            monitor.Rediscover();

            // Assert
            Assert.IsTrue(fastWasRediscovered, $"The provider with the short interval was not rediscovered (discovery count: {fastPeriodicCount}).");

            Assert.AreEqual(1, slowPeriodicCount);
            Assert.AreEqual(2, slow.DiscoverCount);
        }

        /// <summary>
        /// Verifies that a provider notification bypasses its periodic interval.
        /// </summary>
        [TestMethod]
        public void ProviderSignalBypassesRediscoveryInterval()
        {
            // Arrange
            var provider = new ChangeableHardwareProvider(new TestHardware("Initial"));

            using var monitor = HardwareMonitor.Create()
                .WithProviderRediscoveryInterval("EventDriven", TimeSpan.Zero)
                .WithProvider("EventDriven", provider)
                .Open();

            // Act
            provider.SignalRediscoveryRequested();

            // Wait for the rediscovery worker's acknowledgement directly.
            var rediscovered = provider.Rediscovered.Wait(TimeSpan.FromSeconds(15));

            // Assert
            Assert.IsTrue(rediscovered, "The provider signal did not trigger rediscovery.");

            Assert.AreEqual(2, provider.DiscoverCount);
        }

        /// <summary>
        /// Verifies that periodic rediscovery runs independently from sensor refresh.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void PeriodicRediscoveryRunsIndependentlyFromSensorRefresh()
        {
            // Arrange
            using var rediscoveryStarted         = new ManualResetEventSlim();
            using var allowRediscoveryToComplete = new ManualResetEventSlim();
            var timeout = TimeSpan.FromSeconds(15);

            var provider = new BlockingPeriodicHardwareProvider(
                rediscoveryStarted,
                allowRediscoveryToComplete,
                new TestHardware("Independent"));

            using var monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.FromMilliseconds(100))
                .WithProvider("Periodic", provider)
                .Open();

            Task<int> refreshTask = null;

            try
            {
                Assert.IsTrue(rediscoveryStarted.Wait(timeout));

                // Act
                refreshTask = Task.Factory.StartNew(
                    () =>
                    {
                        monitor.Refresh();

                        return Environment.CurrentManagedThreadId;
                    },
                    CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

                // Assert
                Assert.IsTrue(refreshTask.Wait(timeout), "Sensor refresh is blocked by periodic rediscovery.");

                Assert.AreNotEqual(refreshTask.Result, provider.RediscoveryThreadID);
            }
            finally
            {
                allowRediscoveryToComplete.Set();

                if (refreshTask is { IsCompleted: false })
                {
                    refreshTask.Wait(timeout);
                }
            }
        }

        /// <summary>
        /// Checks that a 99-millisecond rediscovery interval is rejected.
        /// </summary>
        [TestMethod]
        public void RediscoveryIntervalRejectsValuesBelowMinimum()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => HardwareMonitor.Create().WithRediscoveryInterval(TimeSpan.FromMilliseconds(99)));
        }

        /// <summary>
        /// Checks that a later event handler can rediscover after an earlier handler throws.
        /// </summary>
        [TestMethod]
        public void GlobalHardwareEventHandlersCanReenterMonitorAndFailIndependently()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new ChangeableHardwareProvider(firstHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", provider)
                .Open();

            var reenteredMonitor = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            monitor.HardwareChanged += (_, _) => throw new InvalidOperationException();

            monitor.HardwareChanged += (_, _) =>
            {
                monitor.Rediscover();

                reenteredMonitor.TrySetResult(true);
            };

            provider.SetHardware(firstHardware, secondHardware);

            // Act
            provider.SignalRediscoveryRequested();

            // Assert
            Assert.IsTrue(reenteredMonitor.Task.Wait(TimeSpan.FromSeconds(5)));

            Assert.AreEqual(2, monitor.Hardware.Count);
        }

        /// <summary>
        /// Checks that hardware-change event arguments reject a null hardware reference.
        /// </summary>
        [TestMethod]
        public void HardwareChangedEventArgsRejectNullHardware()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new HardwareChangedEventArgs<IHardware>(null, HardwareChangeType.Added));
        }

        /// <summary>
        /// Verifies that removed hardware is disposed after global event handlers return.
        /// </summary>
        [TestMethod]
        public void RemovedHardwareIsDisposedAfterGlobalEventHandlersReturn()
        {
            // Arrange
            var firstHardware  = new TestHardware("First");
            var secondHardware = new TestHardware("Second");
            var provider       = new ChangeableHardwareProvider(firstHardware);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", provider)
                .Open();

            bool wasDisposedDuringEvent = true;

            monitor.HardwareChanged += (_, e) =>
            {
                if (e.ChangeType == HardwareChangeType.Removed)
                {
                    wasDisposedDuringEvent = ((TestHardware)e.Hardware).IsDisposed;
                }
            };

            provider.SetHardware(secondHardware);

            // Act
            monitor.Rediscover();

            // Assert
            Assert.IsFalse(wasDisposedDuringEvent);

            Assert.IsTrue(firstHardware.IsDisposed);
        }

        /// <summary>
        /// Checks provider timing field names plus the configured TestDiscovery measurement in the report.
        /// </summary>
        [TestMethod]
        public void ReportIncludesProviderTimingDiagnostics()
        {
            // Arrange
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Measured", new TestHardwareProvider(new TestHardware("Measured")))
                .Open();

            // Act
            var report = monitor.GetReport(new HardwareReportOptions { IncludeSMBIOSData = false });

            // Assert
            StringAssert.Contains(report, "- Provider: Measured"                           );
            StringAssert.Contains(report, "LastInitializationDurationMilliseconds:"        );
            StringAssert.Contains(report, "LastDiscoveryDurationMilliseconds:"             );
            StringAssert.Contains(report, "LastOpenDurationMilliseconds:"                  );
            StringAssert.Contains(report, "HardwareMonitorDiagnostics"                     );
            StringAssert.Contains(report, "LastProviderInitializationDurationMilliseconds:");
            StringAssert.Contains(report, "LastProviderDiscoveryDurationMilliseconds:"     );
            StringAssert.Contains(report, "LastDiscoveryMeasurements"                      );
            StringAssert.Contains(report, "- TestDiscovery: 12"                            );
        }

        /// <summary>
        /// Checks that a 140-percent manual target becomes 100 percent with one fan-control refresh.
        /// </summary>
        [TestMethod]
        public void TrySetManualFanDutyPercent_ClampsDutyAndRefreshesFanControls()
        {
            // Arrange
            var control  = new TestFanControl(canSetManualDuty: true, canSetAutomaticMode: false);
            var hardware = new TestHardware("FanControl", controls: new[] { control });

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(hardware))
                .Open();

            // Act
            var success = monitor.TrySetManualFanDutyPercent(hardware, control, 140);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(100, hardware.LastManualDutyPercent);

            Assert.AreSame(control, hardware.LastManualControl);

            Assert.AreEqual(1, hardware.RefreshFanControlsCount);
            Assert.AreEqual(0, hardware.RefreshCount           );
        }

        /// <summary>
        /// Checks that automatic-mode requests fail if the control does not support them.
        /// </summary>
        [TestMethod]
        public void TrySetAutomaticFanControl_RequiresAutomaticCapableControl()
        {
            // Arrange
            var control  = new TestFanControl(canSetManualDuty: true, canSetAutomaticMode: false);
            var hardware = new TestHardware("FanControl", controls: new[] { control });

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(hardware))
                .Open();

            // Act
            var success = monitor.TrySetAutomaticFanControl(hardware, control);

            // Assert
            Assert.IsFalse(success);
            Assert.IsFalse(hardware.AutomaticFanControlRestored);

            Assert.AreEqual(0, hardware.RefreshFanControlsCount);
        }

        /// <summary>
        /// Checks that an asynchronous manual request clamps a negative target to zero with one fan-control refresh.
        /// </summary>
        /// <returns>A task that completes after checking the zero-percent target plus the refresh count.</returns>
        [TestMethod]
        public async Task TrySetManualFanDutyPercentAsync_RefreshesFanControls()
        {
            // Arrange
            var control  = new TestFanControl(canSetManualDuty: true, canSetAutomaticMode: false);
            var hardware = new TestHardware("FanControl", controls: new[] { control });

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(hardware))
                .Open();

            // Act
            var success = await monitor.TrySetManualFanDutyPercentAsync(hardware, control, -10, CancellationToken.None);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(0, hardware.LastManualDutyPercent  );
            Assert.AreEqual(1, hardware.RefreshFanControlsCount);
        }

        /// <summary>
        /// Checks CPU-only then storage-only refresh counts, including an empty category request.
        /// </summary>
        /// <returns>A task that completes after checking the category-specific refresh counts.</returns>
        [TestMethod]
        public async Task CategorizedRefreshExecutesOnlyRequestedHardwareTypes()
        {
            // Arrange
            var cpu     = new TestHardware("CPU", hardwareType: HardwareType.CPU);
            var storage = new TestHardware("Storage", hardwareType: HardwareType.Storage);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("CPU"    , new TestHardwareProvider(cpu))
                .WithProvider("Storage", new TestHardwareProvider(storage))
                .Open();

            // Act
            monitor.Refresh(new[] { HardwareType.CPU });

            // Assert
            Assert.AreEqual(1, cpu    .RefreshCount);
            Assert.AreEqual(0, storage.RefreshCount);

            // Act
            await monitor.RefreshAsync(new[] { HardwareType.Storage }, CancellationToken.None);
            await monitor.RefreshAsync(Array.Empty<HardwareType>()   , CancellationToken.None);

            // Assert
            Assert.AreEqual(1, cpu    .RefreshCount);
            Assert.AreEqual(1, storage.RefreshCount);
        }

        /// <summary>
        /// Verifies that a category refresh advances every root in the selected batch.
        /// </summary>
        [TestMethod]
        public void GetHardwareRefreshSnapshot_TracksAllRootsInSelectedBatch()
        {
            // Arrange
            var cpu     = new TestHardware("CPU"    , hardwareType: HardwareType.CPU);
            var gpu     = new TestHardware("GPU"    , hardwareType: HardwareType.GPU);
            var storage = new TestHardware("Storage", hardwareType: HardwareType.Storage);

            var batch   = new BatchRefreshHardwareProvider(cpu, gpu);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Batch"  , batch)
                .WithProvider("Storage", new TestHardwareProvider(storage))
                .Open();

            var before = monitor.GetHardwareRefreshSnapshot().ToDictionary(entry => entry.Hardware.ID);

            // Act
            monitor.Refresh(new[] { HardwareType.CPU });

            var partial = monitor.GetHardwareRefreshSnapshot().ToDictionary(entry => entry.Hardware.ID);

            monitor.Refresh();

            var full = monitor.GetHardwareRefreshSnapshot().ToDictionary(entry => entry.Hardware.ID);

            // Assert
            Assert.IsGreaterThan(before[cpu.ID].Revision, partial[cpu.ID].Revision);
            Assert.IsGreaterThan(before[gpu.ID].Revision, partial[gpu.ID].Revision);

            Assert.AreEqual(before[storage.ID].Revision, partial[storage.ID].Revision);

            Assert.IsGreaterThan(partial[cpu.ID].Revision    , full[cpu.ID].Revision    );
            Assert.IsGreaterThan(partial[gpu.ID].Revision    , full[gpu.ID].Revision    );
            Assert.IsGreaterThan(partial[storage.ID].Revision, full[storage.ID].Revision);
        }

        /// <summary>
        /// Verifies that rediscovery records retained and replacement roots in the current topology.
        /// </summary>
        [TestMethod]
        public void GetHardwareRefreshSnapshot_TracksRetainedAndReplacementRootsAfterRediscovery()
        {
            // Arrange
            var retained = new TestHardware("Retained");
            var original = new TestHardware("Replaceable") { LastRefreshSucceeded = false };
            var removed  = new TestHardware("Removed");

            var provider = new ChangeableHardwareProvider(retained, original, removed);

            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithRediscoveryInterval(TimeSpan.Zero)
                .WithProvider("Test", provider)
                .Open();

            var before      = monitor.GetHardwareRefreshSnapshot().ToDictionary(entry => entry.Hardware.ID);
            var replacement = new TestHardware("Replacement", id: original.ID);

            provider.SetHardware(retained, replacement);

            // Act
            monitor.Rediscover();

            var after = monitor.GetHardwareRefreshSnapshot().ToDictionary(entry => entry.Hardware.ID);

            // Assert
            Assert.HasCount(2, after);

            Assert.IsFalse(after.ContainsKey(removed.ID));

            Assert.AreSame(retained   , after[retained.ID   ].Hardware);
            Assert.AreSame(replacement, after[replacement.ID].Hardware);

            Assert.IsGreaterThan(before[retained.ID].Revision, after[retained.ID   ].Revision);
            Assert.IsGreaterThan(before[original.ID].Revision, after[replacement.ID].Revision);
        }

        /// <summary>
        /// Checks that synchronous/asynchronous category refreshes reject a null category collection.
        /// </summary>
        /// <returns>A task that completes after checking both null-argument failures.</returns>
        [TestMethod]
        public async Task CategorizedRefreshRejectsNullHardwareTypes()
        {
            // Arrange
            using HardwareMonitor monitor = HardwareMonitor.Create()
                .WithProvider("Test", new TestHardwareProvider(new TestHardware("Test")))
                .Open();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => monitor.Refresh(null));

            await Assert.ThrowsExactlyAsync<ArgumentNullException>(
                () => monitor.RefreshAsync(null, CancellationToken.None));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Simulates an unavailable dependency during provider creation.
        /// </summary>
        private sealed class FailingProviderFactory : IHardwareProviderFactory<TestHardwareProvider>
        {
            #region Public

            /// <inheritdoc/>
            public TestHardwareProvider CreateProvider(DriverDevice driver)
            {
                throw new DllNotFoundException("Provider dependency is unavailable.");
            }

            #endregion
        }

        /// <summary>
        /// Provides a fixed sensor reading for refresh-diagnostics tests.
        /// </summary>
        sealed class TestSensor : ISensor
        {
            #region Constructor

            /// <summary>
            /// Initializes a test sensor with an optional value.
            /// </summary>
            /// <param name="id">The stable sensor identifier.</param>
            /// <param name="value">The optional sensor value.</param>
            public TestSensor(string id, double? value)
            {
                ID    = id;
                Value = value;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name => ID;

            /// <inheritdoc/>
            public SensorType SensorType => SensorType.Temperature;

            /// <inheritdoc/>
            public double? Value { get; }

            /// <inheritdoc/>
            public string Unit => "°C";

            #endregion
        }

        /// <summary>
        /// Records hardware refreshes, fan-control requests and disposal for monitor tests.
        /// </summary>
        sealed class TestHardware :
            IHardware,
            IHardwareRefreshStatus,
            IFanControlController,
            IFanControlRefreshableHardware,
            IDisposable
        {
            #region Constructor

            /// <summary>
            /// Initializes fixed identity/control data with optional refresh callbacks.
            /// </summary>
            /// <param name="name">The hardware display name.</param>
            /// <param name="refresh">The optional callback invoked during each hardware refresh.</param>
            /// <param name="refreshFanControls">The optional callback invoked during each fan-control refresh.</param>
            /// <param name="controls">The control list, or null for an empty list.</param>
            /// <param name="id">The hardware identifier, or null to derive it from the name.</param>
            /// <param name="hardwareType">The hardware category represented by the test object.</param>
            public TestHardware(
                string name,
                Action refresh            = null,
                Action refreshFanControls = null,
                IReadOnlyList<IControl> controls = null,
                string id = null,
                HardwareType hardwareType = HardwareType.Other)
            {
                Name                = name;
                ID                  = id ?? HardwareIDUtilities.CombineSegments("Test", name);
                HardwareType        = hardwareType;
                _refresh            = refresh;
                _refreshFanControls = refreshFanControls;
                _controls           = controls ?? Array.Empty<IControl>();
            }

            #endregion

            #region Fields

            /// <summary>
            /// Callback invoked by each hardware refresh.
            /// </summary>
            private readonly Action                  _refresh;

            /// <summary>
            /// Callback invoked by each fan-control refresh.
            /// </summary>
            private readonly Action                  _refreshFanControls;

            private readonly IReadOnlyList<IControl> _controls;

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether an automatic fan-control request was recorded.
            /// </summary>
            public bool AutomaticFanControlRestored { get; private set; }

            /// <summary>
            /// Gets the control supplied to the latest manual-duty request.
            /// </summary>
            public IFanControl LastManualControl { get; private set; }

            /// <summary>
            /// Gets the percentage supplied to the latest manual-duty request.
            /// </summary>
            public int? LastManualDutyPercent { get; private set; }

            /// <inheritdoc/>
            public IReadOnlyList<IControl> Controls => _controls;

            /// <inheritdoc/>
            public HardwareType HardwareType { get; }

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

            /// <summary>
            /// Gets whether Dispose has been called.
            /// </summary>
            public bool IsDisposed { get; private set; }

            /// <inheritdoc/>
            public bool LastRefreshSucceeded { get; set; } = true;

            /// <inheritdoc/>
            public string Manufacturer => string.Empty;

            /// <inheritdoc/>
            public string Model => string.Empty;

            /// <inheritdoc/>
            public string Name { get; }

            /// <summary>
            /// Gets the number of hardware refresh calls.
            /// </summary>
            public int RefreshCount { get; private set; }

            /// <summary>
            /// Gets the number of fan-control refresh calls.
            /// </summary>
            public int RefreshFanControlsCount { get; private set; }

            /// <inheritdoc/>
            public IReadOnlyList<ISensor> Sensors { get; set; } = Array.Empty<ISensor>();

            /// <inheritdoc/>
            public string SerialNumber => string.Empty;

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> SubHardware { get; set; } = Array.Empty<IHardware>();

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Refresh()
            {
                ++RefreshCount;
                _refresh?.Invoke();
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                IsDisposed = true;
            }

            /// <inheritdoc/>
            public void RefreshFanControls()
            {
                ++RefreshFanControlsCount;
                _refreshFanControls?.Invoke();
            }

            /// <inheritdoc/>
            public bool TrySetAutomaticFanControl(IFanControl control)
            {
                AutomaticFanControlRestored = true;

                return true;
            }

            /// <inheritdoc/>
            public bool TrySetFanControlMode(IFanControl control, FanControlMode mode)
            {
                return mode == FanControlMode.Automatic
                     ? TrySetAutomaticFanControl(control)
                     : control != null
                    && control.CurrentDutyPercent.HasValue
                    && TrySetManualFanDutyPercent(control, (int)Math.Round(control.CurrentDutyPercent.Value));
            }

            /// <inheritdoc/>
            public bool TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
            {
                LastManualControl     = control;
                LastManualDutyPercent = dutyPercent;

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Supplies fixed measured duty plus configurable manual/automatic capabilities for fan-control tests.
        /// </summary>
        sealed class TestFanControl : IFanControl
        {
            #region Constructor

            /// <summary>
            /// Derives supported fan modes from the supplied capability flags.
            /// </summary>
            /// <param name="canSetManualDuty">Whether the control advertises manual-duty support.</param>
            /// <param name="canSetAutomaticMode">Whether the control advertises automatic-mode support.</param>
            public TestFanControl(bool canSetManualDuty, bool canSetAutomaticMode)
            {
                CanSetManualDuty    = canSetManualDuty;
                CanSetAutomaticMode = canSetAutomaticMode;
                SupportedModes = new[]
                {
                    canSetManualDuty ? FanControlMode.ManualDuty : FanControlMode.Unknown,
                    canSetAutomaticMode ? FanControlMode.Automatic : FanControlMode.Unknown,
                }
                    .Where(mode => mode != FanControlMode.Unknown)
                    .ToArray();
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; set; } = "Test/Control/Fan";

            /// <inheritdoc/>
            public string Name => "Fan Control";

            /// <inheritdoc/>
            public ControlType ControlType => ControlType.Fan;

            /// <inheritdoc/>
            public bool CanWrite => CanSetManualDuty || CanSetAutomaticMode;

            /// <inheritdoc/>
            public bool IsWriteRestricted => false;

            /// <inheritdoc/>
            public string WriteSafetyNote => string.Empty;

            /// <inheritdoc/>
            public string SensorID => "Test/Sensor/Fan";

            /// <inheritdoc/>
            public double? CurrentDutyPercent => 42.0;

            /// <inheritdoc/>
            public double? ManualDutyPercent { get; set; }

            /// <inheritdoc/>
            public FanControlMode CurrentMode => FanControlMode.ManualDuty;

            /// <inheritdoc/>
            public IReadOnlyList<FanControlMode> SupportedModes { get; }

            /// <inheritdoc/>
            public bool CanSetManualDuty { get; }

            /// <inheritdoc/>
            public bool CanSetAutomaticMode { get; }

            /// <inheritdoc/>
            public bool CanSetCurvePoints => false;

            /// <inheritdoc/>
            public bool CanSetConfiguration => false;

            #endregion
        }

        /// <summary>
        /// Returns fixed hardware with a discovery counter plus a synthetic timing measurement.
        /// </summary>
        sealed class TestHardwareProvider :
            HardwarePerformanceDiagnosticProviderBase,
            IHardwareProvider,
            IHardwareProviderFactory<TestHardwareProvider>
        {
            #region Constructor

            /// <summary>
            /// Initializes a provider returning the supplied hardware.
            /// </summary>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public TestHardwareProvider(params IHardware[] hardware)
                : this(null, hardware)
            {
            }

            /// <summary>
            /// Initializes fixed discovery results with an optional discovery callback.
            /// </summary>
            /// <param name="discover">The optional callback invoked during discovery.</param>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public TestHardwareProvider(Action discover, params IHardware[] hardware)
            {
                _discover = discover;
                _hardware = hardware;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Callback invoked after recording the synthetic discovery measurement.
            /// </summary>
            private readonly Action                   _discover;

            /// <summary>
            /// Hardware entries returned by the provider.
            /// </summary>
            private readonly IReadOnlyList<IHardware> _hardware;

            /// <summary>
            /// Number of calls to DiscoverHardware.
            /// </summary>
            private int                               _discoverCount;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the discovery call count through a volatile read.
            /// </summary>
            public int DiscoverCount => Volatile.Read(ref _discoverCount);

            #endregion

            #region Public

            /// <summary>
            /// Returns the provider configured by the test.
            /// </summary>
            /// <param name="driver">The unused driver.</param>
            /// <returns>The configured provider.</returns>
            public TestHardwareProvider CreateProvider(DriverDevice driver)
            {
                return this;
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                Interlocked.Increment(ref _discoverCount);

                ClearPerformanceMeasurements();

                AddPerformanceMeasurement(new HardwarePerformanceMeasurement("TestDiscovery", 12));

                _discover?.Invoke();

                return _hardware;
            }

            #endregion
        }

        /// <summary>
        /// Records batch refresh requests for fixed hardware with an optional refresh failure.
        /// </summary>
        sealed class BatchRefreshHardwareProvider :
            HardwarePerformanceDiagnosticProviderBase,
            IHardwareProvider,
            IHardwareBatchRefreshProvider,
            IHardwareProviderFactory<BatchRefreshHardwareProvider>
        {
            #region Constructor

            /// <summary>
            /// Initializes fixed discovery results for batch refresh requests.
            /// </summary>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public BatchRefreshHardwareProvider(params IHardware[] hardware)
            {
                _hardware = hardware;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Hardware entries returned by the provider.
            /// </summary>
            private readonly IReadOnlyList<IHardware> _hardware;

            /// <summary>
            /// Number of calls to DiscoverHardware.
            /// </summary>
            private int                               _discoverCount;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the number of batch refresh requests, including failed requests.
            /// </summary>
            public int BatchRefreshCount { get; private set; }

            /// <summary>
            /// Gets the discovery call count through a volatile read.
            /// </summary>
            public int DiscoverCount => Volatile.Read(ref _discoverCount);

            /// <summary>
            /// Gets hardware identifiers recorded by the latest successful batch refresh.
            /// </summary>
            public IReadOnlyList<string> LastRefreshedHardwareIDs { get; private set; } =
                Array.Empty<string>();

            /// <summary>
            /// Gets or sets whether a batch refresh throws before recording hardware identifiers.
            /// </summary>
            public bool ThrowOnRefresh { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Returns the provider configured by the test.
            /// </summary>
            /// <param name="driver">The unused driver.</param>
            /// <returns>The configured provider.</returns>
            public BatchRefreshHardwareProvider CreateProvider(DriverDevice driver)
            {
                return this;
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                Interlocked.Increment(ref _discoverCount);

                return _hardware;
            }

            /// <inheritdoc/>
            public void RefreshHardware(IReadOnlyList<IHardware> hardware)
            {
                ++BatchRefreshCount;

                if (ThrowOnRefresh)
                {
                    throw new InvalidOperationException();
                }

                LastRefreshedHardwareIDs = hardware.Select(item => item.ID).ToArray();
            }

            #endregion
        }

        /// <summary>
        /// Signals the start of rediscovery. Waits for the release signal and returns fixed hardware.
        /// </summary>
        sealed class BlockingPeriodicHardwareProvider :
            IPeriodicHardwareRediscoveryProvider,
            IHardwareProviderFactory<BlockingPeriodicHardwareProvider>
        {
            #region Constructor

            /// <summary>
            /// Retains rediscovery entry/release signals with fixed hardware.
            /// </summary>
            /// <param name="rediscoveryStarted">The signal set when rediscovery begins.</param>
            /// <param name="allowRediscoveryToComplete">
            /// The signal that releases rediscovery.
            /// </param>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public BlockingPeriodicHardwareProvider(
                ManualResetEventSlim rediscoveryStarted,
                ManualResetEventSlim allowRediscoveryToComplete,
                params IHardware[] hardware)
            {
                _rediscoveryStarted         = rediscoveryStarted;
                _allowRediscoveryToComplete = allowRediscoveryToComplete;
                _hardware                   = hardware;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Signal awaited during rediscovery.
            /// </summary>
            private readonly ManualResetEventSlim        _allowRediscoveryToComplete;

            /// <summary>
            /// Hardware entries returned by the provider.
            /// </summary>
            private readonly IReadOnlyList<IHardware>     _hardware;

            /// <summary>
            /// Signal set when RediscoverHardware begins.
            /// </summary>
            private readonly ManualResetEventSlim        _rediscoveryStarted;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the managed thread identifier recorded by the latest rediscovery.
            /// </summary>
            public int RediscoveryThreadID { get; private set; }

            #endregion

            #region Public

            /// <summary>
            /// Returns the provider configured by the test.
            /// </summary>
            /// <param name="driver">The unused driver.</param>
            /// <returns>The configured provider.</returns>
            public BlockingPeriodicHardwareProvider CreateProvider(DriverDevice driver)
            {
                return this;
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                return _hardware;
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> RediscoverHardware()
            {
                RediscoveryThreadID = Environment.CurrentManagedThreadId;

                _rediscoveryStarted.Set();
                _allowRediscoveryToComplete.Wait();

                return _hardware;
            }

            #endregion
        }

        /// <summary>
        /// Supplies fixed hardware but fails when asked for performance diagnostics.
        /// </summary>
        sealed class FaultyDiagnosticHardwareProvider :
            IHardwareProvider,
            IHardwarePerformanceDiagnosticProvider,
            IHardwareProviderFactory<FaultyDiagnosticHardwareProvider>
        {
            #region Constructor

            /// <summary>
            /// Initializes hardware results for a provider with failing performance diagnostics.
            /// </summary>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public FaultyDiagnosticHardwareProvider(params IHardware[] hardware)
            {
                _hardware = hardware ?? Array.Empty<IHardware>();
            }

            #endregion

            #region Fields

            /// <summary>
            /// Hardware entries returned by the provider.
            /// </summary>
            private readonly IReadOnlyList<IHardware> _hardware;

            #endregion

            #region Public

            /// <summary>
            /// Returns the provider configured by the test.
            /// </summary>
            /// <param name="driver">The unused driver.</param>
            /// <returns>The configured provider.</returns>
            public FaultyDiagnosticHardwareProvider CreateProvider(DriverDevice driver)
            {
                return this;
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                return _hardware;
            }

            /// <inheritdoc/>
            public IReadOnlyList<HardwarePerformanceMeasurement> GetPerformanceMeasurements()
            {
                throw new InvalidOperationException("Diagnostics failed.");
            }

            #endregion
        }

        /// <summary>
        /// Stores replaceable hardware with discovery counts plus explicit rediscovery notifications.
        /// </summary>
        sealed class ChangeableHardwareProvider :
            HardwarePerformanceDiagnosticProviderBase,
            IHardwareProvider,
            IHardwareRediscoveryNotifier,
            IPeriodicHardwareRediscoveryProvider,
            IHardwareProviderFactory<ChangeableHardwareProvider>
        {
            #region Constructor

            /// <summary>
            /// Copies the initial hardware list for synchronized discovery snapshots.
            /// </summary>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public ChangeableHardwareProvider(params IHardware[] hardware)
            {
                _hardware = hardware.ToArray();
            }

            #endregion

            #region Fields

            /// <summary>
            /// Serializes replacement or copying of the provider's hardware list.
            /// </summary>
            private readonly object          _syncRoot = new();

            /// <summary>
            /// Hardware entries returned by the provider.
            /// </summary>
            private IReadOnlyList<IHardware> _hardware;

            /// <summary>
            /// Number of calls to DiscoverHardware.
            /// </summary>
            private int                     _discoverCount;

            /// <summary>
            /// Signals the first rediscovery of the provider.
            /// </summary>
            private readonly TaskCompletionSource<bool> _rediscovered = new(TaskCreationOptions.RunContinuationsAsynchronously);

            #endregion

            #region Properties

            /// <summary>
            /// Gets the discovery call count through a volatile read.
            /// </summary>
            public int DiscoverCount => Volatile.Read(ref _discoverCount);

            /// <summary>
            /// Gets a task that completes on the first rediscovery.
            /// </summary>
            public Task Rediscovered => _rediscovered.Task;

            #endregion

            #region Public

            /// <summary>
            /// Returns the provider configured by the test.
            /// </summary>
            /// <param name="driver">The unused driver.</param>
            /// <returns>The configured provider.</returns>
            public ChangeableHardwareProvider CreateProvider(DriverDevice driver)
            {
                return this;
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                Interlocked.Increment(ref _discoverCount);

                lock (_syncRoot)
                {
                    return _hardware.ToArray();
                }
            }

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> RediscoverHardware()
            {
                var hardware = DiscoverHardware();

                _rediscovered.TrySetResult(true);

                return hardware;
            }

            /// <summary>
            /// Replaces the provider's hardware with a copied list under its synchronization lock.
            /// </summary>
            /// <param name="hardware">The hardware returned by discovery.</param>
            public void SetHardware(params IHardware[] hardware)
            {
                lock (_syncRoot)
                {
                    _hardware = hardware.ToArray();
                }
            }

            /// <summary>
            /// Raises RediscoveryRequested when a subscriber is present.
            /// </summary>
            public void SignalRediscoveryRequested()
            {
                RediscoveryRequested?.Invoke(this, EventArgs.Empty);
            }

            #endregion

            #region Events

            /// <inheritdoc/>
            public event EventHandler RediscoveryRequested;

            #endregion
        }

        #endregion
    }
}
