// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Decoding;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Chipset.Detection;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads memory controller data from the underlying device or platform.
    /// </summary>
    internal sealed class MemoryControllerReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a reader over the built-in BlackSharp driver adapter.
        /// </summary>
        /// <param name="device">The already opened driver device.</param>
        public MemoryControllerReader(DriverDevice device)
            : this(new DriverMemoryControllerAccess(device))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryControllerReader"/> class.
        /// </summary>
        /// <param name="access">The memory-controller access implementation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public MemoryControllerReader(IMemoryControllerAccess access)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed Intel vendor ebx value used by this component.
        /// </summary>
        const ulong  IntelVendorEbx                                = 0x756E6547;

        /// <summary>
        /// Defines the fixed Intel vendor edx value used by this component.
        /// </summary>
        const ulong  IntelVendorEdx                                = 0x49656E69;

        /// <summary>
        /// Defines the fixed Intel vendor ecx value used by this component.
        /// </summary>
        const ulong  IntelVendorEcx                                = 0x6C65746E;

        /// <summary>
        /// Defines the fixed AMD vendor ebx value used by this component.
        /// </summary>
        const ulong  AmdVendorEbx                                  = 0x68747541;

        /// <summary>
        /// Defines the fixed AMD vendor edx value used by this component.
        /// </summary>
        const ulong  AmdVendorEdx                                  = 0x69746E65;

        /// <summary>
        /// Defines the fixed AMD vendor ecx value used by this component.
        /// </summary>
        const ulong  AmdVendorEcx                                  = 0x444D4163;

        /// <summary>
        /// Defines the fixed Intel family 6 value used by this component.
        /// </summary>
        const int    IntelFamily6                                  = 0x06;

        /// <summary>
        /// Defines the fixed Intel model skylake X value used by this component.
        /// </summary>
        const int    IntelModelSkylakeX                            = 0x55;

        /// <summary>
        /// Identifies Intel Comet Lake desktop and high-performance mobile processors.
        /// </summary>
        const int    IntelModelCometLake                           = 0xA5;

        /// <summary>
        /// Identifies low-power Intel Comet Lake mobile processors.
        /// </summary>
        const int    IntelModelCometLakeL                          = 0xA6;

        /// <summary>
        /// Defines the fixed MSR platform info value used by this component.
        /// </summary>
        const uint   MsrPlatformInfo                               = 0x000000CE;

        /// <summary>
        /// Defines the fixed MSR uncore perf status value used by this component.
        /// </summary>
        const uint   MsrUncorePerfStatus                           = 0x00000621;

        /// <summary>
        /// Defines the fixed AMD host bridge index value used by this component.
        /// </summary>
        const uint   AmdHostBridgeIndex                            = 0;

        /// <summary>
        /// Defines the fixed AMD SMN memory controller base value used by this component.
        /// </summary>
        const uint   AmdSMNMemoryControllerBase                    = 0x00050000;

        /// <summary>
        /// Defines the fixed AMD SMN memory controller stride value used by this component.
        /// </summary>
        const uint   AmdSMNMemoryControllerStride                  = 0x00100000;

        /// <summary>
        /// Defines the byte offset used to locate AMD SMN memory controller ratio offset in the native payload.
        /// </summary>
        const uint   AmdSMNMemoryControllerRatioOffset             = 0x00000200;

        /// <summary>
        /// Defines the byte offset used to locate AMD SMN memory controller clock control offset in the native payload.
        /// </summary>
        const uint   AmdSMNMemoryControllerClockControlOffset      = 0x00000D6C;

        /// <summary>
        /// Defines the byte offset used to locate AMD SMN memory controller status offset in the native payload.
        /// </summary>
        const uint   AmdSMNMemoryControllerStatusOffset            = 0x00000DF0;

        /// <summary>
        /// Defines the fixed AMD SMN memory controller inactive status bit value used by this component.
        /// </summary>
        const uint   AmdSMNMemoryControllerInactiveStatusBit       = 0x00080000;

        /// <summary>
        /// Defines the expected size of AMD SMN memory controller probe count.
        /// </summary>
        const int    AmdSMNMemoryControllerProbeCount              = 16;

        /// <summary>
        /// Defines the fixed Intel clock measurement duration microseconds value used by this component.
        /// </summary>
        const uint   IntelClockMeasurementDurationMicroseconds     = 10000;

        /// <summary>
        /// Identifies the hardware register used for AMD memory reference clock register.
        /// </summary>
        const ushort AmdMemoryReferenceClockRegister               = 0x0068;

        /// <summary>
        /// Defines the fixed AMD primary host bridge device value used by this component.
        /// </summary>
        const byte   AmdPrimaryHostBridgeDevice                    = 0x00;

        /// <summary>
        /// Defines the fixed AMD data fabric first device value used by this component.
        /// </summary>
        const byte   AmdDataFabricFirstDevice                      = 0x18;

        /// <summary>
        /// Defines the fixed AMD data fabric last device value used by this component.
        /// </summary>
        const byte   AmdDataFabricLastDevice                       = 0x1F;

        /// <summary>
        /// Defines the fixed PCI configuration dword width value used by this component.
        /// </summary>
        const byte   PciConfigurationDwordWidth                    = 4;

        /// <summary>
        /// Defines the fixed Intel vendor ID value used by this component.
        /// </summary>
        const ushort IntelVendorID                                 = 0x8086;

        /// <summary>
        /// Defines the fixed Intel skylake X PCI memory clock device ID value used by this component.
        /// </summary>
        const ushort IntelSkylakeXPciMemoryClockDeviceID           = 0x7821;

        /// <summary>
        /// Defines the byte offset used to locate PCI configuration vendor device offset in the native payload.
        /// </summary>
        const uint   PciConfigurationVendorDeviceOffset            = 0x00;

        /// <summary>
        /// Defines the fixed AMD memory reference clock signature value used by this component.
        /// </summary>
        const uint   AmdMemoryReferenceClockSignature              = 0x4D430000;

        /// <summary>
        /// Defines the default bus clock in hertz.
        /// </summary>
        const double DefaultBusClockHz                             = 100000000.0;

        /// <summary>
        /// Defines the default AMD memory reference clock in hertz.
        /// </summary>
        const double DefaultAmdMemoryReferenceClockHz              = 100000000.0;

        /// <summary>
        /// Defines the fixed hertz per M hz value used by this component.
        /// </summary>
        const double HertzPerMHz                                   = 1000000.0;

        /// <summary>
        /// Defines the fixed minimum AMD memory reference clock hz value used by this component.
        /// </summary>
        const double MinimumAmdMemoryReferenceClockHz              = 30000000.0;

        /// <summary>
        /// Defines the fixed maximum AMD memory reference clock hz value used by this component.
        /// </summary>
        const double MaximumAmdMemoryReferenceClockHz              = 200000000.0;

        /// <summary>
        /// Defines the fixed minimum AMD memory clock ratio value used by this component.
        /// </summary>
        const double MinimumAmdMemoryClockRatio                    = 4.0;

        /// <summary>
        /// Defines the fixed maximum AMD memory clock ratio value used by this component.
        /// </summary>
        const double MaximumAmdMemoryClockRatio                    = 80.0;

        /// <summary>
        /// Defines the default AMD memory controller divisor.
        /// </summary>
        const double DefaultAmdMemoryControllerDivisor             = 2.0;

        /// <summary>
        /// Defines the fixed special AMD memory clock ratio step value used by this component.
        /// </summary>
        const double SpecialAmdMemoryClockRatioStep                = 2.666666666666667;

        /// <summary>
        /// Defines the fixed special AMD memory clock ratio 20 value used by this component.
        /// </summary>
        const double SpecialAmdMemoryClockRatio20                  = 55.0;

        /// <summary>
        /// Defines the fixed special AMD memory clock ratio 22 value used by this component.
        /// </summary>
        const double SpecialAmdMemoryClockRatio22                  = 60.0;

        /// <summary>
        /// Specifies the PCI configuration offset of the host bridge MCHBAR base-address register.
        /// </summary>
        const byte   IntelHostBridgeMchbarRegister                 = 0x48;

        /// <summary>
        /// Defines the byte offset used to locate Intel skylake X memory clock ratio offset in the native payload.
        /// </summary>
        const uint   IntelSkylakeXMemoryClockRatioOffset           = 0x5918;

        /// <summary>
        /// Defines the byte offset used to locate Intel skylake X channel presence offset in the native payload.
        /// </summary>
        const uint   IntelSkylakeXChannelPresenceOffset            = 0x500C;

        /// <summary>
        /// Defines the fixed Intel skylake X channel presence stride value used by this component.
        /// </summary>
        const uint   IntelSkylakeXChannelPresenceStride            = 0x00010000;

        /// <summary>
        /// Defines the fixed Intel skylake X slot presence stride value used by this component.
        /// </summary>
        const uint   IntelSkylakeXSlotPresenceStride               = 0x00000004;

        /// <summary>
        /// Defines the fixed Intel skylake X channel base stride value used by this component.
        /// </summary>
        const uint   IntelSkylakeXChannelBaseStride                = 0x00010000;

        /// <summary>
        /// Defines the fixed Intel skylake X slot base stride value used by this component.
        /// </summary>
        const uint   IntelSkylakeXSlotBaseStride                   = 0x00000400;

        /// <summary>
        /// Defines the byte offset used to locate Intel skylake X gear offset in the native payload.
        /// </summary>
        const uint   IntelSkylakeXGearOffset                       = 0x4088;

        /// <summary>
        /// Defines the bit mask used to extract Intel skylake X channel presence mask.
        /// </summary>
        const uint   IntelSkylakeXChannelPresenceMask              = 0x007F007F;

        /// <summary>
        /// Defines the byte offset used to locate Intel skylake X PCI memory clock offset in the native payload.
        /// </summary>
        const uint   IntelSkylakeXPciMemoryClockOffset             = 0xA0;

        /// <summary>
        /// Defines the bit mask used to extract Intel skylake X PCI memory clock ratio mask.
        /// </summary>
        const uint   IntelSkylakeXPciMemoryClockRatioMask          = 0x0000003F;

        /// <summary>
        /// Defines the fixed Intel skylake X PCI memory reference select bit value used by this component.
        /// </summary>
        const uint   IntelSkylakeXPciMemoryReferenceSelectBit      = 0x00000100;

        /// <summary>
        /// Defines the byte offset used to locate Intel skylake X timing memory clock offset in the native payload.
        /// </summary>
        const uint   IntelSkylakeXTimingMemoryClockOffset          = 0x98;

        /// <summary>
        /// Defines the bit mask used to extract Intel skylake X timing memory clock ratio mask.
        /// </summary>
        const uint   IntelSkylakeXTimingMemoryClockRatioMask       = 0x0000003F;

        /// <summary>
        /// Defines the fixed Intel skylake X timing memory reference select bit value used by this component.
        /// </summary>
        const uint   IntelSkylakeXTimingMemoryReferenceSelectBit   = 0x00000100;

        /// <summary>
        /// Defines the expected size of Intel skylake X channel count.
        /// </summary>
        const int    IntelSkylakeXChannelCount                     = 2;

        /// <summary>
        /// Defines the expected size of Intel skylake X slot count.
        /// </summary>
        const int    IntelSkylakeXSlotCount                        = 2;

        /// <summary>
        /// Defines the fixed Intel skylake X standard nominal reference clock hz value used by this component.
        /// </summary>
        const double IntelSkylakeXStandardNominalReferenceClockHz  = 100000000.0;

        /// <summary>
        /// Defines the fixed Intel skylake X alternate nominal reference clock hz value used by this component.
        /// </summary>
        const double IntelSkylakeXAlternateNominalReferenceClockHz = 133333333.33333334;

        /// <summary>
        /// Defines the fixed Intel skylake X reference clock divisor value used by this component.
        /// </summary>
        const double IntelSkylakeXReferenceClockDivisor            = 2.0;

        /// <summary>
        /// Defines the default processor target.
        /// </summary>
        static readonly MemoryProcessorTarget s_defaultTarget = new MemoryProcessorTarget(0, 0);

        /// <summary>
        /// Stores the PCI address of the Intel host bridge at bus 0, device 0, function 0.
        /// </summary>
        static readonly IntelMchbarTarget s_intelHostBridgeMchbarTarget = new IntelMchbarTarget(0, 0, 0);

        /// <summary>
        /// Lists the default PCI functions probed for Intel MCHBAR registers.
        /// </summary>
        static readonly IntelMchbarTarget[] s_defaultIntelMchbarTargets =
        {
            s_intelHostBridgeMchbarTarget,
            new IntelMchbarTarget(0, 5 , 0),
            new IntelMchbarTarget(0, 8 , 0),
            new IntelMchbarTarget(0, 16, 0),
        };

        /// <summary>
        /// Stores the known Intel skylake X timing memory clock device IDs entries used by this component.
        /// </summary>
        static readonly ushort[] s_intelSkylakeXTimingMemoryClockDeviceIDs =
        {
            0x2F99,
            0x6F99,
            0x2081,
            0x3451,
            0x3259,
        };

        /// <summary>
        /// Lists the PCI configuration offsets probed for Intel MCHBAR base addresses.
        /// </summary>
        static readonly byte[] s_intelMchbarBarRegisters = { IntelHostBridgeMchbarRegister, 0x44 };

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        readonly IMemoryControllerAccess            _access;

        /// <summary>
        /// Stores the known Intel MCHBAR targets entries used by this component.
        /// </summary>
        IReadOnlyList<IntelMchbarTarget> _intelMchbarTargets;

        /// <summary>
        /// Stores the successful Intel MCHBAR target state associated with this instance.
        /// </summary>
        IntelMchbarTarget?               _successfulIntelMchbarTarget;

        /// <summary>
        /// Stores the Intel skylake X memory clock PCI address state associated with this instance.
        /// </summary>
        uint?                            _intelSkylakeXMemoryClockPciAddress;

        /// <summary>
        /// Stores the Intel skylake X memory clock PCI address searched state associated with this instance.
        /// </summary>
        bool                             _intelSkylakeXMemoryClockPciAddressSearched;

        /// <summary>
        /// Stores the Intel skylake X timing memory clock PCI address state associated with this instance.
        /// </summary>
        uint?                            _intelSkylakeXTimingMemoryClockPciAddress;

        /// <summary>
        /// Stores the Intel skylake X timing memory clock device ID state associated with this instance.
        /// </summary>
        ushort                           _intelSkylakeXTimingMemoryClockDeviceID;

        /// <summary>
        /// Stores the Intel skylake X timing memory clock PCI address searched state associated with this instance.
        /// </summary>
        bool                             _intelSkylakeXTimingMemoryClockPciAddressSearched;

        /// <summary>
        /// Stores the successful Intel memory clock read strategy state associated with this instance.
        /// </summary>
        IntelMemoryClockReadStrategy     _successfulIntelMemoryClockReadStrategy;

        /// <summary>
        /// Stores the measured Intel bus clock hz state associated with this instance.
        /// </summary>
        double?                          _measuredIntelBusClockHz;

        /// <summary>
        /// Stores the measured Intel bus clock hz searched state associated with this instance.
        /// </summary>
        bool                             _measuredIntelBusClockHzSearched;

        #endregion

        #region Public

        /// <summary>
        /// Processes read for the memory controller component.
        /// </summary>
        /// <returns>The value produced by read.</returns>
        public MemoryControllerSnapshot Read()
        {
            // Vendor detection selects entirely different register spaces and ratio encodings; do not probe both paths
            // speculatively because several registers overlap unrelated hardware on the other vendor.
            if (!TryReadCPUInfo(out var cpuInfo))
            {
                return CreateEmptySnapshot();
            }

            if (cpuInfo.Vendor == ProcessorVendor.Intel)
            {
                return ReadIntel(cpuInfo);
            }

            if (cpuInfo.Vendor == ProcessorVendor.AMD)
            {
                return ReadAMD(cpuInfo);
            }

            return CreateEmptySnapshot();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to decode skylake X low byte memory clock ratio.
        /// </summary>
        /// <param name="value">The value to use for try decode skylake X low byte memory clock ratio.</param>
        /// <param name="ratio">When this method returns, contains the ratio result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeSkylakeXLowByteMemoryClockRatio(uint value, out double ratio)
        {
            ratio = 0;

            uint rawRatio = value & 0x7F;

            if (rawRatio == 0 || rawRatio == 0x7F)
            {
                return false;
            }

            ratio = rawRatio;

            if ((value & 0x80) == 0)
            {
                ratio *= 4.0 / 3.0;
            }

            return true;
        }

        /// <summary>
        /// Processes decode family model for the memory controller component.
        /// </summary>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="family">When this method returns, contains the family result.</param>
        /// <param name="model">When this method returns, contains the model result.</param>
        internal static void DecodeFamilyModel(uint signature, out int family, out int model)
        {
            var baseModel      = (int)((signature >> 4) & 0xF);
            var baseFamily     = (int)((signature >> 8) & 0xF);
            var extendedModel  = (int)((signature >> 16) & 0xF);
            var extendedFamily = (int)((signature >> 20) & 0xFF);

            family = baseFamily == 0xF ? baseFamily + extendedFamily : baseFamily;

            model = baseFamily == 0x6 || baseFamily == 0xF
                ? baseModel | (extendedModel << 4)
                : baseModel;
        }

        /// <summary>
        /// Attempts to decode AMD memory clock ratio.
        /// </summary>
        /// <param name="ratioRegister">The ratio register used by the operation.</param>
        /// <param name="memoryClockRatio">When this method returns, contains the memory clock ratio result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeAMDMemoryClockRatio(uint ratioRegister, out double memoryClockRatio)
        {
            memoryClockRatio = (ratioRegister & 0xFFFF) / 100.0;

            if (IsPlausibleAMDMemoryClockRatio(memoryClockRatio))
            {
                return true;
            }

            return TryDecodeSpecialAMDMemoryClockRatio(ratioRegister, out memoryClockRatio);
        }

        /// <summary>
        /// Attempts to decode AMD memory reference clock.
        /// </summary>
        /// <param name="value">The value to use for try decode AMD memory reference clock.</param>
        /// <param name="referenceClockHz">When this method returns, contains the reference clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeAMDMemoryReferenceClock(uint value, out double referenceClockHz)
        {
            referenceClockHz = 0;

            if ((value & 0xFFFF0000) != AmdMemoryReferenceClockSignature)
            {
                return false;
            }

            referenceClockHz = (value & 0xFFFF) / 100.0 * HertzPerMHz;

            return referenceClockHz > MinimumAmdMemoryReferenceClockHz
                && referenceClockHz < MaximumAmdMemoryReferenceClockHz;
        }

        /// <summary>
        /// Attempts to decode special AMD memory clock ratio.
        /// </summary>
        /// <param name="ratioRegister">The ratio register used by the operation.</param>
        /// <param name="memoryClockRatio">When this method returns, contains the memory clock ratio result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeSpecialAMDMemoryClockRatio(uint ratioRegister, out double memoryClockRatio)
        {
            // A few AMD controllers encode common ratios with non-linear table values. Decode those
            // exceptions before falling back to the regular divider representation.
            var rawRatio = (byte)(ratioRegister & 0xFF);

            if (rawRatio == 0)
            {
                memoryClockRatio = 0;

                return false;
            }

            if (rawRatio == 20)
            {
                memoryClockRatio = SpecialAmdMemoryClockRatio20;
            }
            else if (rawRatio == 22)
            {
                memoryClockRatio = SpecialAmdMemoryClockRatio22;
            }
            else
            {
                memoryClockRatio = rawRatio * SpecialAmdMemoryClockRatioStep;
            }

            uint mode = (ratioRegister >> 21) & 0x3;

            if (mode == 0)
            {
                memoryClockRatio *= 0.5;
            }
            else if (mode == 1)
            {
                memoryClockRatio *= 0.25;
            }

            return IsPlausibleAMDMemoryClockRatio(memoryClockRatio);
        }

        /// <summary>
        /// Determines whether skylake X timing memory clock device.
        /// </summary>
        /// <param name="deviceID">The device ID involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSkylakeXTimingMemoryClockDevice(ushort deviceID)
        {
            foreach (var value in s_intelSkylakeXTimingMemoryClockDeviceIDs)
            {
                if (value == deviceID)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Processes pack PCI address for the memory controller component.
        /// </summary>
        /// <param name="bus">The bus used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="function">The function used by the operation.</param>
        /// <returns>The value produced by pack PCI address.</returns>
        internal static uint PackPciAddress(byte bus, byte device, byte function)
        {
            return ((uint)bus << 8) |
                ((uint)device << 3) |
                function;
        }

        /// <summary>
        /// Attempts to decode skylake X PCI memory clock.
        /// </summary>
        /// <param name="value">The value to use for try decode skylake X PCI memory clock.</param>
        /// <param name="ratio">When this method returns, contains the ratio result.</param>
        /// <param name="referenceClockHz">When this method returns, contains the reference clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeSkylakeXPciMemoryClock(uint value, out double ratio, out double referenceClockHz)
        {
            ratio            = value & IntelSkylakeXPciMemoryClockRatioMask;
            referenceClockHz = 0;

            if (ratio < 4.0 || ratio > 80.0)
            {
                return false;
            }

            referenceClockHz = (value & IntelSkylakeXPciMemoryReferenceSelectBit) != 0
                ? IntelSkylakeXStandardNominalReferenceClockHz / IntelSkylakeXReferenceClockDivisor
                : IntelSkylakeXAlternateNominalReferenceClockHz / IntelSkylakeXReferenceClockDivisor;

            return true;
        }

        /// <summary>
        /// Attempts to decode skylake X timing memory clock.
        /// </summary>
        /// <param name="value">The value to use for try decode skylake X timing memory clock.</param>
        /// <param name="busClockHz">The bus clock hz used by the operation.</param>
        /// <param name="ratio">When this method returns, contains the ratio result.</param>
        /// <param name="referenceClockHz">When this method returns, contains the reference clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeSkylakeXTimingMemoryClock(
            uint value,
            double busClockHz,
            out double ratio,
            out double referenceClockHz)
        {
            ratio            = value & IntelSkylakeXTimingMemoryClockRatioMask;
            referenceClockHz = 0;

            if (ratio < 4.0 || ratio > 80.0
             || busClockHz < 50_000_000.0
             || busClockHz > 200_000_000.0)
            {
                return false;
            }

            double nominalReferenceClockHz = (value & IntelSkylakeXTimingMemoryReferenceSelectBit) != 0
                ? IntelSkylakeXStandardNominalReferenceClockHz
                : IntelSkylakeXAlternateNominalReferenceClockHz;

            // Scale the nominal reference with the measured bus clock because overclocked systems move both together.
            referenceClockHz = nominalReferenceClockHz *
                (busClockHz / DefaultBusClockHz) /
                IntelSkylakeXReferenceClockDivisor;

            return true;
        }

        /// <summary>
        /// Processes decode indexed Intel gear mode for the memory controller component.
        /// </summary>
        /// <param name="value">The value to use for decode indexed Intel gear mode.</param>
        /// <returns>The value produced by decode indexed Intel gear mode.</returns>
        internal static int DecodeIndexedIntelGearMode(uint value)
        {
            if ((value & 0x00008000) != 0)
            {
                return 4;
            }

            return (value & 0x80000000) != 0 ? 2 : 1;
        }

        /// <summary>
        /// Processes decode Intel memory clock ratio for the memory controller component.
        /// </summary>
        /// <param name="rawRatio">The raw ratio used by the operation.</param>
        /// <param name="gearMode">The gear mode used by the operation.</param>
        /// <param name="ratioRegister">The ratio register used by the operation.</param>
        /// <returns>The value produced by decode Intel memory clock ratio.</returns>
        internal static double DecodeIntelMemoryClockRatio(uint rawRatio, int gearMode, uint ratioRegister)
        {
            double ratio = gearMode * 0.5 * rawRatio;

            if ((ratioRegister & 0x400) == 0)
            {
                ratio *= 4.0 / 3.0;
            }

            return ratio;
        }

        /// <summary>
        /// Determines whether plausible memory clock.
        /// </summary>
        /// <param name="value">The value to use for is plausible memory clock.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsPlausibleMemoryClock(double value)
        {
            return value >= 400000000.0 && value <= 10000000000.0;
        }

        /// <summary>
        /// Determines whether plausible AMD memory clock ratio.
        /// </summary>
        /// <param name="value">The value to use for is plausible AMD memory clock ratio.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsPlausibleAMDMemoryClockRatio(double value)
        {
            return value >= MinimumAmdMemoryClockRatio && value <= MaximumAmdMemoryClockRatio;
        }

        /// <summary>
        /// Converts the physical DDR clock frequency to the transfer rate.
        /// </summary>
        /// <param name="memoryClockHz">The physical memory clock frequency in hertz.</param>
        /// <returns>The transfer rate per second, or <see langword="null"/> for an absent clock reading.</returns>
        internal static double? GetEffectiveMemoryClockHz(double? memoryClockHz)
        {
            return memoryClockHz.HasValue
                 ? memoryClockHz.Value * IntelCometLakeClockStatus.TransfersPerClock
                 : (double?)null;
        }

        /// <summary>
        /// Processes scale AMDPMT clock for the memory controller component.
        /// </summary>
        /// <param name="clockHz">The clock hz used by the operation.</param>
        /// <param name="memoryReferenceClockHz">The memory reference clock hz used by the operation.</param>
        /// <returns>The value produced by scale AMDPMT clock.</returns>
        internal static double? ScaleAMDPMTClock(double? clockHz, double? memoryReferenceClockHz)
        {
            if (!clockHz.HasValue || !memoryReferenceClockHz.HasValue)
            {
                return clockHz;
            }

            double scale = memoryReferenceClockHz.Value / DefaultAmdMemoryReferenceClockHz;

            if (!SensorValue.IsValid(scale)
             || scale <= 0)
            {
                return clockHz;
            }

            return clockHz.Value * scale;
        }

        /// <summary>
        /// Attempts to read AMDPMT clock.
        /// </summary>
        /// <param name="table">The table used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="clockHz">When this method returns, contains the clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadAMDPMTClock(byte[] table, int offset, out double clockHz)
        {
            clockHz = 0;

            if (offset < 0 || table == null || offset > table.Length - sizeof(float))
            {
                return false;
            }

            var value = table.ToSingleLittleEndian(offset);

            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0)
            {
                return false;
            }

            // PMT firmware revisions use either GHz or MHz without a separate unit field. Values up to 20 can only be a
            // GHz representation for a plausible memory clock.
            clockHz = value <= 20.0f
                ? value * 1000000000.0
                : value * HertzPerMHz;

            return IsPlausibleMemoryClock(clockHz);
        }

        /// <summary>
        /// Processes append source for the memory controller component.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="value">The value to use for append source.</param>
        /// <returns>The value produced by append source.</returns>
        internal static string AppendSource(string source, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return source ?? string.Empty;
            }

            return string.IsNullOrEmpty(source)
                 ? value
                 : source + "; " + value;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads Intel memory clock settings and uncore frequency into a snapshot.
        /// </summary>
        /// <param name="cpuInfo">The processor family and model used to select the clock register layout.</param>
        /// <returns>The clock readings, with unavailable values set to <see langword="null"/>.</returns>
        private MemoryControllerSnapshot ReadIntel(CPUInfo cpuInfo)
        {
            double busClockHz = TryReadBusClockHz(out var detectedBusClockHz)
                ? detectedBusClockHz
                : DefaultBusClockHz;

            double? memoryClockRatio        = null;
            double? memoryClockHz           = null;
            double? memoryReferenceClockHz  = null;
            double? memoryControllerClockHz = null;
            int?    gearMode                = null;
            var     source                  = string.Empty;

            if (TryReadIntelMemoryClockRatio(cpuInfo, busClockHz, out var candidate))
            {
                // Select the register-supplied reference frequency or the bus clock.
                double candidateReferenceClockHz = candidate.ReferenceClockHz ?? busClockHz;
                double candidateMemoryClockHz    = candidate.Ratio * candidateReferenceClockHz;

                if (IsPlausibleMemoryClock(candidateMemoryClockHz))
                {
                    memoryClockRatio       = candidate.Ratio;
                    memoryClockHz          = candidateMemoryClockHz;
                    memoryReferenceClockHz = candidateReferenceClockHz;
                    gearMode               = candidate.GearMode;
                    source                 = candidate.Source;

                    if (candidate.GearMode.HasValue && candidate.GearMode.Value > 1)
                    {
                        memoryControllerClockHz = memoryClockHz.Value / candidate.GearMode.Value;
                    }
                    else if (candidate.GearMode.HasValue)
                    {
                        memoryControllerClockHz = memoryClockHz;
                    }
                }
            }

            var uncoreClockHz = TryReadUncoreClockHz(busClockHz, out var detectedUncoreClockHz)
                ? detectedUncoreClockHz
                : (double?)null;

            return new MemoryControllerSnapshot(
                memoryClockHz,
                GetEffectiveMemoryClockHz(memoryClockHz),
                memoryClockRatio,
                memoryReferenceClockHz,
                memoryControllerClockHz,
                memoryControllerClockHz.HasValue && memoryReferenceClockHz.HasValue
                    ? memoryControllerClockHz.Value / memoryReferenceClockHz.Value
                    : (double?)null,
                memoryControllerClockHz.HasValue ? memoryReferenceClockHz : (double?)null,
                null,
                uncoreClockHz,
                gearMode,
                source,
                DateTime.UtcNow);
        }

        /// <summary>
        /// Reads AMD from the underlying device or platform.
        /// </summary>
        /// <param name="cpuInfo">The CPU info used by the operation.</param>
        /// <returns>The AMD value read from the underlying device or platform.</returns>
        private MemoryControllerSnapshot ReadAMD(CPUInfo cpuInfo)
        {
            double? memoryClockHz                    = null;
            double? memoryClockRatio                 = null;
            double? memoryReferenceClockHz           = null;
            double? memoryControllerClockHz          = null;
            double? memoryControllerClockRatio       = null;
            double? memoryControllerReferenceClockHz = null;
            double? infinityFabricClockHz            = null;
            double? memoryControllerDivisor          = null;
            var     source                           = string.Empty;
            var     hasPMTConfiguration              = TryGetAMDPMTConfiguration(out var pmtConfiguration);

            // AMD exposes memory, UCLK, and fabric clocks through different SMN and PMT register families across Zen generations.
            if (TryReadAMDMemoryClockFromSMN(hasPMTConfiguration, pmtConfiguration, out var memoryClock))
            {
                memoryClockHz           = memoryClock.MemoryClockHz;
                memoryClockRatio        = memoryClock.MemoryClockRatio;
                memoryReferenceClockHz  = memoryClock.MemoryReferenceClockHz;
                memoryControllerDivisor = memoryClock.MemoryControllerDivisor;
                source                  = AppendSource(source, memoryClock.Source);
            }

            if (TryReadAMDPMTClocks(cpuInfo, hasPMTConfiguration, pmtConfiguration, out var pmtClocks))
            {
                if (pmtClocks.MemoryClockHz.HasValue)
                {
                    var pmtMemoryClockHz =
                        ScaleAMDPMTClock(pmtClocks.MemoryClockHz, memoryReferenceClockHz).GetValueOrDefault();
                    double pmtMemoryReferenceClockHz = memoryReferenceClockHz ?? DefaultAmdMemoryReferenceClockHz;

                    memoryClockHz          = pmtMemoryClockHz;
                    memoryReferenceClockHz = pmtMemoryReferenceClockHz;
                    memoryClockRatio       = pmtMemoryClockHz / pmtMemoryReferenceClockHz;
                }

                infinityFabricClockHz   = ScaleAMDPMTClock(pmtClocks.InfinityFabricClockHz  , memoryReferenceClockHz);
                memoryControllerClockHz = ScaleAMDPMTClock(pmtClocks.MemoryControllerClockHz, memoryReferenceClockHz);
                source                  = AppendSource(source, pmtClocks.Source);
            }

            if (!memoryControllerClockHz.HasValue
             && memoryClockHz.HasValue
             && memoryControllerDivisor.HasValue
             && memoryControllerDivisor.Value > 0)
            {
                memoryControllerClockHz = memoryClockHz.Value / memoryControllerDivisor.Value;
            }

            if (memoryControllerClockHz.HasValue)
            {
                memoryControllerReferenceClockHz = memoryReferenceClockHz ?? DefaultAmdMemoryReferenceClockHz;
                memoryControllerClockRatio       = memoryControllerClockHz.Value / memoryControllerReferenceClockHz.Value;
            }

            return new MemoryControllerSnapshot(
                memoryClockHz,
                GetEffectiveMemoryClockHz(memoryClockHz),
                memoryClockRatio,
                memoryReferenceClockHz,
                memoryControllerClockHz,
                memoryControllerClockRatio,
                memoryControllerReferenceClockHz,
                infinityFabricClockHz,
                null,
                null,
                source,
                DateTime.UtcNow);
        }

        /// <summary>
        /// Creates empty snapshot.
        /// </summary>
        /// <returns>A new empty snapshot instance.</returns>
        private static MemoryControllerSnapshot CreateEmptySnapshot()
        {
            return new MemoryControllerSnapshot(
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                string.Empty,
                DateTime.UtcNow);
        }

        /// <summary>
        /// Attempts to read CPU info.
        /// </summary>
        /// <param name="cpuInfo">When this method returns, contains the CPU info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadCPUInfo(out CPUInfo cpuInfo)
        {
            cpuInfo = default;

            try
            {
                // Read the mandatory vendor/version leaves first; all memory-controller register
                // choices depend on the normalized family, model, and vendor derived from them.
                if (!_access.TryExecuteCPUID(s_defaultTarget, 0, 0, out var basic, out _)
                 || !_access.TryExecuteCPUID(s_defaultTarget, 1, 0, out var version, out _))
                {
                    return false;
                }

                var vendor = ProcessorVendor.Unknown;

                if (basic.Ebx == IntelVendorEbx
                 && basic.Edx == IntelVendorEdx
                 && basic.Ecx == IntelVendorEcx)
                {
                    vendor = ProcessorVendor.Intel;
                }
                else if (basic.Ebx == AmdVendorEbx
                      && basic.Edx == AmdVendorEdx
                      && basic.Ecx == AmdVendorEcx)
                {
                    vendor = ProcessorVendor.AMD;
                }

                DecodeFamilyModel(version.Eax, out var family, out var model);

                cpuInfo = new CPUInfo(vendor, family, model);

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read bus clock hz.
        /// </summary>
        /// <param name="busClockHz">When this method returns, contains the bus clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadBusClockHz(out double busClockHz)
        {
            busClockHz = DefaultBusClockHz;

            try
            {
                // CPUID.16 reports nominal MHz while PLATFORM_INFO provides the maximum non-turbo
                // ratio; their quotient reconstructs the reference bus clock.
                if (!_access.TryExecuteCPUID(s_defaultTarget, 0, 0, out var basic, out _)
                 || basic.Eax < 0x16
                 || !_access.TryExecuteCPUID(s_defaultTarget, 0x16, 0, out var frequency, out _)
                 || frequency.Eax == 0
                 || !_access.TryReadMSR(s_defaultTarget, MsrPlatformInfo, out var platformInfo, out _))
                {
                    return false;
                }

                ulong maximumNonTurboRatio = (platformInfo >> 8) & 0xFF;

                if (maximumNonTurboRatio == 0)
                {
                    return false;
                }

                busClockHz = frequency.Eax * 1_000_000.0 / maximumNonTurboRatio;

                return busClockHz >= 50_000_000.0 && busClockHz <= 200_000_000.0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read uncore clock hz.
        /// </summary>
        /// <param name="busClockHz">The bus clock hz used by the operation.</param>
        /// <param name="uncoreClockHz">When this method returns, contains the uncore clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadUncoreClockHz(double busClockHz, out double uncoreClockHz)
        {
            uncoreClockHz = 0;

            try
            {
                // Intel encodes the active uncore ratio in the high field on newer parts and in the
                // low field on older parts; use the low field only when the high field is zero.
                if (!_access.TryReadMSR(s_defaultTarget, MsrUncorePerfStatus, out var value, out _))
                {
                    return false;
                }

                var ratio = (uint)((value >> 8) & 0x7F);

                if (ratio == 0)
                {
                    ratio = (uint)(value & 0x7F);
                }

                uncoreClockHz = ratio * busClockHz;

                return ratio >= 1 && ratio <= 80 && uncoreClockHz >= 100_000_000.0 && uncoreClockHz <= 10_000_000_000.0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get AMDPMT configuration.
        /// </summary>
        /// <param name="configuration">When this method returns, contains the configuration result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryGetAMDPMTConfiguration(out MemoryAmdPmtConfiguration configuration)
        {
            try
            {
                return _access.TryGetAmdPMTConfiguration(AmdHostBridgeIndex, out configuration, out _);
            }
            catch
            {
                configuration = default;

                return false;
            }
        }

        /// <summary>
        /// Attempts to read AMD memory clock from SMN.
        /// </summary>
        /// <param name="hasPMTConfiguration">The has PMT configuration used by the operation.</param>
        /// <param name="pmtConfiguration">The PMT configuration used by the operation.</param>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAMDMemoryClockFromSMN(
            bool hasPMTConfiguration,
            MemoryAmdPmtConfiguration pmtConfiguration,
            out AMDMemoryClockSnapshot snapshot)
        {
            snapshot = default;

            try
            {
                // Probe for an active UMC instance first; inactive controller blocks can return
                // plausible-looking reset values.
                if (!TryFindAMDMemoryControllerBase(out var controllerBase))
                {
                    return false;
                }

                uint   selectedControllerBase  = controllerBase;
                double memoryControllerDivisor = DefaultAmdMemoryControllerDivisor;

                if (_access.TryReadAmdSMN(
                        AmdHostBridgeIndex,
                        controllerBase + AmdSMNMemoryControllerClockControlOffset,
                        out var clockControl,
                        out _))
                {
                    // The control register selects both the active controller window and whether
                    // the reported controller clock is divided by two.
                    memoryControllerDivisor = (clockControl & 0x8) != 0 ? 1.0 : 2.0;

                    uint selectedController = clockControl & 0x7;

                    if (selectedController < 4)
                    {
                        selectedControllerBase += selectedController << 8;
                    }
                }

                if (!_access.TryReadAmdSMN(
                        AmdHostBridgeIndex,
                        selectedControllerBase + AmdSMNMemoryControllerRatioOffset,
                        out var ratioRegister,
                        out _)
                 || !TryDecodeAMDMemoryClockRatio(ratioRegister, out var memoryClockRatio))
                {
                    return false;
                }

                double memoryReferenceClockHz = TryReadAMDMemoryReferenceClockHz(
                        hasPMTConfiguration,
                        pmtConfiguration,
                        out var detectedReferenceClockHz)
                    ? detectedReferenceClockHz
                    : DefaultAmdMemoryReferenceClockHz;

                // PMT-derived reference clocks take precedence; the architectural 100 MHz base is
                // retained as a safe fallback on systems without PMT access.
                double memoryClockHz = memoryClockRatio * memoryReferenceClockHz;

                if (!IsPlausibleMemoryClock(memoryClockHz))
                {
                    return false;
                }

                snapshot = new AMDMemoryClockSnapshot(
                    memoryClockHz,
                    memoryClockRatio,
                    memoryReferenceClockHz,
                    memoryControllerDivisor,
                    "AMD SMN");

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to find AMD memory controller base.
        /// </summary>
        /// <param name="controllerBase">When this method returns, contains the controller base result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryFindAMDMemoryControllerBase(out uint controllerBase)
        {
            // SMN exposes a fixed set of controller instances. Skip explicitly inactive blocks and accept only a base
            // whose ratio register decodes to a supported memory-clock encoding.
            for (int index = 0; index < AmdSMNMemoryControllerProbeCount; ++index)
            {
                uint candidateBase = AmdSMNMemoryControllerBase + (uint)index * AmdSMNMemoryControllerStride;

                if (_access.TryReadAmdSMN(
                        AmdHostBridgeIndex,
                        candidateBase + AmdSMNMemoryControllerStatusOffset,
                        out var status,
                        out _)
                 && (status & AmdSMNMemoryControllerInactiveStatusBit) != 0)
                {
                    continue;
                }

                if (_access.TryReadAmdSMN(
                        AmdHostBridgeIndex,
                        candidateBase + AmdSMNMemoryControllerRatioOffset,
                        out var ratioRegister,
                        out _)
                 && ratioRegister != uint.MaxValue
                 && TryDecodeAMDMemoryClockRatio(ratioRegister, out _))
                {
                    controllerBase = candidateBase;

                    return true;
                }
            }

            controllerBase = 0;

            return false;
        }

        /// <summary>
        /// Attempts to read AMD memory reference clock hz.
        /// </summary>
        /// <param name="hasPMTConfiguration">The has PMT configuration used by the operation.</param>
        /// <param name="pmtConfiguration">The PMT configuration used by the operation.</param>
        /// <param name="referenceClockHz">When this method returns, contains the reference clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAMDMemoryReferenceClockHz(
            bool hasPMTConfiguration,
            MemoryAmdPmtConfiguration pmtConfiguration,
            out double referenceClockHz)
        {
            // Prefer the platform telemetry topology when available, then fall back through the primary host bridge and
            // possible data-fabric functions used by older processor generations.
            if (hasPMTConfiguration
             && TryReadAMDMemoryReferenceClockHz(
                    pmtConfiguration.Bus,
                    pmtConfiguration.Device,
                    pmtConfiguration.Function,
                    out referenceClockHz))
            {
                return true;
            }

            if (TryReadAMDMemoryReferenceClockHz(0, AmdPrimaryHostBridgeDevice, 0, out referenceClockHz))
            {
                return true;
            }

            for (byte device = AmdDataFabricFirstDevice; device <= AmdDataFabricLastDevice; ++device)
            {
                if (TryReadAMDMemoryReferenceClockHz(0, device, 0, out referenceClockHz))
                {
                    return true;
                }
            }

            referenceClockHz = 0;

            return false;
        }

        /// <summary>
        /// Attempts to read AMD memory reference clock hz.
        /// </summary>
        /// <param name="bus">The bus used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="function">The function used by the operation.</param>
        /// <param name="referenceClockHz">When this method returns, contains the reference clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAMDMemoryReferenceClockHz(byte bus, byte device, byte function, out double referenceClockHz)
        {
            referenceClockHz = 0;

            return _access.TryReadAmdPciConfiguration(
                    bus,
                    device,
                    function,
                    AmdMemoryReferenceClockRegister,
                    PciConfigurationDwordWidth,
                    out var value,
                    out _)
                && TryDecodeAMDMemoryReferenceClock(value, out referenceClockHz);
        }

        /// <summary>
        /// Attempts to read AMDPMT clocks.
        /// </summary>
        /// <param name="cpuInfo">The CPU info used by the operation.</param>
        /// <param name="hasPMTConfiguration">The has PMT configuration used by the operation.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <param name="clocks">When this method returns, contains the clocks result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAMDPMTClocks(
            CPUInfo cpuInfo,
            bool hasPMTConfiguration,
            MemoryAmdPmtConfiguration configuration,
            out AMDPMTClockSnapshot clocks)
        {
            clocks = default;

            // CPUID supplies the nominal base frequency while PLATFORM_INFO supplies the non-turbo ratio. Together they
            // recover a measured bus clock instead of assuming exactly 100 MHz.
            try
            {
                if (!AmdPmtConfigurationResolver.TryGetMessageProfile(cpuInfo.Family, cpuInfo.Model, out var profile)
                 || !hasPMTConfiguration)
                {
                    return false;
                }

                var request = new MemoryAmdPmtRequest
                {
                    Configuration    = configuration,
                    EnableMessage    = profile.EnableMessage,
                    VersionMessage   = profile.VersionMessage,
                    TransferMessage  = profile.TransferMessage,
                    TransferArgument = profile.TransferArgument,
                    SetMessage       = profile.SetMessage,
                    SetArgument      = profile.SetArgument,
                    AddressMessage   = profile.AddressMessage,
                    AddressArgument  = profile.AddressArgument,
                };

                if (!_access.TryReadAmdPMT(request, out var table, out _)
                 || table == null
                 || !AmdPmtClockLayoutDatabase.TryGet(table.Version, out var layout))
                {
                    return false;
                }

                var infinityFabricClockHz   = TryReadAMDPMTClock(table.Data, layout.InfinityFabricClockOffset  , out var fclk) ? fclk : (double?)null;
                var memoryControllerClockHz = TryReadAMDPMTClock(table.Data, layout.MemoryControllerClockOffset, out var uclk) ? uclk : (double?)null;
                var memoryClockHz           = TryReadAMDPMTClock(table.Data, layout.MemoryClockOffset          , out var mclk) ? mclk : (double?)null;

                if (!infinityFabricClockHz  .HasValue
                 && !memoryControllerClockHz.HasValue
                 && !memoryClockHz          .HasValue)
                {
                    return false;
                }

                clocks = new AMDPMTClockSnapshot(
                    memoryClockHz,
                    infinityFabricClockHz,
                    memoryControllerClockHz,
                    "AMD PMT 0x" + table.Version.ToString("X6"));

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reads the Intel memory clock ratio using the processor-specific or generic register layout.
        /// </summary>
        /// <param name="cpuInfo">The processor family and model used to select the register layout.</param>
        /// <param name="busClockHz">The bus clock in hertz for strategies that derive the ratio or reference from it.</param>
        /// <param name="candidate">Receives the decoded ratio and any available reference frequency and gear mode.</param>
        /// <returns><see langword="true"/> when a supported strategy supplies a ratio; otherwise, <see langword="false"/>.</returns>
        private bool TryReadIntelMemoryClockRatio(CPUInfo cpuInfo, double busClockHz, out MemoryClockRatioCandidate candidate)
        {
            candidate = default;

            // Select the Comet Lake QCLK decoder for the two matching family 6 models.
            if (cpuInfo.Family == IntelFamily6 &&
                (cpuInfo.Model == IntelModelCometLake || cpuInfo.Model == IntelModelCometLakeL))
            {
                return TryReadCometLakeMemoryClockRatio(out candidate);
            }

            if (_successfulIntelMemoryClockReadStrategy != IntelMemoryClockReadStrategy.None)
            {
                if (TryReadIntelMemoryClockRatio(_successfulIntelMemoryClockReadStrategy, busClockHz, out candidate))
                {
                    return true;
                }

                _successfulIntelMemoryClockReadStrategy = IntelMemoryClockReadStrategy.None;
            }

            if (IsIntelSkylakeX(cpuInfo))
            {
                if (TryReadAndCacheIntelMemoryClockRatio(IntelMemoryClockReadStrategy.SkylakeXTimingPci, busClockHz, out candidate)
                 || TryReadAndCacheIntelMemoryClockRatio(IntelMemoryClockReadStrategy.SkylakeXPci      , busClockHz, out candidate)
                 || TryReadAndCacheIntelMemoryClockRatio(IntelMemoryClockReadStrategy.SkylakeXMchbar   , busClockHz, out candidate))
                {
                    return true;
                }
            }

            return TryReadAndCacheIntelMemoryClockRatio(IntelMemoryClockReadStrategy.GenericMchbar, busClockHz, out candidate);
        }

        /// <summary>
        /// Reads the Comet Lake QCLK fields and derives the physical memory clock ratio.
        /// </summary>
        /// <param name="candidate">Receives the physical DDR clock ratio and its reference frequency in hertz.</param>
        /// <returns><see langword="true"/> when the read succeeds and the ratio is between 1 and 126; otherwise, <see langword="false"/>.</returns>
        private bool TryReadCometLakeMemoryClockRatio(out MemoryClockRatioCandidate candidate)
        {
            candidate = default;

            if (!TryReadMCHBAR(
                s_intelHostBridgeMchbarTarget,
                IntelHostBridgeMchbarRegister,
                sizeof(uint),
                IntelCometLakeClockStatus.RegisterOffset,
                out var status)
             || !IntelCometLakeClockStatus.TryDecodeMemoryClockRatio((uint)status, out var ratio, out var referenceClockHz))
            {
                return false;
            }

            candidate = new MemoryClockRatioCandidate(
                ratio,
                null,
                "Intel Comet Lake MCHBAR 0x" + IntelCometLakeClockStatus.RegisterOffset.ToString("X"),
                referenceClockHz);

            return true;
        }

        /// <summary>
        /// Attempts to read and cache Intel memory clock ratio.
        /// </summary>
        /// <param name="strategy">The strategy used by the operation.</param>
        /// <param name="busClockHz">The bus clock hz used by the operation.</param>
        /// <param name="candidate">When this method returns, contains the candidate result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAndCacheIntelMemoryClockRatio(
            IntelMemoryClockReadStrategy strategy,
            double busClockHz,
            out MemoryClockRatioCandidate candidate)
        {
            if (!TryReadIntelMemoryClockRatio(strategy, busClockHz, out candidate))
            {
                return false;
            }

            _successfulIntelMemoryClockReadStrategy = strategy;

            return true;
        }

        /// <summary>
        /// Attempts to read Intel memory clock ratio.
        /// </summary>
        /// <param name="strategy">The strategy used by the operation.</param>
        /// <param name="busClockHz">The bus clock hz used by the operation.</param>
        /// <param name="candidate">When this method returns, contains the candidate result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadIntelMemoryClockRatio(
            IntelMemoryClockReadStrategy strategy,
            double busClockHz,
            out MemoryClockRatioCandidate candidate)
        {
            candidate = default;

            var candidates = new List<MemoryClockRatioCandidate>();

            // Collect every register interpretation supported by this strategy, then select the most plausible decoded ratio.
            switch (strategy)
            {
                case IntelMemoryClockReadStrategy.SkylakeXTimingPci:
                {
                    AddSkylakeXTimingMemoryClockCandidate(candidates, busClockHz);
                } break;
                case IntelMemoryClockReadStrategy.SkylakeXPci:
                {
                    AddSkylakeXPciMemoryClockCandidate(candidates);
                } break;
                case IntelMemoryClockReadStrategy.SkylakeXMchbar:
                {
                    AddSkylakeXChannelRatioCandidates(candidates);

                    AddIndexedIntelRatioCandidate(
                        candidates,
                        IntelSkylakeXMemoryClockRatioOffset,
                        0xE088,
                        "Intel MCHBAR 0x5918/0xE088");
                    AddIndexedIntelRatioCandidate(
                        candidates,
                        IntelSkylakeXMemoryClockRatioOffset,
                        0xE888,
                        "Intel MCHBAR 0x5918/0xE888");
                    AddIndexedIntelRatioCandidate(
                        candidates,
                        IntelSkylakeXMemoryClockRatioOffset,
                        0x1E088,
                        "Intel MCHBAR 0x5918/0x1E088");
                    AddIndexedIntelRatioCandidate(
                        candidates,
                        IntelSkylakeXMemoryClockRatioOffset,
                        0x1E888,
                        "Intel MCHBAR 0x5918/0x1E888");

                    AddSkylakeXLowByteRatioCandidate(
                        candidates,
                        IntelSkylakeXMemoryClockRatioOffset,
                        "Intel MCHBAR 0x5918");
                } break;
                case IntelMemoryClockReadStrategy.GenericMchbar:
                {
                    AddByteDiv3Candidate(candidates, 0x5E04 , "MCHBAR 0x5E04" );
                    AddByteDiv3Candidate(candidates, 0x12910, "MCHBAR 0x12910");
                    AddByteDiv3Candidate(candidates, 0x13D10, "MCHBAR 0x13D10");

                    AddArrowLakeCandidate(candidates, 0x13D98, "MCHBAR 0x13D98");

                    AddRatioFieldCandidate(candidates, 0x5918, "MCHBAR 0x5918");
                } break;
            }

            foreach (var value in candidates)
            {
                if (value.Ratio >= 4.0 && value.Ratio <= 80.0)
                {
                    candidate = value;

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether Intel skylake X.
        /// </summary>
        /// <param name="cpuInfo">The CPU info used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntelSkylakeX(CPUInfo cpuInfo)
        {
            return cpuInfo.Family == IntelFamily6
                && cpuInfo.Model == IntelModelSkylakeX;
        }

        /// <summary>
        /// Adds skylake X timing memory clock candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="fallbackBusClockHz">The fallback bus clock hz used by the operation.</param>
        private void AddSkylakeXTimingMemoryClockCandidate(List<MemoryClockRatioCandidate> candidates, double fallbackBusClockHz)
        {
            if (!TryFindSkylakeXTimingMemoryClockPciAddress(out var pciAddress, out var deviceID)
             || !TryReadPciConfiguration32(pciAddress, IntelSkylakeXTimingMemoryClockOffset, out var value))
            {
                return;
            }

            double busClockHz = TryReadMeasuredIntelBusClockHz(out var measuredBusClockHz)
                ? measuredBusClockHz
                : fallbackBusClockHz;

            if (!TryDecodeSkylakeXTimingMemoryClock(value, busClockHz, out var ratio, out var referenceClockHz))
            {
                return;
            }

            candidates.Add(
                new MemoryClockRatioCandidate(
                    ratio,
                    null,
                    "Intel PCI 0x" + deviceID.ToString("X4") + " 0x98",
                    referenceClockHz));
        }

        /// <summary>
        /// Attempts to find skylake X timing memory clock PCI address.
        /// </summary>
        /// <param name="pciAddress">When this method returns, contains the PCI address result.</param>
        /// <param name="deviceID">When this method returns, contains the device ID result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryFindSkylakeXTimingMemoryClockPciAddress(out uint pciAddress, out ushort deviceID)
        {
            // Reuse the cached PCI function only while its vendor/device identity still matches the detected controller.
            if (_intelSkylakeXTimingMemoryClockPciAddress.HasValue
             && TryReadPciVendorDevice(
                    _intelSkylakeXTimingMemoryClockPciAddress.Value,
                    out var cachedVendorID,
                    out var cachedDeviceID)
             && cachedVendorID == IntelVendorID
             && cachedDeviceID == _intelSkylakeXTimingMemoryClockDeviceID)
            {
                pciAddress = _intelSkylakeXTimingMemoryClockPciAddress.Value;
                deviceID   = _intelSkylakeXTimingMemoryClockDeviceID;

                return true;
            }

            if (_intelSkylakeXTimingMemoryClockPciAddressSearched)
            {
                pciAddress = 0;
                deviceID   = 0;

                return false;
            }

            // Scan the allowed PCI buses, devices and functions for a compatible Skylake-X timing controller.
            foreach (var bus in EnumerateIntelMemoryClockPciProbeBuses())
            {
                // Inspect every PCI device number on the current candidate bus.
                for (int device = 0; device < 32; ++device)
                {
                    // Test each function of the current device for the expected Intel memory-clock identity.
                    for (int function = 0; function < 8; ++function)
                    {
                        var candidateAddress = PackPciAddress(bus, (byte)device, (byte)function);

                        if (TryReadPciVendorDevice(candidateAddress, out var vendorID, out var candidateDeviceID)
                         && vendorID == IntelVendorID
                         && IsSkylakeXTimingMemoryClockDevice(candidateDeviceID))
                        {
                            _intelSkylakeXTimingMemoryClockPciAddress         = candidateAddress;
                            _intelSkylakeXTimingMemoryClockDeviceID           = candidateDeviceID;
                            _intelSkylakeXTimingMemoryClockPciAddressSearched = true;
                            pciAddress                                        = candidateAddress;
                            deviceID                                          = candidateDeviceID;

                            return true;
                        }
                    }
                }
            }

            _intelSkylakeXTimingMemoryClockPciAddressSearched = true;
            pciAddress                                        = 0;
            deviceID                                          = 0;

            return false;
        }

        /// <summary>
        /// Attempts to read measured Intel bus clock hz.
        /// </summary>
        /// <param name="busClockHz">When this method returns, contains the bus clock hz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadMeasuredIntelBusClockHz(out double busClockHz)
        {
            // Cache both success and failure: probing the timestamp counter and MSR should happen
            // at most once for a reader instance.
            if (_measuredIntelBusClockHz.HasValue)
            {
                busClockHz = _measuredIntelBusClockHz.Value;

                return true;
            }

            if (_measuredIntelBusClockHzSearched)
            {
                busClockHz = 0;

                return false;
            }

            _measuredIntelBusClockHzSearched = true;

            try
            {
                if (!_access.TryReadMSR(s_defaultTarget, MsrPlatformInfo, out var platformInfo, out _))
                {
                    busClockHz = 0;

                    return false;
                }

                ulong maximumNonTurboRatio = (platformInfo >> 8) & 0xFF;

                if (maximumNonTurboRatio == 0)
                {
                    busClockHz = 0;

                    return false;
                }

                if (!_access.TryMeasureClock(
                        s_defaultTarget,
                        MemoryClockMeasurementKind.TimestampCounter,
                        IntelClockMeasurementDurationMicroseconds,
                        out var measurement,
                        out _))
                {
                    busClockHz = 0;
                    return false;
                }

                if (measurement.ElapsedNanoseconds == 0
                 || measurement.TimestampEnd < measurement.TimestampStart)
                {
                    busClockHz = 0;

                    return false;
                }

                double elapsedSeconds   = measurement.ElapsedNanoseconds / 1_000_000_000.0;
                double timestampClockHz = (measurement.TimestampEnd - measurement.TimestampStart) / elapsedSeconds;

                // PLATFORM_INFO supplies the non-turbo multiplier, so dividing the measured TSC
                // frequency reconstructs the physical reference clock.
                busClockHz = timestampClockHz / maximumNonTurboRatio;

                if (busClockHz < 50_000_000.0 || busClockHz > 200_000_000.0)
                {
                    // Reject impossible values produced by virtualization or unstable timing.
                    busClockHz = 0;

                    return false;
                }

                _measuredIntelBusClockHz = busClockHz;

                return true;
            }
            catch
            {
                busClockHz = 0;

                return false;
            }
        }

        /// <summary>
        /// Adds skylake X PCI memory clock candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        private void AddSkylakeXPciMemoryClockCandidate(List<MemoryClockRatioCandidate> candidates)
        {
            if (!TryFindSkylakeXMemoryClockPciAddress(out var pciAddress)
             || !TryReadPciConfiguration32(pciAddress, IntelSkylakeXPciMemoryClockOffset, out var value)
             || !TryDecodeSkylakeXPciMemoryClock(value, out var ratio, out var referenceClockHz))
            {
                return;
            }

            candidates.Add(new MemoryClockRatioCandidate(ratio, null, "Intel PCI 0x7821 0xA0", referenceClockHz));
        }

        /// <summary>
        /// Attempts to find skylake X memory clock PCI address.
        /// </summary>
        /// <param name="pciAddress">When this method returns, contains the PCI address result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryFindSkylakeXMemoryClockPciAddress(out uint pciAddress)
        {
            // Validate the cached memory-controller function before rescanning the Skylake-X PCI bus range.
            if (_intelSkylakeXMemoryClockPciAddress.HasValue
             && TryReadPciVendorDevice(
                    _intelSkylakeXMemoryClockPciAddress.Value,
                    out var cachedVendorID,
                    out var cachedDeviceID)
             && cachedVendorID == IntelVendorID
             && cachedDeviceID == IntelSkylakeXPciMemoryClockDeviceID)
            {
                pciAddress = _intelSkylakeXMemoryClockPciAddress.Value;

                return true;
            }

            if (_intelSkylakeXMemoryClockPciAddressSearched)
            {
                pciAddress = 0;

                return false;
            }

            // Scan the allowed PCI buses, devices and functions for the legacy Skylake-X clock device.
            foreach (var bus in EnumerateIntelMemoryClockPciProbeBuses())
            {
                // Inspect every PCI device number on the current candidate bus.
                for (int device = 0; device < 32; ++device)
                {
                    // Test each function of the current device for the legacy Intel clock-device ID.
                    for (int function = 0; function < 8; ++function)
                    {
                        var candidateAddress = PackPciAddress(bus, (byte)device, (byte)function);

                        if (TryReadPciVendorDevice(candidateAddress, out var vendorID, out var deviceID)
                         && vendorID == IntelVendorID
                         && deviceID == IntelSkylakeXPciMemoryClockDeviceID)
                        {
                            _intelSkylakeXMemoryClockPciAddress         = candidateAddress;
                            _intelSkylakeXMemoryClockPciAddressSearched = true;
                            pciAddress                                  = candidateAddress;

                            return true;
                        }
                    }
                }
            }

            _intelSkylakeXMemoryClockPciAddressSearched = true;
            pciAddress                                  = 0;

            return false;
        }

        /// <summary>
        /// Enumerates Intel memory clock PCI probe buses.
        /// </summary>
        /// <returns>The enumerate Intel memory clock PCI probe buses entries.</returns>
        private IEnumerable<byte> EnumerateIntelMemoryClockPciProbeBuses()
        {
            var buses = new List<byte>();

            AddIntelMemoryClockPciProbeBus(buses, 0);

            // Intel memory-clock probing checks alternate buses on multi-socket systems; one inaccessible bus is not fatal.
            try
            {
                if (!_access.TryGetSMBusControllers(out var controllers, out _))
                {
                    return buses;
                }

                foreach (var controller in controllers)
                {
                    if (controller.Type == MemorySMBusControllerType.IntelSkylakeIMC)
                    {
                        AddIntelMemoryClockPciProbeBus(buses, (byte)((controller.PCIAddress >> 8) & 0xFF));
                    }
                }
            }
            catch
            {
            }

            return buses;
        }

        /// <summary>
        /// Adds Intel memory clock PCI probe bus.
        /// </summary>
        /// <param name="buses">The buses used by the operation.</param>
        /// <param name="bus">The bus used by the operation.</param>
        private static void AddIntelMemoryClockPciProbeBus(List<byte> buses, byte bus)
        {
            if (!buses.Contains(bus))
            {
                buses.Add(bus);
            }
        }

        /// <summary>
        /// Attempts to read PCI vendor device.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="vendorID">When this method returns, contains the vendor ID result.</param>
        /// <param name="deviceID">When this method returns, contains the device ID result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadPciVendorDevice(uint pciAddress, out ushort vendorID, out ushort deviceID)
        {
            vendorID = 0;
            deviceID = 0;

            if (!TryReadPciConfiguration32(pciAddress, PciConfigurationVendorDeviceOffset, out var value))
            {
                return false;
            }

            vendorID = (ushort)(value & 0xFFFF);
            deviceID = (ushort)((value >> 16) & 0xFFFF);

            return vendorID != 0 && vendorID != 0xFFFF;
        }

        /// <summary>
        /// Attempts to read PCI configuration 32.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadPciConfiguration32(uint pciAddress, uint offset, out uint value)
        {
            try
            {
                if (_access.TryReadPciConfiguration(
                        pciAddress,
                        offset,
                        PciConfigurationDwordWidth,
                        out var rawValue,
                        out _))
                {
                    value = (uint)rawValue;

                    return true;
                }
            }
            catch
            {
            }

            value = 0;

            return false;
        }

        /// <summary>
        /// Adds skylake X channel ratio candidates.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        private void AddSkylakeXChannelRatioCandidates(List<MemoryClockRatioCandidate> candidates)
        {
            // Add ratio candidates for every populated or fallback Skylake-X memory-channel base offset.
            foreach (var baseOffset in EnumerateSkylakeXMemoryChannelBaseOffsets())
            {
                uint gearOffset = baseOffset + IntelSkylakeXGearOffset;

                AddSkylakeXLegacyRatioCandidate(
                    candidates,
                    IntelSkylakeXMemoryClockRatioOffset,
                    gearOffset,
                    "Intel MCHBAR 0x5918/0x" + gearOffset.ToString("X"));
            }
        }

        /// <summary>
        /// Enumerates skylake X memory channel base offsets.
        /// </summary>
        /// <returns>The enumerate skylake X memory channel base offsets entries.</returns>
        private IEnumerable<uint> EnumerateSkylakeXMemoryChannelBaseOffsets()
        {
            var baseOffsets = new List<uint>();

            // Inspect every channel and slot for populated Skylake-X presence registers.
            for (int channel = 0; channel < IntelSkylakeXChannelCount; ++channel)
            {
                // Probe each DIMM slot and record the channel base once a populated slot is found.
                for (int slot = 0; slot < IntelSkylakeXSlotCount; ++slot)
                {
                    // Presence registers prioritize populated slots before speculative controller layouts.
                    uint presenceOffset =
                        IntelSkylakeXChannelPresenceOffset +
                        (uint)channel * IntelSkylakeXChannelPresenceStride +
                        (uint)slot * IntelSkylakeXSlotPresenceStride;

                    if (TryReadMCHBAR32(presenceOffset, out var presence)
                     && presence != uint.MaxValue
                     && (presence & IntelSkylakeXChannelPresenceMask) != 0)
                    {
                        AddSkylakeXMemoryChannelBaseOffset(baseOffsets, channel, slot);
                    }
                }
            }

            for (int channel = 0; channel < IntelSkylakeXChannelCount; ++channel)
            {
                for (int slot = 0; slot < IntelSkylakeXSlotCount; ++slot)
                {
                    // Append every legal offset as a fallback; the helper de-duplicates entries found above.
                    AddSkylakeXMemoryChannelBaseOffset(baseOffsets, channel, slot);
                }
            }

            return baseOffsets;
        }

        /// <summary>
        /// Adds skylake X memory channel base offset.
        /// </summary>
        /// <param name="baseOffsets">The base offsets used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="slot">The slot used by the operation.</param>
        private static void AddSkylakeXMemoryChannelBaseOffset(List<uint> baseOffsets, int channel, int slot)
        {
            uint baseOffset =
                (uint)channel * IntelSkylakeXChannelBaseStride +
                (uint)slot * IntelSkylakeXSlotBaseStride;

            if (!baseOffsets.Contains(baseOffset))
            {
                baseOffsets.Add(baseOffset);
            }
        }

        /// <summary>
        /// Adds skylake X legacy ratio candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="ratioOffset">The ratio offset used by the operation.</param>
        /// <param name="gearOffset">The gear offset used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private void AddSkylakeXLegacyRatioCandidate(
            List<MemoryClockRatioCandidate> candidates,
            uint ratioOffset,
            uint gearOffset,
            string source)
        {
            if (!TryReadMCHBARPair32(ratioOffset, gearOffset, out var ratioRegister, out var gearRegister))
            {
                return;
            }

            uint rawRatio = (ratioRegister >> 2) & 0x7F;

            if (rawRatio == 0 || rawRatio == 0x7F)
            {
                return;
            }

            int gearMode = (gearRegister & 0x80000000) != 0 ? 2 : 1;
            var ratio    = DecodeIntelMemoryClockRatio(rawRatio, gearMode, ratioRegister);

            candidates.Add(new MemoryClockRatioCandidate(ratio, gearMode, source));
        }

        /// <summary>
        /// Adds skylake X low byte ratio candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private void AddSkylakeXLowByteRatioCandidate(List<MemoryClockRatioCandidate> candidates, uint offset, string source)
        {
            if (!TryReadMCHBAR32(offset, out var value)
             || !TryDecodeSkylakeXLowByteMemoryClockRatio(value, out var ratio))
            {
                return;
            }

            candidates.Add(new MemoryClockRatioCandidate(ratio, null, source));
        }

        /// <summary>
        /// Adds indexed Intel ratio candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="ratioOffset">The ratio offset used by the operation.</param>
        /// <param name="gearOffset">The gear offset used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private void AddIndexedIntelRatioCandidate(
            List<MemoryClockRatioCandidate> candidates,
            uint ratioOffset,
            uint gearOffset,
            string source)
        {
            if (!TryReadMCHBARPair32(ratioOffset, gearOffset, out var ratioRegister, out var gearRegister))
            {
                return;
            }

            uint rawRatio = (ratioRegister >> 2) & 0x7F;

            if (rawRatio == 0 || rawRatio == 0x7F)
            {
                return;
            }

            var gearMode = DecodeIndexedIntelGearMode(gearRegister);
            var ratio    = DecodeIntelMemoryClockRatio(rawRatio, gearMode, ratioRegister);

            candidates.Add(new MemoryClockRatioCandidate(ratio, gearMode, source));
        }

        /// <summary>
        /// Adds byte div 3 candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private void AddByteDiv3Candidate(List<MemoryClockRatioCandidate> candidates, uint offset, string source)
        {
            if (!TryReadMCHBAR32(offset, out var value))
            {
                return;
            }

            uint rawRatio = value & 0xFF;

            if (rawRatio == 0 || rawRatio == 0xFF)
            {
                return;
            }

            int    gearMode = (value & 0x100) != 0 ? 4 : 2;
            double ratio    = gearMode * 0.5 * (rawRatio / 3.0);

            candidates.Add(new MemoryClockRatioCandidate(ratio, gearMode, source));
        }

        /// <summary>
        /// Adds ratio field candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private void AddRatioFieldCandidate(List<MemoryClockRatioCandidate> candidates, uint offset, string source)
        {
            // Controller generations encode the memory ratio and gear flag in the same register. Invalid all-zero and
            // all-one fields are ignored because an inaccessible MCHBAR often reads back with those patterns.
            if (!TryReadMCHBAR32(offset, out var value))
            {
                return;
            }

            uint rawRatio = (value >> 2) & 0x7F;

            if (rawRatio == 0 || rawRatio == 0x7F)
            {
                return;
            }

            int    gearMode = (value & 0x400) != 0 ? 4 : 2;
            double ratio    = gearMode * 0.5 * rawRatio;

            // Gear 2 uses a 4:3 reference-clock relationship for this register format; Gear 4 is already expressed in
            // the scaled domain and must not receive the correction.
            if ((value & 0x400) == 0)
            {
                ratio *= 4.0 / 3.0;
            }

            candidates.Add(new MemoryClockRatioCandidate(ratio, gearMode, source));
        }

        /// <summary>
        /// Adds arrow lake candidate.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        private void AddArrowLakeCandidate(List<MemoryClockRatioCandidate> candidates, uint offset, string source)
        {
            // Arrow Lake moved the ratio and its scale selector into separate fields. Reject unreadable sentinel values
            // before applying any selector-specific multiplier.
            if (!TryReadMCHBAR32(offset, out var value))
            {
                return;
            }

            uint rawRatio = (value >> 12) & 0xFF;

            if (rawRatio == 0 || rawRatio == 0xFF)
            {
                return;
            }

            uint   ratioScale  = (value >> 20) & 0xF;
            double scaledRatio = rawRatio;

            // Only selectors observed in the supported register layout have defined meanings. Treat every other value
            // as an incompatible layout instead of presenting a plausible but incorrect clock.
            if (ratioScale == 1)
            {
                scaledRatio *= 2.0;
            }
            else if (ratioScale == 10)
            {
                scaledRatio *= 4.0 / 3.0;
            }
            else if (ratioScale == 11)
            {
                scaledRatio *= 2.0 / 3.0;
            }
            else if (ratioScale == 12)
            {
                scaledRatio *= 1.0 / 3.0;
            }
            else if (ratioScale != 0)
            {
                return;
            }

            int    gearMode = (value & 0x01000000) != 0 ? 4 : 2;
            double ratio    = gearMode * 0.5 * scaledRatio;

            candidates.Add(new MemoryClockRatioCandidate(ratio, gearMode, source));
        }

        /// <summary>
        /// Reads a 32-bit MCHBAR value using the PCI configuration offsets 0x48 and 0x44 in that order.
        /// </summary>
        /// <param name="offset">The byte offset of the register within MCHBAR.</param>
        /// <param name="value">Receives the register value on success, or zero on failure.</param>
        /// <returns><see langword="true"/> when a register read succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadMCHBAR32(uint offset, out uint value)
        {
            if (TryReadMCHBARForAnyTarget(IntelHostBridgeMchbarRegister, sizeof(uint), offset, out var rawValue)
             || TryReadMCHBARForAnyTarget(0x44, sizeof(uint), offset, out rawValue))
            {
                value = (uint)rawValue;

                return true;
            }

            value = 0;

            return false;
        }

        /// <summary>
        /// Attempts to read MCHBAR for any target.
        /// </summary>
        /// <param name="barRegister">The BAR register used by the operation.</param>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadMCHBARForAnyTarget(byte barRegister, int width, uint offset, out ulong value)
        {
            foreach (var target in EnumerateIntelMchbarTargets())
            {
                if (TryReadMCHBAR(target, barRegister, width, offset, out value))
                {
                    _successfulIntelMchbarTarget = target;

                    return true;
                }
            }

            value = 0;

            return false;
        }

        /// <summary>
        /// Attempts to read MCHBAR pair 32.
        /// </summary>
        /// <param name="firstOffset">The first offset used by the operation.</param>
        /// <param name="secondOffset">The second offset used by the operation.</param>
        /// <param name="firstValue">When this method returns, contains the first value result.</param>
        /// <param name="secondValue">When this method returns, contains the second value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadMCHBARPair32(uint firstOffset, uint secondOffset, out uint firstValue, out uint secondValue)
        {
            // Read both registers through the same target/BAR candidate so a ratio cannot be paired with a gear value
            // from another memory-controller function.
            foreach (var target in EnumerateIntelMchbarTargets())
            {
                // Try each supported BAR register on the current PCI target before moving to another function.
                foreach (var barRegister in s_intelMchbarBarRegisters)
                {
                    if (TryReadMCHBAR(target, barRegister, sizeof(uint), firstOffset, out var firstRaw)
                     && TryReadMCHBAR(target, barRegister, sizeof(uint), secondOffset, out var secondRaw))
                    {
                        _successfulIntelMchbarTarget = target;
                        firstValue                   = (uint)firstRaw;
                        secondValue                  = (uint)secondRaw;

                        return true;
                    }
                }
            }

            firstValue  = 0;
            secondValue = 0;

            return false;
        }

        /// <summary>
        /// Enumerates Intel MCHBAR targets.
        /// </summary>
        /// <returns>The enumerate Intel MCHBAR targets entries.</returns>
        private IEnumerable<IntelMchbarTarget> EnumerateIntelMchbarTargets()
        {
            if (_successfulIntelMchbarTarget.HasValue)
            {
                // Reuse the last successful target first; probing every host-bridge candidate on each refresh is costly.
                yield return _successfulIntelMchbarTarget.Value;
            }

            foreach (var target in GetIntelMchbarTargets())
            {
                if (!_successfulIntelMchbarTarget.HasValue
                 || !target.Equals(_successfulIntelMchbarTarget.Value))
                {
                    yield return target;
                }
            }
        }

        /// <summary>
        /// Retrieves Intel MCHBAR targets.
        /// </summary>
        /// <returns>The requested Intel MCHBAR targets entries.</returns>
        private IReadOnlyList<IntelMchbarTarget> GetIntelMchbarTargets()
        {
            // Cache the merged list: defaults cover known architectures while runtime discovery can
            // add model-specific controller windows without duplicating an address.
            if (_intelMchbarTargets != null)
            {
                return _intelMchbarTargets;
            }

            var targets = new List<IntelMchbarTarget>();

            foreach (var target in s_defaultIntelMchbarTargets)
            {
                AddIntelMchbarTarget(targets, target);
            }

            try
            {
                if (!_access.TryGetSMBusControllers(out var controllers, out _))
                {
                    _intelMchbarTargets = targets;

                    return _intelMchbarTargets;
                }

                foreach (var controller in controllers)
                {
                    if (controller.Type == MemorySMBusControllerType.IntelSkylakeIMC)
                    {
                        AddIntelMchbarTarget(targets, IntelMchbarTarget.FromPciAddress(controller.PCIAddress));
                    }
                }
            }
            catch
            {
            }

            _intelMchbarTargets = targets;

            return _intelMchbarTargets;
        }

        /// <summary>
        /// Adds Intel MCHBAR target.
        /// </summary>
        /// <param name="targets">The targets used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        private static void AddIntelMchbarTarget(List<IntelMchbarTarget> targets, IntelMchbarTarget target)
        {
            if (!targets.Contains(target))
            {
                targets.Add(target);
            }
        }

        /// <summary>
        /// Attempts to read MCHBAR.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="barRegister">The BAR register used by the operation.</param>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadMCHBAR(IntelMchbarTarget target, byte barRegister, int width, uint offset, out ulong value)
        {
            try
            {
                return _access.TryReadIntelMCHBAR(
                    0,
                    target.Bus,
                    target.Device,
                    target.Function,
                    barRegister,
                    (byte)width,
                    offset,
                    out value,
                    out _);
            }
            catch
            {
                value = 0;

                return false;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported processor vendor values.
        /// </summary>
        enum ProcessorVendor
        {
            /// <summary>
            /// Indicates that the processor vendor value could not be determined.
            /// </summary>
            Unknown = 0,

            /// <summary>
            /// Identifies the Intel processor vendor option.
            /// </summary>
            Intel   = 1,

            /// <summary>
            /// Identifies the AMD processor vendor option.
            /// </summary>
            AMD     = 2,
        }

        /// <summary>
        /// Defines the supported Intel memory clock read strategy values.
        /// </summary>
        enum IntelMemoryClockReadStrategy
        {
            /// <summary>
            /// Indicates that no Intel memory clock read strategy option is selected.
            /// </summary>
            None               = 0,

            /// <summary>
            /// Identifies the skylake X timing PCI Intel memory clock read strategy option.
            /// </summary>
            SkylakeXTimingPci  = 1,

            /// <summary>
            /// Identifies the skylake X PCI Intel memory clock read strategy option.
            /// </summary>
            SkylakeXPci        = 2,

            /// <summary>
            /// Identifies the skylake X MCHBAR Intel memory clock read strategy option.
            /// </summary>
            SkylakeXMchbar     = 3,

            /// <summary>
            /// Identifies the generic MCHBAR Intel memory clock read strategy option.
            /// </summary>
            GenericMchbar      = 4,
        }

        /// <summary>
        /// Represents CPU info data.
        /// </summary>
        readonly struct CPUInfo
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="CPUInfo"/> class.
            /// </summary>
            /// <param name="vendor">The detected hardware vendor.</param>
            /// <param name="family">The family used by the operation.</param>
            /// <param name="model">The model used by the operation.</param>
            public CPUInfo(ProcessorVendor vendor, int family, int model)
            {
                Vendor = vendor;
                Family = family;
                Model  = model;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the vendor.
            /// </summary>
            public ProcessorVendor Vendor { get; }

            /// <summary>
            /// Gets the family.
            /// </summary>
            public int Family { get; }

            /// <summary>
            /// Gets the model.
            /// </summary>
            public int Model { get; }

            #endregion
        }

        /// <summary>
        /// Represents AMDPMT clock snapshot data.
        /// </summary>
        readonly struct AMDPMTClockSnapshot
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AMDPMTClockSnapshot"/> class.
            /// </summary>
            /// <param name="memoryClockHz">The memory clock hz used by the operation.</param>
            /// <param name="infinityFabricClockHz">The infinity fabric clock hz used by the operation.</param>
            /// <param name="memoryControllerClockHz">The memory controller clock hz used by the operation.</param>
            /// <param name="source">The source object or buffer from which data is copied.</param>
            public AMDPMTClockSnapshot(
                double? memoryClockHz,
                double? infinityFabricClockHz,
                double? memoryControllerClockHz,
                string source)
            {
                MemoryClockHz           = memoryClockHz;
                InfinityFabricClockHz   = infinityFabricClockHz;
                MemoryControllerClockHz = memoryControllerClockHz;
                Source                  = source ?? string.Empty;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the memory clock hz.
            /// </summary>
            public double? MemoryClockHz { get; }

            /// <summary>
            /// Gets the infinity fabric clock hz.
            /// </summary>
            public double? InfinityFabricClockHz { get; }

            /// <summary>
            /// Gets the memory controller clock hz.
            /// </summary>
            public double? MemoryControllerClockHz { get; }

            /// <summary>
            /// Gets the source.
            /// </summary>
            public string Source { get; }

            #endregion
        }

        /// <summary>
        /// Represents AMD memory clock snapshot data.
        /// </summary>
        readonly struct AMDMemoryClockSnapshot
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AMDMemoryClockSnapshot"/> class.
            /// </summary>
            /// <param name="memoryClockHz">The memory clock hz used by the operation.</param>
            /// <param name="memoryClockRatio">The memory clock ratio used by the operation.</param>
            /// <param name="memoryReferenceClockHz">The memory reference clock hz used by the operation.</param>
            /// <param name="memoryControllerDivisor">The memory controller divisor used by the operation.</param>
            /// <param name="source">The source object or buffer from which data is copied.</param>
            public AMDMemoryClockSnapshot(
                double memoryClockHz,
                double memoryClockRatio,
                double memoryReferenceClockHz,
                double memoryControllerDivisor,
                string source)
            {
                MemoryClockHz           = memoryClockHz;
                MemoryClockRatio        = memoryClockRatio;
                MemoryReferenceClockHz  = memoryReferenceClockHz;
                MemoryControllerDivisor = memoryControllerDivisor;
                Source                  = source ?? string.Empty;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the memory clock hz.
            /// </summary>
            public double MemoryClockHz { get; }

            /// <summary>
            /// Gets the memory clock ratio.
            /// </summary>
            public double MemoryClockRatio { get; }

            /// <summary>
            /// Gets the memory reference clock hz.
            /// </summary>
            public double MemoryReferenceClockHz { get; }

            /// <summary>
            /// Gets the memory controller divisor.
            /// </summary>
            public double MemoryControllerDivisor { get; }

            /// <summary>
            /// Gets the source.
            /// </summary>
            public string Source { get; }

            #endregion
        }

        /// <summary>
        /// Represents memory clock ratio candidate data.
        /// </summary>
        readonly struct MemoryClockRatioCandidate
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MemoryClockRatioCandidate"/> class.
            /// </summary>
            /// <param name="ratio">The ratio used by the operation.</param>
            /// <param name="gearMode">The gear mode used by the operation.</param>
            /// <param name="source">The source object or buffer from which data is copied.</param>
            /// <param name="referenceClockHz">The reference clock hz used by the operation.</param>
            public MemoryClockRatioCandidate(double ratio, int? gearMode, string source, double? referenceClockHz = null)
            {
                Ratio            = ratio;
                GearMode         = gearMode;
                Source           = source ?? string.Empty;
                ReferenceClockHz = referenceClockHz;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the ratio.
            /// </summary>
            public double Ratio { get; }

            /// <summary>
            /// Gets the gear mode.
            /// </summary>
            public int? GearMode { get; }

            /// <summary>
            /// Gets the source.
            /// </summary>
            public string Source { get; }

            /// <summary>
            /// Gets the reference clock hz.
            /// </summary>
            public double? ReferenceClockHz { get; }

            #endregion
        }

        /// <summary>
        /// Represents Intel MCHBAR target data.
        /// </summary>
        readonly struct IntelMchbarTarget : IEquatable<IntelMchbarTarget>
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="IntelMchbarTarget"/> class.
            /// </summary>
            /// <param name="bus">The bus used by the operation.</param>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="function">The function used by the operation.</param>
            public IntelMchbarTarget(byte bus, byte device, byte function)
            {
                Bus      = bus;
                Device   = device;
                Function = function;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the bus.
            /// </summary>
            public byte Bus { get; }

            /// <summary>
            /// Gets the device.
            /// </summary>
            public byte Device { get; }

            /// <summary>
            /// Gets the function.
            /// </summary>
            public byte Function { get; }

            #endregion

            #region Public

            /// <summary>
            /// Processes from PCI address for the Intel MCHBAR target component.
            /// </summary>
            /// <param name="pciAddress">The PCI address used by the operation.</param>
            /// <returns>The value produced by from PCI address.</returns>
            public static IntelMchbarTarget FromPciAddress(uint pciAddress)
            {
                return new IntelMchbarTarget(
                    (byte)((pciAddress >> 8) & 0xFF),
                    (byte)((pciAddress >> 3) & 0x1F),
                    (byte)(pciAddress & 0x07));
            }

            /// <inheritdoc/>
            public bool Equals(IntelMchbarTarget other)
            {
                return Bus == other.Bus
                    && Device == other.Device
                    && Function == other.Function;
            }

            /// <inheritdoc/>
            public override bool Equals(object obj)
            {
                return obj is IntelMchbarTarget other && Equals(other);
            }

            /// <inheritdoc/>
            public override int GetHashCode()
            {
                return (Bus << 16) | (Device << 8) | Function;
            }

            #endregion
        }

        #endregion
    }
}
