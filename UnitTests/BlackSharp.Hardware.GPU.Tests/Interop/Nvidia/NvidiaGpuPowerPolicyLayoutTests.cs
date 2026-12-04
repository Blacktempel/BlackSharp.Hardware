// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;

namespace BlackSharp.Hardware.GPU.Tests.Interop.Nvidia
{
    /// <summary>
    /// Verifies the versioned NVIDIA power-policy request layout.
    /// </summary>
    [TestClass]
    public sealed class NvidiaGpuPowerPolicyLayoutTests
    {
        #region Public

        /// <summary>
        /// Verifies that both native layouts preserve the expected version, mask and record values.
        /// </summary>
        [TestMethod]
        public void RequestsKeepVersionMaskAndDomainOffsets()
        {
            // Arrange
            uint[] versions = { 0x000F4BF4, 0x002BA030 };

            int[] infoBases = { 1088, 1200 };
            int[] measurementBases = { 4536, 4664 };

            // Act and assert
            for (int mode = 0; mode < NvidiaGpuPowerPolicyLayout.ModeCount; ++mode)
            {
                var info = NvidiaGpuPowerPolicyLayout.CreateInfoRequest(mode);

                Assert.AreEqual(versions[mode], BitConverter.ToUInt32(info, 0));

                Assert.IsTrue(NvidiaGpuPowerPolicyLayout.IsDomainSupported(info, 14));
                Assert.IsTrue(NvidiaGpuPowerPolicyLayout.IsDomainSupported(info, 255));

                BitConverter.GetBytes(450000).CopyTo(info, infoBases[mode] + 10604 * 14 + NvidiaGpuPowerPolicyLayout.InfoLimitOffset);

                Assert.AreEqual(450000, NvidiaGpuPowerPolicyLayout.ReadInfoField(
                    info, mode, 14, NvidiaGpuPowerPolicyLayout.InfoLimitOffset));

                var mask = NvidiaGpuPowerPolicyLayout.CreateDomainMask();

                NvidiaGpuPowerPolicyLayout.SelectDomain(mask, 14);

                var measurements = NvidiaGpuPowerPolicyLayout.CreateMeasurementBuffer(mode, 14);

                for (int i = 0; i < measurements.Length; ++i)
                {
                    measurements[i] = 0xAA;
                }

                NvidiaGpuPowerPolicyLayout.WriteMeasurementRequest(measurements, mode, mask);

                Assert.AreEqual((byte)(1 << 6), measurements[4 + 1]);
                Assert.AreEqual((byte)0, measurements[measurements.Length - 1]);

                BitConverter.GetBytes(12500).CopyTo(measurements, measurementBases[mode] + 14184 * 14 + NvidiaGpuPowerPolicyLayout.MeasurementValueOffset);

                Assert.AreEqual(12500, NvidiaGpuPowerPolicyLayout.ReadMeasurementField(
                    measurements, mode, 14, NvidiaGpuPowerPolicyLayout.MeasurementValueOffset));
            }
        }

        /// <summary>
        /// Verifies that absent and uncapped policy limits are not exposed as sensors.
        /// </summary>
        [TestMethod]
        public void SupportedLimitRequiresFinitePositiveValue()
        {
            // Act and assert
            Assert.IsFalse(NvidiaGpuPowerPolicyLayout.IsSupportedLimit(0));
            Assert.IsTrue(NvidiaGpuPowerPolicyLayout.IsSupportedLimit(450000));
            Assert.IsFalse(NvidiaGpuPowerPolicyLayout.IsSupportedLimit(NvidiaGpuPowerPolicyLayout.UncappedLimit));
        }

        #endregion
    }
}
