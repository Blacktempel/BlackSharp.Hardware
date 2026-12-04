// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;

namespace BlackSharp.Hardware.GPU.Tests.Sensors
{
    /// <summary>
    /// Verifies the behavior of GPU value decoder.
    /// </summary>
    [TestClass]
    public sealed class GPUValueDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that format memory size uses MB and GB units.
        /// </summary>
        [TestMethod]
        public void FormatMemorySize_UsesMBAndGBUnits()
        {
            // Act and assert
            Assert.AreEqual("512 MB", GPUValueDecoder.FormatMemorySize(512_000_000ul)  );
            Assert.AreEqual("1.5 GB", GPUValueDecoder.FormatMemorySize(1_500_000_000ul));
        }

        /// <summary>
        /// Verifies that vendor mapping recognizes supported GPU vendors.
        /// </summary>
        [TestMethod]
        public void VendorMappingRecognizesSupportedGpuVendors()
        {
            // Act and assert
            Assert.AreEqual(GPUVendor.NVIDIA , GPUValueDecoder.GetVendor(0x10DE)    );
            Assert.AreEqual(GPUVendor.AMD    , GPUValueDecoder.GetVendor(0x1002)    );
            Assert.AreEqual(GPUVendor.AMD    , GPUValueDecoder.GetVendor(0x1022)    );
            Assert.AreEqual(GPUVendor.Intel  , GPUValueDecoder.GetVendor(0x8086)    );
            Assert.AreEqual(GPUVendor.Unknown, GPUValueDecoder.GetVendor(0x1234)    );
            Assert.AreEqual("NVIDIA"         , GPUValueDecoder.GetVendorName(0x10DE));
            Assert.AreEqual("Unknown"        , GPUValueDecoder.GetVendorName(0x1234));
        }

        #endregion
    }
}
