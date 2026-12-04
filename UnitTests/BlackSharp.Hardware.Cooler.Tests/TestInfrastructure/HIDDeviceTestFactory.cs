// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;
using System.Reflection;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Creates synthetic HID descriptors for protocol tests.
    /// </summary>
    internal static class HIDDeviceTestFactory
    {
        #region Internal

        /// <summary>
        /// Creates a complete HID descriptor through the non-public constructor of the external HID package.
        /// </summary>
        /// <param name="path">The deterministic device path.</param>
        /// <param name="vendorID">The USB vendor identifier.</param>
        /// <param name="productID">The USB product identifier.</param>
        /// <param name="inputReportLength">The input-report length.</param>
        /// <param name="outputReportLength">The output-report length.</param>
        /// <returns>The created HID descriptor.</returns>
        internal static HIDDevice Create(
            string path,
            int vendorID,
            int productID,
            int inputReportLength = 1025,
            int outputReportLength = 1025)
        {
            return (HIDDevice)Activator.CreateInstance(
                typeof(HIDDevice),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[]
                {
                    path,
                    path,
                    vendorID,
                    productID,
                    0,
                    (int?)0,
                    "Manufacturer",
                    "Product",
                    "Serial",
                    inputReportLength,
                    outputReportLength,
                    1025,
                    false,
                },
                null);
        }

        #endregion
    }
}
