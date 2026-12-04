// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Nvidia
{
    /// <summary>
    /// Verifies the descriptions used to distinguish electrical measurements on NVIDIA power rails.
    /// </summary>
    [TestClass]
    public sealed class NvidiaGpuPowerRailSensorNameTests
    {
        #region Public

        /// <summary>
        /// Verifies that each known rail displays its regulator, input, or output identity.
        /// </summary>
        /// <param name="railID">The native rail identifier.</param>
        /// <param name="expectedName">The neutral name of the power measurement.</param>
        [TestMethod]
        [DataRow((int)NvidiaGpuPowerRail.CoreOutput            , "GPU Core (NVVDD) Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryOutput          , "GPU Memory (FBVDD) Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryQOutput         , "GPU Memory (FBVDDQ) Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryAlternateQOutput, "GPU Memory (FBVDD_Q) Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.PexVddOutput          , "GPU PEXVDD Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.A3V3Output            , "GPU A3V3 Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.V3V3NvOutput          , "GPU 3V3NV Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.TotalGpuOutput        , "GPU Total Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryQGpuOutput      , "GPU FBVDDQ_GPU Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryQMemOutput      , "GPU FBVDDQ_MEM Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.SramOutput            , "GPU SRAM Output Power")]
        [DataRow((int)NvidiaGpuPowerRail.Msvdd                 , "GPU MSVDD Power")]
        [DataRow((int)NvidiaGpuPowerRail.Connector12VHPWRInput , "GPU 12VHPWR Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Pcie12V1Input         , "GPU PEX12V1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Board2Input           , "GPU Board 2 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.HighVoltage0Input     , "GPU High Voltage 0 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.HighVoltage1Input     , "GPU High Voltage 1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Core1Input            , "GPU Core (NVVDD1) Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Core2Input            , "GPU Core (NVVDD2) Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External8Pin2Input    , "GPU 8-pin #3 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External8Pin3Input    , "GPU 8-pin #4 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External8Pin4Input    , "GPU 8-pin #5 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External8Pin5Input    , "GPU 8-pin #6 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Misc0Input            , "GPU Miscellaneous 0 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Misc1Input            , "GPU Miscellaneous 1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Misc2Input            , "GPU Miscellaneous 2 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Misc3Input            , "GPU Miscellaneous 3 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.UsbC0Input            , "GPU USB-C 1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.UsbC1Input            , "GPU USB-C 2 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Fan0Input             , "GPU Fan #1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Fan1Input             , "GPU Fan #2 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.SramInput             , "GPU SRAM Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.PPSourceInput         , "GPU PP Source Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.PP3V3Input            , "GPU 3.3 V PP Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Main3V3Input          , "GPU 3.3 V MAIN Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.AlwaysOn3V3Input      , "GPU 3.3 V AON Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.BoardInput            , "GPU Board 1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.CoreInput             , "GPU Core (NVVDD) Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryInput           , "GPU Memory (FBVDD) Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryQInput          , "GPU Memory (FBVDDQ) Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.MemoryAlternateQInput , "GPU Memory (FBVDD_Q) Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External8Pin0Input    , "GPU 8-pin #1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External8Pin1Input    , "GPU 8-pin #2 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External6Pin0Input    , "GPU 6-pin #1 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.External6Pin1Input    , "GPU 6-pin #2 Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Pcie3V3Input          , "GPU PCIe 3.3 V Input Power")]
        [DataRow((int)NvidiaGpuPowerRail.Pcie12VInput          , "GPU PCIe 12 V Input Power")]
        public void GetName_DistinguishesKnownPowerRails(int railID, string expectedName)
        {
            // Arrange
            var previousCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

            try
            {
                // Act
                var name = NvidiaGpuPowerRailSensorName.GetName(railID, 0, false, false, false, SensorType.Power);

                // Assert
                Assert.AreEqual(expectedName, name.Text);
            }
            finally
            {
                CultureInfo.CurrentUICulture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies that an estimated rail sum retains its channel and quantity qualifiers.
        /// </summary>
        [TestMethod]
        public void GetName_PreservesSumAndEstimationQualifiers()
        {
            // Arrange
            var previousCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

            try
            {
                // Act
                var name = NvidiaGpuPowerRailSensorName.GetName((int)NvidiaGpuPowerRail.BoardInput, 6, true, true, true, SensorType.Current);

                // Assert
                Assert.AreEqual("GPU Board 1 Input Current (channel 6) (sum) (est.)", name.Text);
            }
            finally
            {
                CultureInfo.CurrentUICulture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies that non-electrical sensor types cannot be used for an electrical rail name.
        /// </summary>
        [TestMethod]
        public void GetName_RejectsUnsupportedQuantity()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                NvidiaGpuPowerRailSensorName.GetName((int)NvidiaGpuPowerRail.BoardInput, 0, false, false, false, SensorType.Temperature));
        }

        #endregion
    }
}
