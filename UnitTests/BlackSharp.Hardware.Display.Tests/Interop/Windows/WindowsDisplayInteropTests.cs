// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.MacOS.Structures;
using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Interop.Windows.Enums;
using BlackSharp.Hardware.Display.Interop.Windows.Structures;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.Display.Tests.Parsing;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Display.Tests.Interop.Windows
{
    /// <summary>
    /// Verifies the behavior of Windows display interop.
    /// </summary>
    [TestClass]
    public sealed class WindowsDisplayInteropTests
    {
        #region Public

        /// <summary>
        /// Verifies that display config interop structures match Windows abi.
        /// </summary>
        [TestMethod]
        public void DisplayConfigInteropStructuresMatchWindowsAbi()
        {
            // Act and assert
            AssertInteropSize<DisplayConfigLuid>(8);
            AssertInteropSize<DisplayConfigPathSourceInfo>(20);
            AssertInteropSize<DisplayConfigPathTargetInfo>(48);
            AssertInteropSize<DisplayConfigPathInfo>(72);
            AssertInteropSize<DisplayConfigDeviceInfoHeader>(20);
            AssertInteropSize<DisplayConfigTargetDeviceName>(420);
            AssertInteropSize<DisplayConfigSourceDeviceName>(84);
            AssertInteropSize<DisplayConfigVideoSignalInfo>(48);
            AssertInteropSize<DisplayConfigModeInfo>(64);
        }

        /// <summary>
        /// Verifies that setup API gdi and monitor interop structures match Windows abi.
        /// </summary>
        [TestMethod]
        public void SetupApiGdiAndMonitorInteropStructuresMatchWindowsAbi()
        {
            // Act and assert
            AssertInteropSize<DevMode>(220);
            AssertInteropSize<DeviceInterfaceData>(IntPtr.Size == 8 ? 32 : 28);
            AssertInteropSize<DeviceInfoData>(IntPtr.Size == 8 ? 32 : 28);
            AssertInteropSize<MonitorInfoEx>(104);
            AssertInteropSize<PhysicalMonitor>(IntPtr.Size == 8 ? 264 : 260);
            AssertInteropSize<MonitorTimingReport>(12);
            AssertInteropSize<CGSize>(16);
        }

        /// <summary>
        /// Verifies that display assembly has no WMI dependency.
        /// </summary>
        [TestMethod]
        public void DisplayAssemblyHasNoWmiDependency()
        {
            // Arrange
            var assembly = typeof(DisplayHardwareProvider).Assembly;

            // Act and assert
            Assert.IsFalse(assembly.GetReferencedAssemblies().Any(reference =>
                StringComparer.OrdinalIgnoreCase.Equals(reference.Name, "System.Management")));

            Assert.IsNull(assembly.GetType("System.Management.ManagementObjectSearcher", false));
        }

        /// <summary>
        /// Verifies pure Windows display mappings and mode conversion independently from an attached monitor.
        /// </summary>
        [TestMethod]
        public void WindowsDisplayMappingsAndModeConversionCoverEveryValueFamily()
        {
            // Arrange
            var target = new DisplayConfigPathTargetInfo
            {
                AdapterID = new DisplayConfigLuid { HighPart = 1, LowPart = 2 },
                ID        = 3,
            };

            // Act and assert
            Assert.AreEqual("device", WindowsDisplayDeviceEnumerator.CreateID(target, "device"));

            StringAssert.Contains(WindowsDisplayDeviceEnumerator.CreateID(target, string.Empty), "DisplayConfig");

            Assert.AreEqual(string.Empty, WindowsDisplayDeviceEnumerator.DecodeManufacturerID(0));

            Assert.IsFalse(WindowsDisplayDeviceEnumerator.IsInternalConnection(0));

            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsInternalConnection(6));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsInternalConnection(11));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsInternalConnection(13));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsInternalConnection(0x80000000));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsGenericMonitorDevicePath(string.Empty));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsGenericMonitorDevicePath(@"\\?\DISPLAY#Default_Monitor#1"));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsGenericMonitorDevicePath(@"\\?\DISPLAY#Generic_Monitor#1"));

            Assert.IsFalse(WindowsDisplayDeviceEnumerator.IsGenericMonitorDevicePath(@"\\?\DISPLAY#ABC123#1"));

            var expectedConnections = new[]
            {
                DisplayConnectionType.VGA,
                DisplayConnectionType.SVideo,
                DisplayConnectionType.CompositeVideo,
                DisplayConnectionType.ComponentVideo,
                DisplayConnectionType.DVI,
                DisplayConnectionType.HDMI,
                DisplayConnectionType.LVDS,
                DisplayConnectionType.Unknown,
                DisplayConnectionType.Unknown,
                DisplayConnectionType.Unknown,
                DisplayConnectionType.DisplayPort,
                DisplayConnectionType.EmbeddedDisplayPort,
                DisplayConnectionType.Unknown,
                DisplayConnectionType.Unknown,
                DisplayConnectionType.Unknown,
                DisplayConnectionType.Wireless,
                DisplayConnectionType.USB,
                DisplayConnectionType.Virtual,
                DisplayConnectionType.USB,
            };

            for (uint value = 0; value < expectedConnections.Length; ++value)
            {
                Assert.AreEqual(expectedConnections[value], WindowsDisplayDeviceEnumerator.MapConnectionType(value));
            }

            Assert.AreEqual(DisplayConnectionType.Internal, WindowsDisplayDeviceEnumerator.MapConnectionType(0x80000063));
            Assert.AreEqual(DisplayConnectionType.Unknown , WindowsDisplayDeviceEnumerator.MapConnectionType(99)        );

            foreach (var technology in (MonitorDisplayTechnologyType[])Enum.GetValues(typeof(MonitorDisplayTechnologyType)))
            {
                _ = WindowsDisplayDeviceEnumerator.MapPanelTechnology(technology);
            }

            var emptyMode = WindowsDisplayDeviceEnumerator.CreateDevMode();

            Assert.AreEqual(Marshal.SizeOf<DevMode>(), emptyMode.Size);

            Assert.IsNull(WindowsDisplayDeviceEnumerator.ConvertMode(default, DisplayModeSource.OperatingSystem));

            var devMode = new DevMode
            {
                PixelsWidth      = 2560,
                PixelsHeight     = 1440,
                DisplayFrequency = 144,
                DisplayFlags     = 2,
            };
            var converted = WindowsDisplayDeviceEnumerator.ConvertMode(devMode, DisplayModeSource.OperatingSystem);

            Assert.AreEqual(2560 , converted.Width        );
            Assert.AreEqual(1440 , converted.Height       );
            Assert.AreEqual(144.0, converted.RefreshRateHz);

            Assert.IsTrue(converted.IsInterlaced);

            Assert.IsNull(WindowsDisplayDeviceEnumerator.ConvertRational(new DisplayConfigRational { Numerator = 1, Denominator = 0 }));

            Assert.AreEqual(2.5, WindowsDisplayDeviceEnumerator.ConvertRational(new DisplayConfigRational { Numerator = 5, Denominator = 2 }));

            Assert.IsTrue(WindowsDisplayDeviceEnumerator.ModesEqual(converted, converted));

            Assert.IsFalse(WindowsDisplayDeviceEnumerator.ModesEqual(
                converted,
                new DisplayMode(1920, 1080, 60, false, null, DisplayModeSource.OperatingSystem)));
        }

        /// <summary>
        /// Verifies Windows topology projection, filtering, fallback EDID handling and physical-monitor enrichment.
        /// </summary>
        [TestMethod]
        public void WindowsDisplayEnumeratorProjectsDeterministicTopology()
        {
            // Arrange
            var api = new TestWindowsDisplayDataSource(CreateWindowsPaths(), CreateWindowsModes())
            {
                ThrowForTargetFour = true,
            };
            var enumerator = new WindowsDisplayDeviceEnumerator(
                new DisplayHardwareProviderOptions
                {
                    MaximumDisplays              = 8,
                    EnablePhysicalMonitorQueries = true,
                },
                api);

            // Act and assert
            var displays = enumerator.GetDisplays();
            api.ThrowForTargetFour = false;
            var keys = enumerator.GetDisplayTopologyKeys();

            Assert.AreEqual(1                         , displays.Count                          );
            Assert.AreEqual(1                         , keys.Count                              );
            Assert.AreEqual("Test Monitor"            , displays[0].Name                        );
            Assert.AreEqual(DisplayConnectionType.HDMI, displays[0].ConnectionType              );
            Assert.AreEqual(2560                      , displays[0].CurrentMode.Width           );
            Assert.AreEqual(1440                      , displays[0].CurrentMode.Height          );
            Assert.AreEqual(144.0                     , displays[0].CurrentMode.RefreshRateHz   );
            Assert.AreEqual(67500.0                   , displays[0].CurrentHorizontalFrequencyHz);

            Assert.IsTrue(displays[0].IsPrimary);

            Assert.AreEqual(DisplayPanelTechnology.OrganicLightEmittingDiode, displays[0].PanelTechnology);

            api.FailQuery = true;

            Assert.AreEqual(0, enumerator.GetDisplays().Count           );
            Assert.AreEqual(0, enumerator.GetDisplayTopologyKeys().Count);

            var fallbackApi = new TestWindowsDisplayDataSource(
                new[] { CreateWindowsPaths()[0] },
                CreateWindowsModes())
            {
                UseGenericPath        = true,
                FailDirectMonitorRead = true,
                ReturnStoredEdid      = true,
            };
            var fallbackEnumerator = new WindowsDisplayDeviceEnumerator(
                new DisplayHardwareProviderOptions
                {
                    IncludeDisconnectedDisplays = true,
                    MaximumDisplays             = 1,
                },
                fallbackApi);

            Assert.AreEqual(1, fallbackEnumerator.GetDisplays().Count           );
            Assert.AreEqual(1, fallbackEnumerator.GetDisplayTopologyKeys().Count);

            var zeroLimit = new WindowsDisplayDeviceEnumerator(
                new DisplayHardwareProviderOptions { MaximumDisplays = 0 },
                new TestWindowsDisplayDataSource(CreateWindowsPaths(), CreateWindowsModes()));

            Assert.AreEqual(0, zeroLimit.GetDisplays().Count           );
            Assert.AreEqual(0, zeroLimit.GetDisplayTopologyKeys().Count);

            var blankApi = new TestWindowsDisplayDataSource(
                new[] { CreateWindowsPaths()[0] },
                CreateWindowsModes())
            {
                BlankTargetMetadata     = true,
                DirectManufacturer      = "Fallback Manufacturer",
                ReturnInvalidDirectEdid = true,
            };
            var blankDisplay = new WindowsDisplayDeviceEnumerator(
                new DisplayHardwareProviderOptions { MaximumDisplays = 1 },
                blankApi).GetDisplays().Single();

            Assert.AreEqual("Display"              , blankDisplay.Name            );
            Assert.AreEqual("Fallback Manufacturer", blankDisplay.ManufacturerName);

            var generatedNameApi = new TestWindowsDisplayDataSource(
                new[] { CreateWindowsPaths()[0] },
                CreateWindowsModes())
            {
                BlankFriendlyName       = true,
                ReturnInvalidDirectEdid = true,
            };

            StringAssert.Contains(
                new WindowsDisplayDeviceEnumerator(
                    new DisplayHardwareProviderOptions { MaximumDisplays = 1 },
                    generatedNameApi).GetDisplays().Single().Name,
                "1234");

            Assert.IsFalse(string.IsNullOrWhiteSpace(WindowsDisplayDeviceEnumerator.DecodeManufacturerID(0xAC10)));

            Assert.IsTrue(EdidParser.TryParse(EdidTestData.CreateCompleteBaseEdid(), out var parsedEdid));
            Assert.IsTrue(WindowsDisplayDeviceEnumerator.IsBetterEdidCandidate(
                EdidTestData.CreateCompleteBaseEdid(),
                parsedEdid,
                Array.Empty<byte>()));

            Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsDisplayDeviceEnumerator(null, null));
        }

        /// <summary>
        /// Verifies macOS zero-limit enumeration and nullable refresh-rate comparison with simulated interop.
        /// </summary>
        [TestMethod]
        public void MacOSDisplayEnumeratorHandlesZeroLimitAndNullableRates()
        {
            // Arrange
            var zeroLimit = new MacOSDisplayDeviceEnumerator(
                new DisplayHardwareProviderOptions { MaximumDisplays = 0 },
                new TestMacOSDisplayApi());

            // Act and assert
            Assert.AreEqual(0, zeroLimit.GetDisplays().Count           );
            Assert.AreEqual(0, zeroLimit.GetDisplayTopologyKeys().Count);

            var api = new TestMacOSDisplayApi();
            var enumerator = new MacOSDisplayDeviceEnumerator(
                new DisplayHardwareProviderOptions { MaximumDisplays = 4 },
                api);
            var displays = enumerator.GetDisplays();
            var keys     = enumerator.GetDisplayTopologyKeys();

            Assert.AreEqual(2   , displays.Count                        );
            Assert.AreEqual(3   , keys.Count                            );
            Assert.AreEqual(2   , displays[0].OperatingSystemModes.Count);
            Assert.AreEqual(1920, displays[0].CurrentMode.Width         );

            Assert.IsTrue(displays[0].IsInternal);
            Assert.IsTrue(displays[0].IsPrimary);

            Assert.IsNull(displays[1].CurrentMode);

            Assert.IsGreaterThan(0, api.ReleaseCount);

            api.ReturnError = true;

            Assert.AreEqual(0, enumerator.GetDisplays().Count           );
            Assert.AreEqual(0, enumerator.GetDisplayTopologyKeys().Count);

            Assert.IsTrue(MacOSDisplayDeviceEnumerator.NullableRatesEqual(60.0, 60.005));

            Assert.IsFalse(MacOSDisplayDeviceEnumerator.NullableRatesEqual(60.0, 61.0));

            Assert.IsTrue(MacOSDisplayDeviceEnumerator.NullableRatesEqual(null, null));

            Assert.IsFalse(MacOSDisplayDeviceEnumerator.NullableRatesEqual(60.0, null));

            Assert.ThrowsExactly<ArgumentNullException>(() => new MacOSDisplayDeviceEnumerator(null, null));
        }

        /// <summary>
        /// Verifies that a generated macOS display name follows the active hardware culture.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void MacOSDisplayNameFollowsCultureWithoutEnumeration()
        {
            // Arrange
            var previousCulture = HardwareLocalization.Culture;

            try
            {
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("en-US");

                var enumerator = new MacOSDisplayDeviceEnumerator(
                    new DisplayHardwareProviderOptions { MaximumDisplays = 4 }, new TestMacOSDisplayApi());

                var display = enumerator.GetDisplays()[0];
                var name    = display.Name;

                // Act
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");

                // Assert
                Assert.AreEqual("Display 0x1234", name);
                Assert.AreEqual("Anzeige 0x1234", display.Name);
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts interop size.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="expectedSize">The expected size used by the operation.</param>
        private static void AssertInteropSize<T>(int expectedSize)
        {
            Assert.AreEqual(expectedSize, Marshal.SizeOf<T>(), typeof(T).Name);
        }

        /// <summary>
        /// Creates representative active, duplicate, inactive and disappearing Windows display paths.
        /// </summary>
        private static DisplayConfigPathInfo[] CreateWindowsPaths()
        {
            var adapter = new DisplayConfigLuid { HighPart = 1, LowPart = 2 };
            var active = new DisplayConfigPathInfo
            {
                SourceInfo = new DisplayConfigPathSourceInfo { AdapterID = adapter, ID = 1 },
                TargetInfo = new DisplayConfigPathTargetInfo
                {
                    AdapterID        = adapter,
                    ID               = 1,
                    ModeInfoIndex    = 0,
                    OutputTechnology = 5,
                    TargetAvailable  = true,
                },
                Flags = 1,
            };
            var duplicate = active;
            duplicate.TargetInfo.ID = 2;
            var inactive = active;
            inactive.TargetInfo.ID              = 3;
            inactive.TargetInfo.TargetAvailable = false;
            inactive.Flags                      = 0;
            var disappearing = active;
            disappearing.TargetInfo.ID = 4;

            return new[] { active, duplicate, inactive, disappearing };
        }

        /// <summary>
        /// Creates an authoritative target-mode entry for Windows topology projection.
        /// </summary>
        private static DisplayConfigModeInfo[] CreateWindowsModes()
        {
            return new[]
            {
                new DisplayConfigModeInfo
                {
                    TargetMode = new DisplayConfigTargetMode
                    {
                        TargetVideoSignalInfo = new DisplayConfigVideoSignalInfo
                        {
                            PixelRate               = 241500000,
                            HorizontalSyncFrequency = new DisplayConfigRational { Numerator = 67500, Denominator = 1 },
                            VerticalSyncFrequency   = new DisplayConfigRational { Numerator = 144, Denominator = 1 },
                            ActiveSize              = new DisplayConfig2DRegion { Width = 2560, Height = 1440 },
                            ScanLineOrdering        = 1,
                        },
                    },
                },
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies deterministic CoreGraphics display and mode data.
        /// </summary>
        sealed class TestMacOSDisplayApi : IMacOSDisplayApi
        {
            #region Properties

            /// <summary>
            /// Gets or sets whether active-display enumeration should fail.
            /// </summary>
            public bool ReturnError { get; set; }

            /// <summary>
            /// Gets the number of released Core Foundation objects.
            /// </summary>
            public int ReleaseCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public int GetActiveDisplayList(uint maximumDisplays, uint[] activeDisplays, out uint displayCount)
            {
                if (ReturnError)
                {
                    displayCount = 0;

                    return 1;
                }

                var ids   = new uint[] { 10, 11, 12 };
                var count = Math.Min(ids.Length, activeDisplays.Length);

                Array.Copy(ids, activeDisplays, count);
                displayCount = (uint)count;

                return 0;
            }

            /// <inheritdoc/>
            public uint GetDisplayVendorNumber(uint displayID)
            {
                if (displayID == 12)
                {
                    throw new InvalidOperationException("Display disappeared.");
                }

                return displayID == 10 ? 0x4C2D : uint.MaxValue;
            }

            /// <inheritdoc/>
            public uint GetDisplayModelNumber(uint displayID) => displayID == 10 ? 0x1234u : uint.MaxValue;

            /// <inheritdoc/>
            public uint GetDisplaySerialNumber(uint displayID) => displayID == 10 ? 42u : 0u;

            /// <inheritdoc/>
            public CGSize GetDisplayScreenSize(uint displayID)
            {
                return displayID == 10
                    ? new CGSize { Width = 600, Height = 340 }
                    : new CGSize { Width = 0, Height = -1 };
            }

            /// <inheritdoc/>
            public bool IsDisplayBuiltIn(uint displayID) => displayID == 10;

            /// <inheritdoc/>
            public bool IsDisplayMain(uint displayID) => displayID == 10;

            /// <inheritdoc/>
            public IntPtr CopyDisplayMode(uint displayID) => displayID == 10 ? new IntPtr(100) : IntPtr.Zero;

            /// <inheritdoc/>
            public IntPtr CopyAllDisplayModes(uint displayID) => new IntPtr(displayID + 1000);

            /// <inheritdoc/>
            public long GetArrayCount(IntPtr array) => 4;

            /// <inheritdoc/>
            public IntPtr GetArrayValue(IntPtr array, long index)
            {
                return index == 2 ? IntPtr.Zero : new IntPtr(index + 1);
            }

            /// <inheritdoc/>
            public long GetDisplayModeWidth(IntPtr mode)
            {
                return mode == new IntPtr(4) ? 1280 : 1920;
            }

            /// <inheritdoc/>
            public long GetDisplayModeHeight(IntPtr mode)
            {
                return mode == new IntPtr(4) ? 720 : 1080;
            }

            /// <inheritdoc/>
            public double GetDisplayModeRefreshRate(IntPtr mode)
            {
                if (mode == new IntPtr(2))
                {
                    return 60.005;
                }

                return mode == new IntPtr(4) ? 0 : 60;
            }

            /// <inheritdoc/>
            public void Release(IntPtr value)
            {
                ++ReleaseCount;
            }

            #endregion
        }

        /// <summary>
        /// Supplies deterministic Windows topology and monitor metadata.
        /// </summary>
        sealed class TestWindowsDisplayDataSource : IWindowsDisplayDataSource
        {
            #region Constructor

            /// <summary>
            /// Initializes a Windows display data source.
            /// </summary>
            public TestWindowsDisplayDataSource(DisplayConfigPathInfo[] paths, DisplayConfigModeInfo[] modes)
            {
                _paths = paths;
                _modes = modes;
            }

            #endregion

            #region Fields

            readonly DisplayConfigPathInfo[] _paths;

            readonly DisplayConfigModeInfo[] _modes;

            #endregion

            #region Properties

            public bool FailQuery { get; set; }

            public bool UseGenericPath { get; set; }

            public bool FailDirectMonitorRead { get; set; }

            public bool ReturnStoredEdid { get; set; }

            public bool ThrowForTargetFour { get; set; }

            public bool BlankTargetMetadata { get; set; }

            public bool BlankFriendlyName { get; set; }

            public bool ReturnInvalidDirectEdid { get; set; }

            public string DirectManufacturer { get; set; } = "Test Manufacturer";

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryQueryDisplayConfiguration(uint flags, out DisplayConfigPathInfo[] paths, out DisplayConfigModeInfo[] modes)
            {
                paths = FailQuery ? Array.Empty<DisplayConfigPathInfo>() : _paths;
                modes = FailQuery ? Array.Empty<DisplayConfigModeInfo>() : _modes;

                return !FailQuery;
            }

            /// <inheritdoc/>
            public DisplayConfigTargetDeviceName GetTargetName(DisplayConfigPathTargetInfo target)
            {
                if (target.ID == 4 && ThrowForTargetFour)
                {
                    throw new InvalidOperationException("Target disappeared.");
                }

                return new DisplayConfigTargetDeviceName
                {
                    EdidManufactureID         = BlankTargetMetadata ? (ushort)0 : (ushort)0x4C2D,
                    EdidProductCodeID         = BlankTargetMetadata ? (ushort)0 : (ushort)0x1234,
                    MonitorFriendlyDeviceName = BlankTargetMetadata || BlankFriendlyName ? string.Empty : "Test Monitor",
                    MonitorDevicePath = UseGenericPath
                        ? @"\\?\DISPLAY#Generic_Monitor#1"
                        : @"\\?\DISPLAY#TEST123#1",
                };
            }

            /// <inheritdoc/>
            public string GetSourceName(DisplayConfigPathSourceInfo source) => @"\\.\DISPLAY1";

            /// <inheritdoc/>
            public IReadOnlyList<DisplayMode> GetOperatingSystemModes(string sourceName)
            {
                return new[] { new DisplayMode(2560, 1440, 144, false, null, DisplayModeSource.OperatingSystem) };
            }

            /// <inheritdoc/>
            public bool TryReadMonitorDevice(string expectedDevicePath, out byte[] edid, out string manufacturer)
            {
                edid = FailDirectMonitorRead
                    ? Array.Empty<byte>()
                    : ReturnInvalidDirectEdid
                        ? new byte[1]
                        : EdidTestData.CreateCompleteBaseEdid();
                manufacturer = DirectManufacturer;

                return !FailDirectMonitorRead;
            }

            /// <inheritdoc/>
            public bool TryReadSingleStoredMonitorDevice(out byte[] edid, out string manufacturer)
            {
                edid         = ReturnStoredEdid ? EdidTestData.CreateCompleteBaseEdid() : Array.Empty<byte>();
                manufacturer = "Stored Manufacturer";

                return ReturnStoredEdid;
            }

            /// <inheritdoc/>
            public IntPtr FindMonitor(string sourceName, out bool isPrimary)
            {
                isPrimary = true;

                return new IntPtr(1);
            }

            /// <inheritdoc/>
            public void PopulatePhysicalMonitorInformation(DisplayDeviceInfo display, IntPtr monitor, bool includePhysicalMonitorValues, bool includeVCPValues)
            {
                display.PanelTechnology = DisplayPanelTechnology.OrganicLightEmittingDiode;
            }

            #endregion
        }

        #endregion
    }
}
