// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using System.Diagnostics;

namespace BlackSharp.Hardware.GPU.Sensors.Intel
{
    /// <summary>
    /// Reads Comet Lake graphics telemetry registers through the driver.
    /// </summary>
    internal sealed class DriverIntelCometLakeGpuAccess : IIntelCometLakeGpuAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes an access object with the supplied driver device.
        /// </summary>
        /// <param name="device">The open driver device used for register reads.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is null.</exception>
        public DriverIntelCometLakeGpuAccess(DriverDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Specifies the CPUID leaf containing the processor signature.
        /// </summary>
        private const uint ProcessorSignatureLeaf = 1;

        /// <summary>
        /// Specifies the EBX portion of the genuine Intel CPUID signature.
        /// </summary>
        private const uint IntelVendorEBX = 0x756E6547;

        /// <summary>
        /// Specifies the EDX portion of the genuine Intel CPUID signature.
        /// </summary>
        private const uint IntelVendorEDX = 0x49656E69;

        /// <summary>
        /// Specifies the ECX portion of the genuine Intel CPUID signature.
        /// </summary>
        private const uint IntelVendorECX = 0x6C65746E;

        /// <summary>
        /// Specifies the Intel Family 6 signature value.
        /// </summary>
        private const uint IntelFamily6 = 6;

        /// <summary>
        /// Specifies the Comet Lake H and S model.
        /// </summary>
        private const uint CometLakeModel = 0xA5;

        /// <summary>
        /// Specifies the Comet Lake U model.
        /// </summary>
        private const uint CometLakeLowPowerModel = 0xA6;

        /// <summary>
        /// Specifies the primary MCHBAR field in PCI configuration space.
        /// </summary>
        private const byte MchbarConfigurationRegister = 0x48;

        /// <summary>
        /// Identifies the first logical processor in group zero.
        /// </summary>
        private static readonly CPULogicalProcessorTarget s_target = new(0, 0);

        /// <summary>
        /// Holds the driver device used to access processor registers.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool IsCometLake()
        {
            if (!_device.TryExecuteCPUID(s_target, 0, 0, out var vendor, out _)
             || vendor.Eax < ProcessorSignatureLeaf
             || vendor.Ebx != IntelVendorEBX
             || vendor.Edx != IntelVendorEDX
             || vendor.Ecx != IntelVendorECX
             || !_device.TryExecuteCPUID(s_target, ProcessorSignatureLeaf, 0, out var version, out _))
            {
                return false;
            }

            var family = (version.Eax >> 8) & 0xF;
            var model  = ((version.Eax >> 12) & 0xF0) | ((version.Eax >> 4) & 0xF);

            return family == IntelFamily6 && (model == CometLakeModel || model == CometLakeLowPowerModel);
        }

        /// <inheritdoc/>
        public bool TryReadMCHBAR(uint offset, byte width, out ulong value)
        {
            var packet = CPUIntelMchbarReadPacket.Create(0, 0, 0, 0, MchbarConfigurationRegister, width, offset);

            return _device.TryReadIntelMCHBAR(packet, out value, out _);
        }

        /// <inheritdoc/>
        public bool TryReadMSR(uint register, out ulong value)
        {
            return _device.TryReadMSR(s_target, register, out value, out _);
        }

        /// <inheritdoc/>
        public double GetTimestampSeconds()
        {
            return (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        }

        #endregion
    }
}
