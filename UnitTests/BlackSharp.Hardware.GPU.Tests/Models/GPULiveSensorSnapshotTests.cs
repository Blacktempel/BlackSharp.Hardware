// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of GPU live sensor snapshot.
    /// </summary>
    [TestClass]
    public sealed class GPULiveSensorSnapshotTests
    {
        #region Public

        /// <summary>
        /// Verifies that set fan creates sparse slots and applies first fan to legacy properties.
        /// </summary>
        [TestMethod]
        public void SetFan_CreatesSparseSlotsAndAppliesFirstFanToLegacyProperties()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();

            // Act
            snapshot.SetFan(1, 1250.0, 42.0);

            // Assert
            Assert.AreEqual(2, snapshot.Fans.Count);

            Assert.IsFalse(snapshot.FanRpm.HasValue);
            Assert.IsFalse(snapshot.FanDuty.HasValue);

            Assert.AreEqual(1250.0, snapshot.Fans[1].Rpm.GetValueOrDefault() , 0.0001);
            Assert.AreEqual(42.0  , snapshot.Fans[1].Duty.GetValueOrDefault(), 0.0001);

            snapshot.SetFan(0, 1100.0, 35.0);

            Assert.AreEqual(1100.0, snapshot.FanRpm.GetValueOrDefault() , 0.0001);
            Assert.AreEqual(35.0  , snapshot.FanDuty.GetValueOrDefault(), 0.0001);
        }

        /// <summary>
        /// Verifies that set hot spot temperature sensor tracks sparse sensors and maximum temperature.
        /// </summary>
        [TestMethod]
        public void SetHotSpotTemperatureSensor_TracksSparseSensorsAndMaximumTemperature()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();

            snapshot.SetHotSpotTemperatureSensor(2, 75.0);

            // Act
            snapshot.SetHotSpotTemperatureSensor(0, 80.0);

            // Assert
            Assert.AreEqual(3, snapshot.HotSpotTemperatureSensors.Count);
            Assert.AreEqual(80.0, snapshot.HotSpotTemperature.GetValueOrDefault()          , 0.0001);
            Assert.AreEqual(80.0, snapshot.HotSpotTemperatureSensors[0].GetValueOrDefault(), 0.0001);

            Assert.IsFalse(snapshot.HotSpotTemperatureSensors[1].HasValue);

            Assert.AreEqual(75.0, snapshot.HotSpotTemperatureSensors[2].GetValueOrDefault(), 0.0001);
        }

        /// <summary>
        /// Keeps both aggregate temperatures aligned when the hottest individual probe changes.
        /// </summary>
        [TestMethod]
        public void TemperatureAggregatesFollowHottestIndividualSensors()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot
            {
                HotSpotTemperature = 60.0,
                MemoryTemperature  = 50.0,
            };

            // Act
            snapshot.SetHotSpotTemperatureSensor(0, 80.0);
            snapshot.SetHotSpotTemperatureSensor(1, 85.0);

            snapshot.SetMemoryTemperatureSensor("A0", "GPU Memory A0 Temperature", 65.0);
            snapshot.SetMemoryTemperatureSensor("B0", "GPU Memory B0 Temperature", 70.0);

            // Assert
            Assert.AreEqual(85.0, snapshot.HotSpotTemperature);
            Assert.AreEqual(70.0, snapshot.MemoryTemperature );

            // Act
            snapshot.SetHotSpotTemperatureSensor(1, 75.0);
            snapshot.SetMemoryTemperatureSensor("B0", "GPU Memory B0 Temperature", 60.0);

            // Assert
            Assert.AreEqual(80.0, snapshot.HotSpotTemperature);
            Assert.AreEqual(65.0, snapshot.MemoryTemperature );
        }

        /// <summary>
        /// Verifies that set power connector pin tracks all measurements in matching slots.
        /// </summary>
        [TestMethod]
        public void SetPowerConnectorPin_TracksAllMeasurementsInMatchingSlots()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();

            // Act
            snapshot.SetPowerConnectorPin(2, 12.1, 8.5, 102.85);

            // Assert
            Assert.AreEqual(3, snapshot.PowerConnectorPinVoltages.Count);
            Assert.AreEqual(3, snapshot.PowerConnectorPinCurrents.Count);
            Assert.AreEqual(3, snapshot.PowerConnectorPinPowers.Count  );

            Assert.IsFalse(snapshot.PowerConnectorPinVoltages[0].HasValue);

            Assert.AreEqual(12.1  , snapshot.PowerConnectorPinVoltages[2].GetValueOrDefault(), 0.0001);
            Assert.AreEqual(8.5   , snapshot.PowerConnectorPinCurrents[2].GetValueOrDefault(), 0.0001);
            Assert.AreEqual(102.85, snapshot.PowerConnectorPinPowers[2].GetValueOrDefault()  , 0.0001);

            Assert.IsTrue(snapshot.HasAnyValue);
        }

        /// <summary>
        /// Verifies that a GPU snapshot merge fills only missing readings.
        /// </summary>
        [TestMethod]
        public void FillMissingFrom_MergesTelemetryWithoutOverwritingExistingValues()
        {
            // Arrange
            var target = new GPULiveSensorSnapshot
            {
                DeviceName      = "RTX",
                CoreTemperature = 60.0,
            };

            target.SetFan(0, 1000.0, null);

            target.SetHotSpotTemperatureSensor(0, 70.0);

            target.SetMemoryTemperatureSensor("A0", "GPU Memory A0 Temperature", 68.0);

            target.SetPowerConnectorPin(0, 12.0, null, null);

            var source = new GPULiveSensorSnapshot
            {
                DeviceName                = "NVIDIA GeForce RTX 4090",
                CoreTemperature           = 99.0,
                MemoryTemperature         = 72.0,
                MemoryJunctionTemperature = 80.0,
                PackagePower              = 450.0,
                PowerConnectorTotalPower  = 420.0,
            };

            source.SetFan(0, 2000.0, 45.0);
            source.SetFan(1, 1500.0, 50.0);

            source.SetHotSpotTemperatureSensor(0, 88.0);
            source.SetHotSpotTemperatureSensor(1, 82.0);

            source.SetMemoryTemperatureSensor("A0", "GPU Memory A0 Temperature", 90.0);
            source.SetMemoryTemperatureSensor("B0", "GPU Memory B0 Temperature", 74.0);

            source.SetPowerConnectorPin(0, 12.2, 9.0, 109.8);
            source.SetPowerConnectorPin(1, 12.1, 8.0, 96.8 );

            // Act
            target.FillMissingFrom(source);

            // Assert
            Assert.AreEqual("NVIDIA GeForce RTX 4090", target.DeviceName);
            Assert.AreEqual(60.0  , target.CoreTemperature.GetValueOrDefault()             , 0.0001);
            Assert.AreEqual(74.0  , target.MemoryTemperature.GetValueOrDefault()           , 0.0001);
            Assert.AreEqual(80.0  , target.MemoryJunctionTemperature.GetValueOrDefault()   , 0.0001);
            Assert.AreEqual(450.0 , target.PackagePower.GetValueOrDefault()                , 0.0001);
            Assert.AreEqual(1000.0, target.FanRpm.GetValueOrDefault()                      , 0.0001);
            Assert.AreEqual(45.0  , target.FanDuty.GetValueOrDefault()                     , 0.0001);
            Assert.AreEqual(1500.0, target.Fans[1].Rpm.GetValueOrDefault()                 , 0.0001);
            Assert.AreEqual(50.0  , target.Fans[1].Duty.GetValueOrDefault()                , 0.0001);
            Assert.AreEqual(82.0  , target.HotSpotTemperature.GetValueOrDefault()          , 0.0001);
            Assert.AreEqual(70.0  , target.HotSpotTemperatureSensors[0].GetValueOrDefault(), 0.0001);
            Assert.AreEqual(82.0  , target.HotSpotTemperatureSensors[1].GetValueOrDefault(), 0.0001);
            Assert.AreEqual(2     , target.MemoryTemperatureSensors.Count);
            Assert.AreEqual(68.0 , target.MemoryTemperatureSensors.Single(sensor => sensor.ID == "A0").Temperature.GetValueOrDefault(), 0.0001);
            Assert.AreEqual(74.0 , target.MemoryTemperatureSensors.Single(sensor => sensor.ID == "B0").Temperature.GetValueOrDefault(), 0.0001);
            Assert.AreEqual(12.0 , target.PowerConnectorPinVoltages[0].GetValueOrDefault()                                            , 0.0001);
            Assert.AreEqual(9.0  , target.PowerConnectorPinCurrents[0].GetValueOrDefault()                                            , 0.0001);
            Assert.AreEqual(109.8, target.PowerConnectorPinPowers[0].GetValueOrDefault()                                              , 0.0001);
            Assert.AreEqual(12.1 , target.PowerConnectorPinVoltages[1].GetValueOrDefault()                                            , 0.0001);
            Assert.AreEqual(420.0, target.PowerConnectorTotalPower.GetValueOrDefault()                                                , 0.0001);
        }

        /// <summary>
        /// Verifies that fill missing from ignores null snapshot.
        /// </summary>
        [TestMethod]
        public void FillMissingFrom_IgnoresNullSnapshot()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot
            {
                CoreTemperature = 42.0,
            };

            // Act
            snapshot.FillMissingFrom(null);

            // Assert
            Assert.AreEqual(42.0, snapshot.CoreTemperature.GetValueOrDefault(), 0.0001);
        }

        /// <summary>
        /// Verifies that fill missing from merges power policy domains by native ID.
        /// </summary>
        [TestMethod]
        public void FillMissingFrom_MergesPowerPolicyDomainsByNativeID()
        {
            // Arrange
            var target = new GPULiveSensorSnapshot { PowerLimit = 400.0 };
            var source = new GPULiveSensorSnapshot { PowerLimit = 450.0 };

            target.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.BoardPower1      , SensorType.Power, 120.0));
            source.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.BoardPower1      , SensorType.Power, 150.0));
            source.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(NvidiaGpuPowerPolicyDomain.BoardInputCurrent, SensorType.Current, 18.0));

            // Act
            target.FillMissingFrom(source);

            // Assert
            Assert.AreEqual(400.0, target.PowerLimit);
            Assert.AreEqual(2, target.PowerPolicySensors.Count);
            Assert.AreEqual(120.0, target.PowerPolicySensors.Single(sensor => sensor.Domain == NvidiaGpuPowerPolicyDomain.BoardPower1).Value);
            Assert.AreEqual( 18.0, target.PowerPolicySensors.Single(sensor => sensor.Domain == NvidiaGpuPowerPolicyDomain.BoardInputCurrent).Value);
        }

        /// <summary>
        /// Verifies that each fixed power limit alone counts as telemetry and can be merged.
        /// </summary>
        [TestMethod]
        public void FixedPowerLimitsCountAsAvailableTelemetry()
        {
            // Arrange
            var defaultLimit = new GPULiveSensorSnapshot { DefaultPowerLimit = 200.0 };
            var maximumLimit = new GPULiveSensorSnapshot { MaximumPowerLimit = 220.0 };
            var target       = new GPULiveSensorSnapshot { PowerLimit = 55.0 };

            // Act
            target.FillMissingFrom(defaultLimit);
            target.FillMissingFrom(maximumLimit);

            // Assert
            Assert.IsTrue(defaultLimit.HasAnyValue);
            Assert.IsTrue(maximumLimit.HasAnyValue);

            Assert.AreEqual(55.0 , target.PowerLimit);
            Assert.AreEqual(200.0, target.DefaultPowerLimit);
            Assert.AreEqual(220.0, target.MaximumPowerLimit);
        }

        /// <summary>
        /// Verifies that snapshots merge missing quantities by channel index and rail ID.
        /// </summary>
        [TestMethod]
        public void FillMissingFrom_MergesPowerRailsByNativeChannelAndID()
        {
            // Arrange
            var target = new GPULiveSensorSnapshot();
            var source = new GPULiveSensorSnapshot();

            target.PowerRails.Add(new GPUPowerRailSnapshot(0, 246, true , false, false, 50.0, null, null));
            source.PowerRails.Add(new GPUPowerRailSnapshot(0, 246, true , false, false, 55.0, 4.0 , 12.0));
            source.PowerRails.Add(new GPUPowerRailSnapshot(1, 246, true , false, false, 60.0, null, null));
            source.PowerRails.Add(new GPUPowerRailSnapshot(0, 218, false, true , false, 90.0, null, null));

            // Act
            target.FillMissingFrom(source);

            // Assert
            Assert.IsTrue(target.HasAnyValue);

            Assert.AreEqual(3   , target.PowerRails.Count);
            Assert.AreEqual(50.0, target.PowerRails[0].Power);
            Assert.AreEqual(4.0 , target.PowerRails[0].Current);
            Assert.AreEqual(12.0, target.PowerRails[0].Voltage);
            Assert.AreEqual(60.0, target.PowerRails.Single(rail => rail.ChannelIndex == 1 && rail.RailID == 246).Power);
            Assert.AreEqual(90.0, target.PowerRails.Single(rail => rail.ChannelIndex == 0 && rail.RailID == 218).Power);
        }

        /// <summary>
        /// Verifies that negative sensor indexes throw.
        /// </summary>
        [TestMethod]
        public void NegativeSensorIndexesThrow()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();

            // Act and assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => snapshot.SetFan(-1, 1000.0, 50.0));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => snapshot.SetHotSpotTemperatureSensor(-1, 80.0));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => snapshot.SetPowerConnectorPin(-1, 12.0, 1.0, 12.0));
        }

        #endregion
    }
}
