// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Tests.Interop.Nvidia
{
    /// <summary>
    /// Verifies the behavior of NVIDIA GPU interop layout.
    /// </summary>
    [TestClass]
    public sealed class NvidiaGpuInteropLayoutTests
    {
        #region Public

        /// <summary>
        /// Verifies the NVML field-value structure matches the native C layout.
        /// </summary>
        [TestMethod]
        public void ManagementLibraryFieldValueUsesNativeLayout()
        {
            // Act and assert
            Assert.AreEqual(40, Marshal.SizeOf<NvidiaManagementLibraryFieldValue>());
            Assert.AreEqual(32, Marshal.OffsetOf<NvidiaManagementLibraryFieldValue>(nameof(NvidiaManagementLibraryFieldValue.Value)).ToInt32());
        }

        /// <summary>
        /// Verifies that architecture and I2C structures use expected native layouts.
        /// </summary>
        [TestMethod]
        public void ArchitectureAndI2CStructuresUseExpectedNativeLayouts()
        {
            // Act and assert
            Assert.AreEqual(16                        , Marshal.SizeOf<NvidiaGpuArchitectureInfo>());
            Assert.AreEqual(IntPtr.Size == 8 ? 64 : 44, Marshal.SizeOf<NvidiaGpuI2CInfo>()         );
            Assert.AreEqual(
                IntPtr.Size == 8 ? 48 : 32,
                Marshal.OffsetOf<NvidiaGpuI2CInfo>(nameof(NvidiaGpuI2CInfo.SpeedKHz)).ToInt32());
        }

        /// <summary>
        /// Verifies that I2C routes select expected display and port modes.
        /// </summary>
        [TestMethod]
        public void I2CRoutesSelectExpectedDisplayAndPortModes()
        {
            // Act and assert
            for (byte route = 0; route <= 4; route++)
            {
                var info = NvidiaGpuNativeMethods.CreateI2CInfo(route, 0x2B, IntPtr.Zero, IntPtr.Zero);

                Assert.AreEqual((byte)0x56                    , info.DeviceAddress);
                Assert.AreEqual(route <= 2 ? 1u << route : 0u , info.DisplayMask  );
                Assert.AreEqual(route <= 2 ? (byte)1 : (byte)0, info.IsDdcPort    );

                if (route == 4)
                {
                    Assert.AreEqual((uint)(Marshal.SizeOf<NvidiaGpuI2CInfo>() | 3 << 16), info.Version    );
                    Assert.AreEqual(0xFFFFu                                             , info.Speed      );
                    Assert.AreEqual((byte)1                                             , info.PortID     );
                    Assert.AreEqual(1u                                                  , info.IsPortIDSet);
                }
                else
                {
                    var versionOneSize = Marshal
                        .OffsetOf<NvidiaGpuI2CInfo>(nameof(NvidiaGpuI2CInfo.SpeedKHz))
                        .ToInt32();

                    Assert.AreEqual((uint)(versionOneSize | 1 << 16), info.Version    );
                    Assert.AreEqual(40u                             , info.Speed      );
                    Assert.AreEqual(0u                              , info.IsPortIDSet);
                }
            }
        }

        /// <summary>
        /// Verifies that clock counter measurement uses expected native layout and defaults.
        /// </summary>
        [TestMethod]
        public void ClockCounterMeasurementUsesExpectedNativeLayoutAndDefaults()
        {
            // Act
            var measurement = NvidiaClockCounterMeasurement.Create(4);

            // Assert
            Assert.AreEqual(0x178      , Marshal.SizeOf<NvidiaClockCounterMeasurement>()                                                           );
            Assert.AreEqual(0          , Marshal.OffsetOf<NvidiaClockCounterMeasurement>(nameof(NvidiaClockCounterMeasurement.Version  )).ToInt32());
            Assert.AreEqual(4          , Marshal.OffsetOf<NvidiaClockCounterMeasurement>(nameof(NvidiaClockCounterMeasurement.Domain   )).ToInt32());
            Assert.AreEqual(0x0B       , Marshal.OffsetOf<NvidiaClockCounterMeasurement>(nameof(NvidiaClockCounterMeasurement.Enabled  )).ToInt32());
            Assert.AreEqual(0x10       , Marshal.OffsetOf<NvidiaClockCounterMeasurement>(nameof(NvidiaClockCounterMeasurement.Source   )).ToInt32());
            Assert.AreEqual(0x14       , Marshal.OffsetOf<NvidiaClockCounterMeasurement>(nameof(NvidiaClockCounterMeasurement.Frequency)).ToInt32());
            Assert.AreEqual(0x00030178u, measurement.Version                                                                                       );
            Assert.AreEqual(4u         , measurement.Domain                                                                                        );
            Assert.AreEqual((byte)1    , measurement.Enabled                                                                                       );
            Assert.AreEqual((byte)0xFF , measurement.Source                                                                                        );
        }

        #endregion
    }
}
