// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.Tests.Abstractions.Models
{
    /// <summary>
    /// Verifies the behavior of sensor registry.
    /// </summary>
    [TestClass]
    public sealed class SensorRegistryTests
    {
        #region Public

        /// <summary>
        /// Verifies that add keeps lookup and order synchronized.
        /// </summary>
        [TestMethod]
        public void Add_KeepsLookupAndOrderSynchronized()
        {
            // Arrange
            var registry = new SensorRegistry<TestSensor>();
            var first    = new TestSensor("First");
            var second   = new TestSensor("Second");

            // Act
            registry.Add("first" , first );
            registry.Add("second", second);

            // Assert
            Assert.AreSame(first , registry["first"] );
            Assert.AreSame(second, registry["second"]);

            CollectionAssert.AreEqual(new[] { first, second }, registry.Sensors.ToArray());
        }

        /// <summary>
        /// Verifies that for each updates every registered sensor.
        /// </summary>
        [TestMethod]
        public void ForEach_UpdatesEveryRegisteredSensor()
        {
            // Arrange
            var registry = new SensorRegistry<TestSensor>();

            var first  = registry.Add("first" , new TestSensor("First") );
            var second = registry.Add("second", new TestSensor("Second"));

            // Act
            registry.ForEach(sensor => sensor.Value = 42.0);

            // Assert
            Assert.AreEqual(42.0, first.Value );
            Assert.AreEqual(42.0, second.Value);
        }

        /// <summary>
        /// Verifies that comparer controls lookup.
        /// </summary>
        [TestMethod]
        public void ComparerControlsLookup()
        {
            // Arrange
            var registry = new SensorRegistry<TestSensor>(StringComparer.OrdinalIgnoreCase);

            var sensor = registry.Add("sensor", new TestSensor("Sensor"));

            // Act
            var found = registry.TryGet("SENSOR", out var result);

            // Assert
            Assert.IsTrue(found);

            Assert.AreSame(sensor, result);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test sensor implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestSensor : ISensor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestSensor"/> class.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            public TestSensor(string id)
            {
                ID = id;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name => ID;

            /// <inheritdoc/>
            public SensorType SensorType => SensorType.Data;

            /// <inheritdoc/>
            public double? Value { get; set; }

            /// <inheritdoc/>
            public string Unit => string.Empty;

            #endregion
        }

        #endregion
    }
}
