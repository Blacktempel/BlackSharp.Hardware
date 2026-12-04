// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;

namespace BlackSharp.Hardware.GPU.Tests.Sensors
{
    /// <summary>
    /// Verifies composition, retry backoff, fan-control merging, and cleanup.
    /// </summary>
    [TestClass]
    public sealed class CompositeGPUSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that the composite prefers earlier readings and fills gaps from later readers.
        /// It retries a failing reader less often and calls its recovery hook on rediscovery.
        /// </summary>
        [TestMethod]
        public void ReaderCombinesSnapshotsAndIsolatesFailures()
        {
            // Arrange
            var throwing = new ScriptedReader { ThrowOnRead = true };
            var empty    = new ScriptedReader { ReturnNull = true };
            var primary  = new ScriptedReader { Snapshot = new GPULiveSensorSnapshot { CoreTemperature = 60, CoreClock = 1800 } };
            var fallback = new ScriptedReader { Snapshot = new GPULiveSensorSnapshot { CoreTemperature = 99, MemoryTemperature = 72 } };

            using var reader = new CompositeGPUSensorReader(null, throwing, empty, primary, fallback);

            // Act and assert
            var snapshot = reader.Read(2);

            Assert.AreEqual(60.0  , snapshot.CoreTemperature  );
            Assert.AreEqual(72.0  , snapshot.MemoryTemperature);
            Assert.AreEqual(1800.0, snapshot.CoreClock        );

            reader.Read(2);
            reader.Read(2);

            Assert.IsTrue(throwing.ReadCount < primary.ReadCount);

            reader.PrepareForRediscovery();
            reader.Read(2);

            Assert.IsTrue(throwing.RecoveryCount > 0);
        }

        /// <summary>
        /// Verifies fan-control de-duplication, write delegation, failure isolation, and disposal.
        /// </summary>
        [TestMethod]
        public void ReaderCombinesFanControlsAndDelegatesWrites()
        {
            // Arrange
            var restricted = CreateControl("fan/shared", true);
            var writable   = CreateControl("fan/shared", false);
            var unique     = CreateControl("fan/unique", false);
            var empty      = new ScriptedReader { Controls = Array.Empty<GPUFanControlChannel>() };
            var throwing   = new ScriptedReader { ThrowOnControls = true };
            var first      = new ScriptedReader { Controls = new GPUFanControlChannel[] { restricted, null } };
            var second     = new ScriptedReader { Controls = new[] { writable, unique }, AcceptWrites = true };
            var reader     = new CompositeGPUSensorReader(empty, throwing, first, second);

            // Act and assert
            var controls = reader.GetFanControls("gpu", index => "fan/" + index, true);

            Assert.HasCount(2, controls);

            Assert.IsTrue(controls.Single(control => control.ID == "fan/shared").CanWrite);
            Assert.IsTrue(reader.TrySetManualFanDutyPercent(writable, 42));
            Assert.IsTrue(reader.TrySetAutomaticFanControl(writable));

            reader.GetFanControls("gpu", index => "fan/" + index, true);
            reader.GetFanControls("gpu", index => "fan/" + index, true);
            reader.PrepareForRediscovery();

            Assert.IsTrue(first.RecoveryCount > 0);

            reader.Dispose();
            reader.Dispose();

            Assert.IsTrue(second.Disposed);

            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.IsEmpty(reader.GetFanControls("gpu", _ => string.Empty, true));

            Assert.IsFalse(reader.TrySetManualFanDutyPercent(writable, 50));
            Assert.IsFalse(reader.TrySetAutomaticFanControl(writable));

            reader.PrepareForRediscovery();
        }

        #endregion

        #region Private

        private static GPUFanControlChannel CreateControl(string ID, bool restricted)
        {
            return new GPUFanControlChannel(
                "test",
                0,
                0,
                ID,
                "Fan",
                "sensor/fan",
                true,
                true,
                restricted,
                "Test control");
        }

        #endregion

        #region Nested Types

        sealed class ScriptedReader :
            IGPUSensorReader,
            IGPUFanControlSource,
            IGPUVendorApiRecovery,
            IDisposable
        {
            #region Properties

            public bool AcceptWrites { get; set; }

            public IReadOnlyList<GPUFanControlChannel> Controls { get; set; }

            public bool Disposed { get; private set; }

            public int ReadCount { get; private set; }

            public int RecoveryCount { get; private set; }

            public bool ReturnNull { get; set; }

            public GPULiveSensorSnapshot Snapshot { get; set; } = new();

            public bool ThrowOnControls { get; set; }

            public bool ThrowOnRead { get; set; }

            #endregion

            #region Public

            public void Dispose()
            {
                Disposed = true;
            }

            public IReadOnlyList<GPUFanControlChannel> GetFanControls(string hardwareID, Func<int, string> getFanSensorID, bool enableWrites)
            {
                if (ThrowOnControls)
                {
                    throw new InvalidOperationException();
                }

                return Controls;
            }

            public void PrepareForRediscovery()
            {
                ++RecoveryCount;
            }

            public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
            {
                ++ReadCount;

                if (ThrowOnRead)
                {
                    throw new InvalidOperationException();
                }

                return ReturnNull ? null : Snapshot;
            }

            public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
            {
                return AcceptWrites;
            }

            public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
            {
                return AcceptWrites;
            }

            #endregion
        }

        #endregion
    }
}
