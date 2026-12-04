// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enumeration;

namespace BlackSharp.Hardware.Display.Tests.Enumeration
{
    /// <summary>
    /// Verifies the validation of read-only DDC/CI VCP replies.
    /// </summary>
    [TestClass]
    public sealed class LinuxDdcCiVcpReaderTests
    {
        #region Public

        /// <summary>
        /// Accepts a matching, checksummed VCP brightness reply.
        /// </summary>
        [TestMethod]
        public void TryParseReplyAcceptsValidBrightness()
        {
            // Arrange: the monitor reports current brightness 67 and maximum 100.
            var reply = new byte[] { 0x6E, 0x88, 0x02, 0x00, 0x10, 0x00, 0x00, 0x64, 0x00, 0x43, 0x83 };

            // Act
            var success = LinuxDdcCiVcpReader.TryParseReply(reply, 0x10, out var current, out var maximum);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(67u, current);
            Assert.AreEqual(100u, maximum);
        }

        /// <summary>
        /// Rejects replies for another feature or with a damaged checksum.
        /// </summary>
        [TestMethod]
        public void TryParseReplyRejectsMismatchedOrDamagedReplies()
        {
            // Arrange
            var reply = new byte[] { 0x6E, 0x88, 0x02, 0x00, 0x10, 0x00, 0x00, 0x64, 0x00, 0x43, 0x83 };

            // Act and assert
            Assert.IsFalse(LinuxDdcCiVcpReader.TryParseReply(reply, 0xD6, out _, out _));

            reply[9] ^= 1;

            Assert.IsFalse(LinuxDdcCiVcpReader.TryParseReply(reply, 0x10, out _, out _));
        }

        #endregion
    }
}
