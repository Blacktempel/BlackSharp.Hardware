// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;

namespace BlackSharp.Hardware.Tests.Abstractions.Monitoring
{
    /// <summary>
    /// Verifies the behavior of hardware change tracker.
    /// </summary>
    [TestClass]
    public class HardwareChangeTrackerTests
    {
        #region Public

        /// <summary>
        /// Verifies that the initial update establishes the baseline snapshot.
        /// </summary>
        [TestMethod]
        public void InitialUpdateEstablishesSnapshotWithoutRaisingChanges()
        {
            // Arrange
            var hardware = new TestHardware("First");
            var tracker  = new HardwareChangeTracker<TestHardware>();

            // Act
            var changes =
                tracker.Update(new[] { hardware });

            // Assert
            Assert.AreEqual(0, changes.Count         );
            Assert.AreEqual(1, tracker.Hardware.Count);

            Assert.AreSame(hardware, tracker.Hardware[0]);
        }

        /// <summary>
        /// Verifies that update reports added and removed hardware by ID.
        /// </summary>
        [TestMethod]
        public void Update_ReportsAddedAndRemovedHardwareByID()
        {
            // Arrange
            var first   = new TestHardware("First");
            var second  = new TestHardware("Second");
            var tracker = new HardwareChangeTracker<TestHardware>();

            tracker.Update(new[] { first });

            var addedChanges =
                tracker.Update(new[] { first, second });

            // Act
            var removedChanges =
                tracker.Update(new[] { second });

            // Assert
            Assert.AreEqual(1                       , addedChanges.Count        );
            Assert.AreEqual(HardwareChangeType.Added, addedChanges[0].ChangeType);

            Assert.AreSame(second, addedChanges[0].Hardware);

            Assert.AreEqual(1                         , removedChanges.Count        );
            Assert.AreEqual(HardwareChangeType.Removed, removedChanges[0].ChangeType);

            Assert.AreSame(first, removedChanges[0].Hardware);
        }

        /// <summary>
        /// Verifies that update keeps healthy instance and replaces failed instance.
        /// </summary>
        [TestMethod]
        public void Update_KeepsHealthyInstanceAndReplacesFailedInstance()
        {
            // Arrange
            var healthy          = new TestHardware("Display", true);
            var healthyCandidate = new TestHardware("Display", true);
            var tracker          = new HardwareChangeTracker<TestHardware>();

            tracker.Update(new[] { healthy });

            // Act
            tracker.Update(new[] { healthyCandidate });

            // Assert
            Assert.AreSame(healthy, tracker.Hardware[0]);

            healthy.LastRefreshSucceeded = false;

            var replacement = new TestHardware("Display", true);

            var changes =
                tracker.Update(new[] { replacement });

            Assert.AreEqual(0, changes.Count);

            Assert.AreSame(replacement, tracker.Hardware[0]);
        }

        /// <summary>
        /// Verifies that raise changes continues after subscriber failure.
        /// </summary>
        [TestMethod]
        public void RaiseChanges_ContinuesAfterSubscriberFailure()
        {
            // Arrange
            var hardware = new TestHardware("First");

            var change = new HardwareChangedEventArgs<TestHardware>(hardware, HardwareChangeType.Added);

            bool secondSubscriberCalled = false;
            EventHandler<HardwareChangedEventArgs<TestHardware>> handlers =
                (_, _) => throw new InvalidOperationException();

            handlers += (_, _) => secondSubscriberCalled = true;

            // Act
            HardwareChangeTracker<TestHardware>.RaiseChanges(
                this,
                handlers,
                new[] { change });

            // Assert
            Assert.IsTrue(secondSubscriberCalled);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test hardware implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestHardware : IHardware, IHardwareRefreshStatus
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestHardware"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="lastRefreshSucceeded">The last refresh succeeded used by the operation.</param>
            public TestHardware(string name, bool lastRefreshSucceeded = true)
            {
                Name                 = name;
                ID                   = HardwareIDUtilities.CombineSegments("Test", name);
                LastRefreshSucceeded = lastRefreshSucceeded;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

            /// <inheritdoc/>
            public HardwareType HardwareType => HardwareType.Other;

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public IReadOnlyList<IHardwareInformation> Information =>
                Array.Empty<IHardwareInformation>();

            /// <inheritdoc/>
            public bool LastRefreshSucceeded { get; set; }

            /// <inheritdoc/>
            public string Manufacturer => string.Empty;

            /// <inheritdoc/>
            public string Model => string.Empty;

            /// <inheritdoc/>
            public string Name { get; }

            /// <inheritdoc/>
            public IReadOnlyList<ISensor> Sensors => Array.Empty<ISensor>();

            /// <inheritdoc/>
            public string SerialNumber => string.Empty;

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Refresh()
            {
            }

            #endregion
        }

        #endregion
    }
}
