// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Detection;
using System.Text;
using AdvApi32 = BlackSharp.Core.Interop.Windows.Native.AdvApi32;

namespace BlackSharp.Hardware.GPU.Tests.Detection
{
    /// <summary>
    /// Verifies decoding of SetupAPI and registry values used during GPU discovery.
    /// </summary>
    [TestClass]
    public sealed class WindowsGPUDeviceEnumeratorTests
    {
        #region Public

        /// <summary>
        /// Verifies Unicode, inferred Unicode, ASCII, odd-length, and empty strings.
        /// </summary>
        [TestMethod]
        public void RegistryStringDecoderHandlesSupportedEncodings()
        {
            // Arrange
            var unicode         = Encoding.Unicode.GetBytes("Intel GPU\0");
            var inferredUnicode = Encoding.Unicode.GetBytes("NVIDIA GPU");
            var ascii           = Encoding.ASCII.GetBytes("AMD GPU\0");

            // Act and assert
            Assert.AreEqual("Intel GPU" , WindowsGPUDeviceEnumerator.DecodeRegistryString(unicode, AdvApi32.RegSz)                 );
            Assert.AreEqual("NVIDIA GPU", WindowsGPUDeviceEnumerator.DecodeRegistryString(inferredUnicode, AdvApi32.RegBinary)     );
            Assert.AreEqual("AMD GPU"   , WindowsGPUDeviceEnumerator.DecodeRegistryString(ascii, AdvApi32.RegBinary)               );
            Assert.AreEqual("A"         , WindowsGPUDeviceEnumerator.DecodeRegistryString(new byte[] { 65, 0, 66 }, AdvApi32.RegSz));
            Assert.AreEqual(string.Empty, WindowsGPUDeviceEnumerator.DecodeRegistryString(null, AdvApi32.RegSz)                    );
            Assert.AreEqual(string.Empty, WindowsGPUDeviceEnumerator.DecodeRegistryString(Array.Empty<byte>(), AdvApi32.RegSz)     );
            Assert.AreEqual(string.Empty, WindowsGPUDeviceEnumerator.DecodeRegistryString(new byte[4], AdvApi32.RegSz)             );
        }

        /// <summary>
        /// Verifies single-string and multi-string list decoding.
        /// </summary>
        [TestMethod]
        public void StringListDecoderHandlesRegistryShapes()
        {
            // Arrange
            var multi = Encoding.Unicode.GetBytes("PCI\\VEN_8086\0PCI\\CC_0300\0\0");

            // Act and assert
            CollectionAssert.AreEqual(
                new[] { "PCI\\VEN_8086", "PCI\\CC_0300" },
                WindowsGPUDeviceEnumerator.DecodeStringList(multi, AdvApi32.RegMultiSz).ToArray());
            CollectionAssert.AreEqual(
                new[] { "PCI\\VEN_1002" },
                WindowsGPUDeviceEnumerator.DecodeStringList(
                    Encoding.Unicode.GetBytes("PCI\\VEN_1002\0"),
                    AdvApi32.RegSz).ToArray());

            Assert.IsEmpty(WindowsGPUDeviceEnumerator.DecodeStringList(Array.Empty<byte>(), AdvApi32.RegMultiSz));
            Assert.IsEmpty(WindowsGPUDeviceEnumerator.DecodeStringList(Array.Empty<byte>(), AdvApi32.RegSz));

            Assert.AreEqual(string.Empty, WindowsGPUDeviceEnumerator.DecodeRegistryMultiString(null)       );
            Assert.AreEqual(string.Empty, WindowsGPUDeviceEnumerator.DecodeRegistryMultiString(new byte[4]));
        }

        /// <summary>
        /// Verifies integer decoding and Unicode-shape detection.
        /// </summary>
        [TestMethod]
        public void NumericAndUnicodeDecodersRejectInvalidShapes()
        {
            // Arrange
            var qword = BitConverter.GetBytes(0x0102030405060708UL);
            var dword = BitConverter.GetBytes(0xAABBCCDDU);

            // Act and assert
            Assert.AreEqual(0x0102030405060708UL, WindowsGPUDeviceEnumerator.DecodeUInt64(qword, AdvApi32.RegQword) );
            Assert.AreEqual(0xAABBCCDDUL        , WindowsGPUDeviceEnumerator.DecodeUInt64(dword, AdvApi32.RegDword) );
            Assert.AreEqual(0xAABBCCDDUL        , WindowsGPUDeviceEnumerator.DecodeUInt64(dword, AdvApi32.RegBinary));

            Assert.IsNull(WindowsGPUDeviceEnumerator.DecodeUInt64(null, AdvApi32.RegQword));
            Assert.IsNull(WindowsGPUDeviceEnumerator.DecodeUInt64(new byte[2], AdvApi32.RegDword));
            Assert.IsNull(WindowsGPUDeviceEnumerator.DecodeUInt64(dword, AdvApi32.RegSz));

            Assert.IsTrue(WindowsGPUDeviceEnumerator.LooksLikeUnicodeString(Encoding.Unicode.GetBytes("GPU"), 6));

            Assert.IsFalse(WindowsGPUDeviceEnumerator.LooksLikeUnicodeString(new byte[] { 65, 66, 67, 68 }, 4));
            Assert.IsFalse(WindowsGPUDeviceEnumerator.LooksLikeUnicodeString(new byte[3], 3));
        }

        #endregion
    }
}
