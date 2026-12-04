// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;

namespace BlackSharp.Hardware.Tests.Abstractions.Models
{
    /// <summary>
    /// Verifies the behavior of sensor lifecycle collection.
    /// </summary>
    [TestClass]
    public sealed class SensorLifecycleCollectionTests
    {
        #region Public

        /// <summary>
        /// Verifies that the stale threshold has an independent default and normalizes negative values.
        /// </summary>
        [TestMethod]
        public void StaleThresholdHasIndependentDefaultAndNormalizesNegativeValues()
        {
            // Arrange and act
            var options          = new SensorLifecycleOptions();
            var defaultThreshold = options.MissingValueStaleThreshold;
            var disabled         = SensorLifecycleOptions.NormalizeMissingValueStaleThreshold(0);
            var negative         = SensorLifecycleOptions.NormalizeMissingValueStaleThreshold(-1);
            var custom           = SensorLifecycleOptions.NormalizeMissingValueStaleThreshold(17);

            options.MissingValueStaleThreshold = 7;
            var clone = options.Clone();

            // Assert
            Assert.AreEqual(5, defaultThreshold);
            Assert.AreEqual(0, disabled);
            Assert.AreEqual(0, negative);
            Assert.AreEqual(17, custom);
            Assert.AreEqual(7, clone.MissingValueStaleThreshold);
        }

        /// <summary>
        /// Verifies that default threshold retains published sensor until limit.
        /// </summary>
        [TestMethod]
        public void Synchronize_DefaultThresholdRetainsPublishedSensorUntilLimit()
        {
            // Arrange
            var options = new SensorLifecycleOptions();

            var sensors = new SensorLifecycleCollection(options);

            sensors.Synchronize(new[] { CreateSensor("S0", 42.0) });

            // Act
            sensors.Synchronize(new[] { CreateSensor("S0", null) });

            // Assert
            Assert.AreEqual(1, sensors.Sensors.Count);

            Assert.IsFalse(sensors.Sensors[0].Value.HasValue);

            for (int missingSample = 1; missingSample < options.MissingValueRemovalThreshold; ++missingSample)
            {
                sensors.Synchronize(Array.Empty<ISensor>());
            }

            Assert.AreEqual(0, sensors.Sensors.Count);
        }

        /// <summary>
        /// Verifies that five missing readings mark a sensor stale, recovery clears the mark, and fifty remove it.
        /// </summary>
        [TestMethod]
        public void Synchronize_StaleStateRecoversBeforeDefaultRemovalLimit()
        {
            // Arrange
            var options = new SensorLifecycleOptions();
            var sensors = new SensorLifecycleCollection(options);

            const int DefaultRemovalLimit    = 50;
            const int ExpectedStaleThreshold = 5;

            sensors.Synchronize(new[] { CreateSensor("S0", 42.0) });

            // Act and assert
            Assert.AreEqual(DefaultRemovalLimit, options.MissingValueRemovalThreshold);

            for (int missingSample = 1; missingSample < ExpectedStaleThreshold; ++missingSample)
            {
                sensors.Synchronize(Array.Empty<ISensor>());

                Assert.IsFalse(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);

                Assert.AreEqual(42.0, ((ISensorLifecycleState)sensors.Sensors[0]).LastValidValue);
            }

            sensors.Synchronize(Array.Empty<ISensor>());

            Assert.IsTrue(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);
            Assert.IsFalse(sensors.Sensors[0].Value.HasValue);

            Assert.AreEqual(42.0, ((ISensorLifecycleState)sensors.Sensors[0]).LastValidValue);
            Assert.AreEqual(ExpectedStaleThreshold, ((ISensorLifecycleState)sensors.Sensors[0]).StaleAfterMissingValues);

            sensors.Synchronize(new[] { CreateSensor("S0", 43.0) });

            Assert.IsFalse(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);

            Assert.AreEqual(43.0, sensors.Sensors[0].Value);
            Assert.AreEqual(43.0, ((ISensorLifecycleState)sensors.Sensors[0]).LastValidValue);

            for (int missingSample = 1; missingSample < options.MissingValueRemovalThreshold; ++missingSample)
            {
                sensors.Synchronize(Array.Empty<ISensor>());
            }

            Assert.AreEqual(1, sensors.Sensors.Count);

            Assert.IsTrue(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);

            sensors.Synchronize(Array.Empty<ISensor>());

            Assert.AreEqual(0, sensors.Sensors.Count);
        }

        /// <summary>
        /// Verifies that configured threshold retains published sensor until limit.
        /// </summary>
        [TestMethod]
        public void Synchronize_ConfiguredThresholdRetainsPublishedSensorUntilLimit()
        {
            // Arrange
            var sensors = new SensorLifecycleCollection(
                new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 3,
                    MissingValueStaleThreshold   = 2,
                });

            sensors.Synchronize(new[] { CreateSensor("S0", 42.0) });

            // Act
            sensors.Synchronize(new[] { CreateSensor("S0", null) });

            // Assert
            Assert.AreEqual(1, sensors.Sensors.Count);

            Assert.IsFalse(sensors.Sensors[0].Value.HasValue);

            sensors.Synchronize(new[] { CreateSensor("S0", double.NaN) });

            Assert.AreEqual(1, sensors.Sensors.Count);

            Assert.IsFalse(sensors.Sensors[0].Value.HasValue);
            Assert.IsTrue(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);

            sensors.Synchronize(new[] { CreateSensor("S0", double.PositiveInfinity) });

            Assert.AreEqual(0, sensors.Sensors.Count);
        }

        /// <summary>
        /// Verifies that missing candidate counts as missing value.
        /// </summary>
        [TestMethod]
        public void Synchronize_MissingCandidateCountsAsMissingValue()
        {
            // Arrange
            var sensors = new SensorLifecycleCollection(
                new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 2,
                });

            sensors.Synchronize(new[] { CreateSensor("S0", 42.0) });

            // Act
            sensors.Synchronize(Array.Empty<ISensor>());

            // Assert
            Assert.AreEqual(1, sensors.Sensors.Count);

            Assert.IsFalse(sensors.Sensors[0].Value.HasValue);

            sensors.Synchronize(Array.Empty<ISensor>());

            Assert.AreEqual(0, sensors.Sensors.Count);
        }

        /// <summary>
        /// Verifies that a sensor awaiting its first value stays hidden.
        /// </summary>
        [TestMethod]
        public void Synchronize_SensorWithoutPublishedValueStaysHidden()
        {
            // Arrange
            var sensors = new SensorLifecycleCollection(
                new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 0,
                });

            // Act
            sensors.Synchronize(new[] { CreateSensor("S0", null) });

            // Assert
            Assert.AreEqual(0, sensors.Sensors.Count);
        }

        /// <summary>
        /// Verifies that zero removal and stale threshold keep a published sensor across missing values.
        /// </summary>
        [TestMethod]
        public void Synchronize_ZeroThresholdsKeepPublishedSensorAcrossMissingValues()
        {
            // Arrange
            var sensors = new SensorLifecycleCollection(
                new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 0,
                    MissingValueStaleThreshold   = 0,
                });

            sensors.Synchronize(new[] { CreateSensor("S0", 42.0) });

            // Act
            for (int i = 0; i < 5; ++i)
            {
                sensors.Synchronize(Array.Empty<ISensor>());
            }

            // Assert
            Assert.AreEqual(1   , sensors.Sensors.Count);
            Assert.AreEqual("S0", sensors.Sensors[0].ID);

            Assert.IsFalse(sensors.Sensors[0].Value.HasValue);
            Assert.IsFalse(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);

            Assert.AreEqual(42.0, ((ISensorLifecycleState)sensors.Sensors[0]).LastValidValue);
            Assert.AreEqual(0, ((ISensorLifecycleState)sensors.Sensors[0]).StaleAfterMissingValues);
        }

        /// <summary>
        /// Verifies that disabling removal leaves the independent stale threshold active.
        /// </summary>
        [TestMethod]
        public void Synchronize_ZeroRemovalThresholdStillMarksSensorStale()
        {
            // Arrange
            var sensors = new SensorLifecycleCollection(new SensorLifecycleOptions
            {
                MissingValueRemovalThreshold = 0,
                MissingValueStaleThreshold   = 2,
            });

            sensors.Synchronize(new[] { CreateSensor("S0", 42.0) });

            // Act
            sensors.Synchronize(Array.Empty<ISensor>());
            sensors.Synchronize(Array.Empty<ISensor>());

            // Assert
            Assert.AreEqual(1, sensors.Sensors.Count);

            Assert.IsTrue(((ISensorLifecycleState)sensors.Sensors[0]).IsStale);

            Assert.AreEqual(42.0, ((ISensorLifecycleState)sensors.Sensors[0]).LastValidValue);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create sensor.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="value">The value to use for create sensor.</param>
        /// <returns>A new sensor instance.</returns>
        private static ISensor CreateSensor(string id, double? value)
        {
            return new TestSensor
            {
                ID         = id,
                Name       = id,
                SensorType = SensorType.Temperature,
                Unit       = HardwareUnits.Celsius,
                Value      = value,
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test sensor implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestSensor : ISensor
        {
            #region Properties

            /// <inheritdoc/>
            public string ID { get; set; }

            /// <inheritdoc/>
            public string Name { get; set; }

            /// <inheritdoc/>
            public SensorType SensorType { get; set; }

            /// <inheritdoc/>
            public double? Value { get; set; }

            /// <inheritdoc/>
            public string Unit { get; set; }

            #endregion
        }

        #endregion
    }
}
