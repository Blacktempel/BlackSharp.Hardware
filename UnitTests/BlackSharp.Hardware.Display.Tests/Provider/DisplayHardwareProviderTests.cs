// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Provider;

namespace BlackSharp.Hardware.Display.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of display hardware provider.
    /// </summary>
    [TestClass]
    public sealed class DisplayHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider reports display changes through typed events.
        /// </summary>
        [TestMethod]
        public void ProviderSupportsTypedEventsWithoutPeriodicRediscovery()
        {
            // Act and assert
            Assert.IsTrue(typeof(IHardwareChangeNotifier<DisplayHardware>)
                .IsAssignableFrom(typeof(DisplayHardwareProvider)));

            Assert.IsTrue(typeof(IHardwareRediscoveryNotifier ).IsAssignableFrom(typeof(DisplayHardwareProvider)));

            Assert.IsFalse(typeof(IPeriodicHardwareRediscoveryProvider)
                .IsAssignableFrom(typeof(DisplayHardwareProvider)));
        }

        /// <summary>
        /// Verifies that provider creates hardware and honors maximum display count.
        /// </summary>
        [TestMethod]
        public void DiscoverHardware_CreatesHardwareAndHonorsMaximumDisplayCount()
        {
            // Arrange
            var enumerator = new TestEnumerator(
                new DisplayDeviceInfo { ID = "1", Name = "First" },
                new DisplayDeviceInfo { ID = "2", Name = "Second" },
                null);

            using var provider = new DisplayHardwareProvider(
                enumerator,
                new DisplayHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = false,
                    MaximumDisplays                = 1,
                });

            var hardware = provider.DiscoverDisplayHardware();

            // Act
            var untyped = provider.DiscoverHardware();

            // Assert
            Assert.AreEqual(1      , hardware.Count      );
            Assert.AreEqual("First", hardware[0].Name    );
            Assert.AreEqual(1      , untyped.Count       );
            Assert.AreEqual(2      , enumerator.CallCount);

            Assert.IsTrue(provider.GetPerformanceMeasurements().Any(
                measurement => measurement.Name == nameof(IDisplayDeviceEnumerator.GetDisplays)));
        }

        /// <summary>
        /// Verifies that provider contains enumerator failures and negative limits.
        /// </summary>
        [TestMethod]
        public void DiscoverDisplayHardware_ContainsEnumeratorFailuresAndNegativeLimits()
        {
            // Arrange
            using var failingProvider = new DisplayHardwareProvider(
                new FailingEnumerator(),
                new DisplayHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = false,
                });

            using var limitedProvider = new DisplayHardwareProvider(
                new TestEnumerator(new DisplayDeviceInfo { ID = "1" }),
                new DisplayHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = false,
                    MaximumDisplays                = -1,
                });

            // Act and assert
            Assert.AreEqual(0, failingProvider.DiscoverDisplayHardware().Count);
            Assert.AreEqual(0, limitedProvider.DiscoverDisplayHardware().Count);
        }

        /// <summary>
        /// Verifies that provider rejects null enumerator.
        /// </summary>
        [TestMethod]
        public void ProviderRejectsNullEnumerator()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new DisplayHardwareProvider((IDisplayDeviceEnumerator)null));
        }

        /// <summary>
        /// Verifies that provider raises typed events and updates current hardware.
        /// </summary>
        [TestMethod]
        public void DiscoverDisplayHardware_RaisesTypedEventsAndUpdatesCurrentHardware()
        {
            // Arrange
            var first = new DisplayDeviceInfo { ID = "1", Name = "First" };

            var second = new DisplayDeviceInfo { ID = "2", Name = "Second" };

            var enumerator = new MutableEnumerator(first);

            using var provider = new DisplayHardwareProvider(
                enumerator,
                new DisplayHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = false,
                });

            var changes = new List<HardwareChangedEventArgs<DisplayHardware>>();

            provider.HardwareChanged += (_, e) => changes.Add(e);

            provider.DiscoverDisplayHardware();

            // Act
            provider.DiscoverDisplayHardware();

            // Assert
            Assert.AreEqual(0, changes.Count          );
            Assert.AreEqual(1, provider.Hardware.Count);

            enumerator.SetDisplays(first, second);

            var addedHardware = provider.DiscoverDisplayHardware();

            Assert.AreEqual(2                       , addedHardware.Count     );
            Assert.AreEqual(2                       , provider.Hardware.Count );
            Assert.AreEqual(1                       , changes.Count           );
            Assert.AreEqual(HardwareChangeType.Added, changes[0].ChangeType   );
            Assert.AreEqual("Second"                , changes[0].Hardware.Name);

            enumerator.SetDisplays(second);

            var remainingHardware = provider.DiscoverDisplayHardware();

            Assert.AreEqual(1                         , remainingHardware.Count );
            Assert.AreEqual(1                         , provider.Hardware.Count );
            Assert.AreEqual(2                         , changes.Count           );
            Assert.AreEqual(HardwareChangeType.Removed, changes[1].ChangeType   );
            Assert.AreEqual("First"                   , changes[1].Hardware.Name);
        }

        /// <summary>
        /// Verifies that provider retains snapshot when enumeration temporarily fails.
        /// </summary>
        [TestMethod]
        public void DiscoverDisplayHardware_RetainsSnapshotWhenEnumerationTemporarilyFails()
        {
            // Arrange
            var enumerator = new MutableEnumerator(
                new DisplayDeviceInfo { ID = "1", Name = "First" });

            using var provider = new DisplayHardwareProvider(
                enumerator,
                new DisplayHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = false,
                });

            var changes = new List<HardwareChangedEventArgs<DisplayHardware>>();

            provider.HardwareChanged += (_, e) => changes.Add(e);

            provider.DiscoverDisplayHardware();

            enumerator.ThrowOnGet = true;

            // Act
            var hardware = provider.DiscoverDisplayHardware();

            // Assert
            Assert.AreEqual(1, hardware.Count         );
            Assert.AreEqual(1, provider.Hardware.Count);
            Assert.AreEqual(0, changes.Count          );
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Discovers failing entries exposed by the system.
        /// </summary>
        sealed class FailingEnumerator : IDisplayDeviceEnumerator
        {
            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
            {
                throw new InvalidOperationException("Expected test failure.");
            }

            #endregion
        }

        /// <summary>
        /// Discovers test entries exposed by the system.
        /// </summary>
        sealed class TestEnumerator : IDisplayDeviceEnumerator
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestEnumerator"/> class.
            /// </summary>
            /// <param name="displays">The displays used by the operation.</param>
            public TestEnumerator(params DisplayDeviceInfo[] displays)
            {
                _displays = displays;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known displays entries used by this component.
            /// </summary>
            private readonly IReadOnlyList<DisplayDeviceInfo> _displays;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the call count.
            /// </summary>
            public int CallCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
            {
                ++CallCount;

                return _displays;
            }

            #endregion
        }

        /// <summary>
        /// Discovers mutable entries exposed by the system.
        /// </summary>
        sealed class MutableEnumerator :
            IDisplayDeviceEnumerator,
            IDisplayTopologyEnumerator
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MutableEnumerator"/> class.
            /// </summary>
            /// <param name="displays">The displays used by the operation.</param>
            public MutableEnumerator(params DisplayDeviceInfo[] displays)
            {
                _displays = displays.ToArray();
            }

            #endregion

            #region Fields

            /// <summary>
            /// Synchronizes access to state shared by concurrent operations.
            /// </summary>
            private readonly object                  _syncRoot = new();

            /// <summary>
            /// Stores the known displays entries used by this component.
            /// </summary>
            private IReadOnlyList<DisplayDeviceInfo> _displays;

            private bool                             _throwOnGet;

            /// <summary>
            /// Defines the expected size of get displays call count.
            /// </summary>
            private int                              _getDisplaysCallCount;

            /// <summary>
            /// Defines the expected size of get topology call count.
            /// </summary>
            private int                              _getTopologyCallCount;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the throw on get.
            /// </summary>
            public bool ThrowOnGet
            {
                get
                {
                    lock (_syncRoot)
                    {
                        return _throwOnGet;
                    }
                }
                set
                {
                    lock (_syncRoot)
                    {
                        _throwOnGet = value;
                    }
                }
            }

            /// <summary>
            /// Gets the get displays call count.
            /// </summary>
            public int GetDisplaysCallCount => Volatile.Read(ref _getDisplaysCallCount);

            /// <summary>
            /// Gets the get topology call count.
            /// </summary>
            public int GetTopologyCallCount => Volatile.Read(ref _getTopologyCallCount);

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
            {
                Interlocked.Increment(ref _getDisplaysCallCount);

                lock (_syncRoot)
                {
                    if (_throwOnGet)
                    {
                        throw new InvalidOperationException("Expected test failure.");
                    }

                    return _displays.ToArray();
                }
            }

            /// <inheritdoc/>
            public IReadOnlyList<string> GetDisplayTopologyKeys()
            {
                Interlocked.Increment(ref _getTopologyCallCount);

                lock (_syncRoot)
                {
                    return _displays
                        .Where(display => display != null)
                        .Select(display => display.ID)
                        .ToArray();
                }
            }

            /// <summary>
            /// Verifies that set displays.
            /// </summary>
            /// <param name="displays">The displays used by the operation.</param>
            public void SetDisplays(params DisplayDeviceInfo[] displays)
            {
                lock (_syncRoot)
                {
                    _displays = displays.ToArray();
                }
            }

            #endregion
        }

        #endregion
    }
}
