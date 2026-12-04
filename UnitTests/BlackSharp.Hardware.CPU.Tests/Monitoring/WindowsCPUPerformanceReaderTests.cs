// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Interop;
using BlackSharp.Hardware.CPU.Monitoring;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.CPU.Tests.Monitoring
{
    /// <summary>
    /// Verifies CPU sample conversion from synthetic Windows performance records.
    /// </summary>
    [TestClass]
    public sealed class WindowsCPUPerformanceReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that only complete records inside the allocated buffer become samples.
        /// </summary>
        [TestMethod]
        public void QueryCopiesOnlyCompleteRecordsWithinBufferCapacity()
        {
            // Arrange
            var size   = Marshal.SizeOf<SystemProcessorPerformanceInformation>();
            var buffer = Marshal.AllocHGlobal(size * 2);

            try
            {
                Marshal.StructureToPtr(new SystemProcessorPerformanceInformation
                {
                    IdleTime       = 100,
                    KernelTime     = 240,
                    UserTime       = 80,
                    DpcTime        = 12,
                    InterruptTime  = 6,
                    InterruptCount = 55,
                }, buffer, false);

                Marshal.StructureToPtr(new SystemProcessorPerformanceInformation
                {
                    IdleTime   = 55,
                    KernelTime = 190,
                    UserTime   = 40,
                }, IntPtr.Add(buffer, size), false);

                // Act
                var partial = CPUPerformanceReader.TryParseWindows(buffer, size * 2, (uint)(size + 4), out var complete);
                var extra   = CPUPerformanceReader.TryParseWindows(buffer, size * 2, uint.MaxValue, out var limited);
                var empty   = CPUPerformanceReader.TryParseWindows(buffer, size * 2, (uint)(size - 1), out var absent);

                // Assert
                Assert.IsTrue(partial);
                Assert.HasCount(1, complete);

                Assert.AreEqual(100L, complete[0].IdleTime);
                Assert.AreEqual(240L, complete[0].KernelTime);
                Assert.AreEqual(80L, complete[0].UserTime);
                Assert.AreEqual(12L, complete[0].DpcTime);
                Assert.AreEqual(6L, complete[0].InterruptTime);
                Assert.AreEqual(55U, complete[0].InterruptCount);

                Assert.IsTrue(extra);
                Assert.HasCount(2, limited);

                Assert.AreEqual(40L, limited[1].UserTime);

                Assert.IsFalse(empty);
                Assert.IsEmpty(absent);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        #endregion
    }
}
