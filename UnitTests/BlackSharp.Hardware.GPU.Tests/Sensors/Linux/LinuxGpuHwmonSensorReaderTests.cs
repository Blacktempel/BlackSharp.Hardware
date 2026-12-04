// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.Linux;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Linux
{
    /// <summary>
    /// Verifies the behavior of Linux GPU hwmon sensor reader.
    /// </summary>
    [TestClass]
    public sealed class LinuxGpuHwmonSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that reads AMD GPU temperatures fan PWM voltage and power.
        /// </summary>
        [TestMethod]
        public void ReadsAmdGpuTemperaturesFanPwmVoltageAndPower()
        {
            // Act
            var devicePath = CreateTemporaryDevicePath();

            // Assert
            try
            {
                var hwmonPath = Path.Combine(devicePath, "hwmon", "hwmon0");

                Directory.CreateDirectory(hwmonPath);

                WriteValue(hwmonPath, "name"          , "amdgpu"   );
                WriteValue(hwmonPath, "temp1_label"   , "edge"     );
                WriteValue(hwmonPath, "temp1_input"   , "65000"    );
                WriteValue(hwmonPath, "temp2_label"   , "junction" );
                WriteValue(hwmonPath, "temp2_input"   , "81000"    );
                WriteValue(hwmonPath, "temp3_label"   , "mem"      );
                WriteValue(hwmonPath, "temp3_input"   , "76000"    );
                WriteValue(hwmonPath, "fan1_input"    , "1500"     );
                WriteValue(hwmonPath, "pwm1"          , "128"      );
                WriteValue(hwmonPath, "pwm1_max"      , "255"      );
                WriteValue(hwmonPath, "in0_label"     , "vddgfx"   );
                WriteValue(hwmonPath, "in0_input"     , "950"      );
                WriteValue(hwmonPath, "power1_label"  , "PPT"      );
                WriteValue(hwmonPath, "power1_average", "123000000");

                var snapshot = new LinuxGpuHwmonSensorReader(devicePath).Read(0);

                Assert.AreEqual(65.0                 , snapshot.CoreTemperature.Value   , 0.001);
                Assert.AreEqual(81.0                 , snapshot.HotSpotTemperature.Value, 0.001);
                Assert.AreEqual(76.0                 , snapshot.MemoryTemperature.Value , 0.001);
                Assert.AreEqual(1500.0               , snapshot.Fans[0].Rpm.Value       , 0.001);
                Assert.AreEqual(128.0 / 255.0 * 100.0, snapshot.Fans[0].Duty.Value      , 0.001);
                Assert.AreEqual(0.95                 , snapshot.CoreVoltage.Value       , 0.001);
                Assert.AreEqual(123.0                , snapshot.PackagePower.Value      , 0.001);
            }
            finally
            {
                Directory.Delete(devicePath, true);
            }
        }

        /// <summary>
        /// Verifies that maps unlabeled and vendor specific channels.
        /// </summary>
        [TestMethod]
        public void MapsUnlabeledAndVendorSpecificChannels()
        {
            // Act
            var devicePath = CreateTemporaryDevicePath();

            // Assert
            try
            {
                var hwmonPath = Path.Combine(devicePath, "hwmon", "hwmon1");

                Directory.CreateDirectory(hwmonPath);

                WriteValue(hwmonPath, "temp1_input"  , "55000"   );
                WriteValue(hwmonPath, "in0_label"    , "vddgfx"  );
                WriteValue(hwmonPath, "in0_input"    , "875"     );
                WriteValue(hwmonPath, "in1_label"    , "vddmem"  );
                WriteValue(hwmonPath, "in1_input"    , "1350"    );
                WriteValue(hwmonPath, "in2_label"    , "vddsoc"  );
                WriteValue(hwmonPath, "in2_input"    , "1025"    );
                WriteValue(hwmonPath, "power1_label" , "board"   );
                WriteValue(hwmonPath, "power1_input" , "64000000");

                var snapshot = new LinuxGpuHwmonSensorReader(devicePath).Read(0);

                Assert.AreEqual(55.0 , snapshot.CoreTemperature.Value, 0.001);
                Assert.AreEqual(0.875, snapshot.CoreVoltage.Value    , 0.001);
                Assert.AreEqual(1.35 , snapshot.MemoryVoltage.Value  , 0.001);
                Assert.AreEqual(1.025, snapshot.SocVoltage.Value     , 0.001);
                Assert.AreEqual(64.0 , snapshot.BoardPower.Value     , 0.001);
            }
            finally
            {
                Directory.Delete(devicePath, true);
            }
        }

        /// <summary>
        /// Verifies that missing and malformed values return empty snapshot.
        /// </summary>
        [TestMethod]
        public void MissingAndMalformedValuesReturnEmptySnapshot()
        {
            // Act
            var devicePath = CreateTemporaryDevicePath();

            // Assert
            try
            {
                var hwmonPath = Path.Combine(devicePath, "hwmon", "hwmon0");

                Directory.CreateDirectory(hwmonPath);

                WriteValue(hwmonPath, "temp1_input"   , "invalid"   );
                WriteValue(hwmonPath, "fan1_input"    , "-1"        );
                WriteValue(hwmonPath, "pwm1"          , "invalid"   );
                WriteValue(hwmonPath, "in0_input"     , "999999"    );
                WriteValue(hwmonPath, "power1_average", "9999999999");

                var snapshot = new LinuxGpuHwmonSensorReader(devicePath).Read(0);

                Assert.IsFalse(snapshot.HasAnyValue);
            }
            finally
            {
                Directory.Delete(devicePath, true);
            }

            Assert.IsFalse(
                new LinuxGpuHwmonSensorReader(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")))
                    .Read(0)
                    .HasAnyValue);
        }

        /// <summary>
        /// Verifies that composite keeps primary values and fills missing values from hwmon.
        /// </summary>
        [TestMethod]
        public void CompositeKeepsPrimaryValuesAndFillsMissingValuesFromHwmon()
        {
            // Act
            var devicePath = CreateTemporaryDevicePath();

            // Assert
            try
            {
                var hwmonPath = Path.Combine(devicePath, "hwmon", "hwmon0");

                Directory.CreateDirectory(hwmonPath);

                WriteValue(hwmonPath, "temp1_label", "edge" );
                WriteValue(hwmonPath, "temp1_input", "65000");
                WriteValue(hwmonPath, "temp3_label", "memory");
                WriteValue(hwmonPath, "temp3_input", "76000");

                var reader = new CompositeGPUSensorReader(
                    new StaticSensorReader(
                        new GPULiveSensorSnapshot
                        {
                            CoreTemperature = 70.0,
                        }),
                    new LinuxGpuHwmonSensorReader(devicePath));
                var snapshot = reader.Read(0);

                Assert.AreEqual(70.0, snapshot.CoreTemperature.Value  , 0.001);
                Assert.AreEqual(76.0, snapshot.MemoryTemperature.Value, 0.001);
            }
            finally
            {
                Directory.Delete(devicePath, true);
            }
        }

        /// <summary>
        /// Verifies that composite backs off reader that repeatedly returns no sensors.
        /// </summary>
        [TestMethod]
        public void CompositeBacksOffReaderThatRepeatedlyReturnsNoSensors()
        {
            // Arrange
            var emptyReader = new CountingEmptySensorReader();
            var activeReader = new StaticSensorReader(
                new GPULiveSensorSnapshot
                {
                    CoreTemperature = 65.0,
                });
            var reader = new CompositeGPUSensorReader(emptyReader, activeReader);

            reader.Read(0);
            reader.Read(0);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.AreEqual(2, emptyReader.ReadCount);
            Assert.AreEqual(65.0, snapshot.CoreTemperature.Value, 0.001);
        }

        /// <summary>
        /// Verifies that controls hwmon fan and restores automatic mode.
        /// </summary>
        [TestMethod]
        public void ControlsHwmonFanAndRestoresAutomaticMode()
        {
            // Act
            var devicePath = CreateTemporaryDevicePath();

            // Assert
            try
            {
                var hwmonPath = Path.Combine(devicePath, "hwmon", "hwmon0");

                Directory.CreateDirectory(hwmonPath);

                WriteValue(hwmonPath, "fan1_input", "1500");
                WriteValue(hwmonPath, "pwm1"      , "128" );
                WriteValue(hwmonPath, "pwm1_min"  , "64"  );
                WriteValue(hwmonPath, "pwm1_max"  , "255" );
                WriteValue(hwmonPath, "pwm1_enable", "2"  );

                var reader   = new LinuxGpuHwmonSensorReader(devicePath);
                var source   = (IGPUFanControlSource)reader;
                var controls = source.GetFanControls("GPU/0", index => "GPU/0/Fan/" + index, true);
                var control  = controls.Single();

                Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

                Assert.IsTrue(source.TrySetManualFanDutyPercent(control, 50));

                Assert.AreEqual("1"  , File.ReadAllText(Path.Combine(hwmonPath, "pwm1_enable")).Trim());
                Assert.AreEqual("160", File.ReadAllText(Path.Combine(hwmonPath, "pwm1")).Trim()       );

                Assert.IsTrue(source.TrySetAutomaticFanControl(control));

                Assert.AreEqual("2", File.ReadAllText(Path.Combine(hwmonPath, "pwm1_enable")).Trim());
            }
            finally
            {
                Directory.Delete(devicePath, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create temporary device path.
        /// </summary>
        /// <returns>A new temporary device path instance.</returns>
        private static string CreateTemporaryDevicePath()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Driver.GPU.Hwmon.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// Verifies that write value.
        /// </summary>
        /// <param name="directory">The directory used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteValue(string directory, string name, string value)
        {
            File.WriteAllText(Path.Combine(directory, name), value + "\n");
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Reads static sensor data from the underlying device or platform.
        /// </summary>
        sealed class StaticSensorReader : IGPUSensorReader
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="StaticSensorReader"/> class.
            /// </summary>
            /// <param name="snapshot">The snapshot used by the operation.</param>
            public StaticSensorReader(GPULiveSensorSnapshot snapshot)
            {
                _snapshot = snapshot;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the snapshot state associated with this instance.
            /// </summary>
            private readonly GPULiveSensorSnapshot _snapshot;

            #endregion

            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                return _snapshot;
            }

            #endregion
        }

        /// <summary>
        /// Reads counting empty sensor data from the underlying device or platform.
        /// </summary>
        sealed class CountingEmptySensorReader : IGPUSensorReader
        {
            #region Properties

            /// <summary>
            /// Gets or sets the read count.
            /// </summary>
            public int ReadCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                ++ReadCount;

                return new GPULiveSensorSnapshot();
            }

            #endregion
        }

        #endregion
    }
}
