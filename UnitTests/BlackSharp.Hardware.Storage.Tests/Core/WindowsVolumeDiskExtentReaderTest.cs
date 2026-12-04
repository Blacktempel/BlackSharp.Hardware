// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Verifies volume extent response validation with synthetic IOCTL data only.
    /// </summary>
    [TestClass]
    public sealed class WindowsVolumeDiskExtentReaderTest
    {
        #region Public

        /// <summary>
        /// Rejects a response that declares more extents than its returned bytes contain.
        /// </summary>
        [TestMethod]
        public void RejectsTruncatedExtentTable()
        {
            // Arrange
            const uint declaredExtentCount = 2;

            // Act
            bool success = WindowsVolumeDiskExtentReader.TryReadResponse(buffer =>
            {
                BitConverter.GetBytes(declaredExtentCount).CopyTo(buffer, 0);

                return new WindowsVolumeDiskExtentReader.IoctlResponse(true, 32);
            }, out var extents);

            // Assert
            Assert.IsFalse(success);
            Assert.IsNull(extents);
        }

        #endregion
    }
}
