// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Structures;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.CPU.Tests.Interop
{
    /// <summary>
    /// Verifies the behavior of CPU interop layout.
    /// </summary>
    [TestClass]
    public sealed class CPUInteropLayoutTests
    {
        #region Public

        /// <summary>
        /// Verifies that managed packet sizes match native contract.
        /// </summary>
        [TestMethod]
        public void ManagedPacketSizesMatchNativeContract()
        {
            // Act and assert
            AssertSize<CPULogicalProcessorTarget>(4);
            AssertSize<CPUCpuidPacket>(36);
            AssertSize<CPUMsrPacket>(28);
            AssertSize<CPUClockMeasurementPacket>(76);
            AssertSize<CPUIntelOcMailboxPacket>(28);
            AssertSize<CPUIntelBiosMailboxPacket>(28);
            AssertSize<CPUIntelSidebandPacket>(28);
            AssertSize<CPUAmdSmnPacket>(24);
            AssertSize<CPUAmdSmuPacket>(68);
            AssertSize<CPUAmdPmtReadPacket>(104);
            AssertSize<CPUAmdPmtConfigurationPacket>(52);
            AssertSize<CPUAmdFchPacket>(16);
            AssertSize<CPUAmdPciConfigPacket>(20);
            AssertSize<CPUPcctReadPacket>(24);
            AssertSize<CPUTpmiPlrPacket>(36);
            AssertSize<CPUIntelMchbarMailboxPacket>(32);
            AssertSize<CPUIntelMchbarReadPacket>(32);
            AssertSize<CPUIntelPciMailboxPacket>(40);
            AssertSize<CPUIntelDmrMailboxPacket>(32);
        }

        /// <summary>
        /// Verifies that AMD PMT packet offsets match native contract.
        /// </summary>
        [TestMethod]
        public void AmdPmtPacketOffsetsMatchNativeContract()
        {
            // Act and assert
            AssertOffset<CPUAmdPmtReadPacket>(nameof(CPUAmdPmtReadPacket.TableLength    ), 76 );
            AssertOffset<CPUAmdPmtReadPacket>(nameof(CPUAmdPmtReadPacket.PhysicalAddress), 88 );
            AssertOffset<CPUAmdPmtReadPacket>(nameof(CPUAmdPmtReadPacket.BytesReturned  ), 100);
            AssertOffset<CPUAmdPmtConfigurationPacket>(nameof(CPUAmdPmtConfigurationPacket.VendorID         ), 12);
            AssertOffset<CPUAmdPmtConfigurationPacket>(nameof(CPUAmdPmtConfigurationPacket.Bus              ), 16);
            AssertOffset<CPUAmdPmtConfigurationPacket>(nameof(CPUAmdPmtConfigurationPacket.MessageRegister  ), 20);
            AssertOffset<CPUAmdPmtConfigurationPacket>(nameof(CPUAmdPmtConfigurationPacket.ArgumentRegisters), 28);
            AssertOffset<CPUAmdPciConfigPacket>(nameof(CPUAmdPciConfigPacket.Value), 16);
            AssertOffset<CPUIntelMchbarReadPacket>(nameof(CPUIntelMchbarReadPacket.RegisterOffset), 20);
            AssertOffset<CPUIntelMchbarReadPacket>(nameof(CPUIntelMchbarReadPacket.Value         ), 24);
        }

        /// <summary>
        /// Verifies that packet factories populate version size and inline arrays.
        /// </summary>
        [TestMethod]
        public void PacketFactoriesPopulateVersionSizeAndInlineArrays()
        {
            // Act
            var configuration = CPUAmdPmtConfigurationPacket.Create(3);

            // Assert
            Assert.AreEqual((uint)Marshal.SizeOf<CPUAmdPmtConfigurationPacket>(), configuration.Size           );
            Assert.AreEqual(InteropConstants.CPU_ACCESS_VERSION                 , configuration.Version        );
            Assert.AreEqual((uint)3                                             , configuration.HostBridgeIndex);

            Assert.IsNotNull(configuration.ArgumentRegisters);

            Assert.AreEqual(6, configuration.ArgumentRegisters.Length);

            var pmt = CPUAmdPmtReadPacket.Create(1, 2, 3, 4, 5, new uint[] { 6, 7, 8, 9, 10, 11, 12 }, 13, 14, 15, 16, 17, 18, 19, 20);

            Assert.AreEqual((uint)Marshal.SizeOf<CPUAmdPmtReadPacket>(), pmt.Size   );
            Assert.AreEqual(InteropConstants.CPU_ACCESS_VERSION        , pmt.Version);
            CollectionAssert.AreEqual(new uint[] { 6, 7, 8, 9, 10, 11 }, pmt.ArgumentRegisters);

            var smu = CPUAmdSmuPacket.Create(1, 2, 3, 4, 5, new uint[] { 6, 7, 8, 9, 10, 11, 12 }, 6, 1000);

            Assert.AreEqual((uint)6, smu.ArgumentCount);
            CollectionAssert.AreEqual(new uint[] { 6, 7, 8, 9, 10, 11 }, smu.Arguments);

            var mchbar = CPUIntelMchbarReadPacket.Create(1, 2, 3, 4, 5, 8, 0x5918);

            Assert.AreEqual((uint)Marshal.SizeOf<CPUIntelMchbarReadPacket>(), mchbar.Size          );
            Assert.AreEqual(InteropConstants.CPU_ACCESS_VERSION             , mchbar.Version       );
            Assert.AreEqual((ushort)1                                       , mchbar.Segment       );
            Assert.AreEqual((byte)5                                         , mchbar.BarRegister   );
            Assert.AreEqual((byte)8                                         , mchbar.Width         );
            Assert.AreEqual((uint)0x5918                                    , mchbar.RegisterOffset);
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts size.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertSize<T>(int expected)
        {
            Assert.AreEqual(expected, Marshal.SizeOf<T>(), typeof(T).Name);
        }

        /// <summary>
        /// Asserts offset.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="fieldName">The field name used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertOffset<T>(string fieldName, int expected)
        {
            Assert.AreEqual(expected, Marshal.OffsetOf<T>(fieldName).ToInt32(), $"{typeof(T).Name}.{fieldName}");
        }

        #endregion
    }
}
