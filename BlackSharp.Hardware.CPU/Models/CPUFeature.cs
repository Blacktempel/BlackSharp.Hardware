// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Defines the supported CPU feature values.
    /// </summary>
    [Flags]
    public enum CPUFeature : ulong
    {
        /// <summary>
        /// Indicates that no CPU feature option is selected.
        /// </summary>
        None                          = 0,

        /// <summary>
        /// Identifies the fpu CPU feature option.
        /// </summary>
        Fpu                           = 1UL << 0,

        /// <summary>
        /// Identifies the timestamp counter CPU feature option.
        /// </summary>
        TimestampCounter              = 1UL << 1,

        /// <summary>
        /// Identifies the MSR CPU feature option.
        /// </summary>
        Msr                           = 1UL << 2,

        /// <summary>
        /// Identifies the apic CPU feature option.
        /// </summary>
        Apic                          = 1UL << 3,

        /// <summary>
        /// Identifies the mmx CPU feature option.
        /// </summary>
        Mmx                           = 1UL << 4,

        /// <summary>
        /// Identifies the sse CPU feature option.
        /// </summary>
        Sse                           = 1UL << 5,

        /// <summary>
        /// Identifies the sse 2 CPU feature option.
        /// </summary>
        Sse2                          = 1UL << 6,

        /// <summary>
        /// Identifies the SSE3 CPU feature.
        /// </summary>
        Sse3                          = 1UL << 7,

        /// <summary>
        /// Identifies the SSSE3 CPU feature.
        /// </summary>
        Ssse3                         = 1UL << 8,

        /// <summary>
        /// Identifies the SSE4.1 CPU feature.
        /// </summary>
        Sse41                         = 1UL << 9,

        /// <summary>
        /// Identifies the SSE4.2 CPU feature.
        /// </summary>
        Sse42                         = 1UL << 10,

        /// <summary>
        /// Identifies the aes CPU feature option.
        /// </summary>
        Aes                           = 1UL << 11,

        /// <summary>
        /// Identifies the avx CPU feature option.
        /// </summary>
        Avx                           = 1UL << 12,

        /// <summary>
        /// Identifies the AVX2 CPU feature.
        /// </summary>
        Avx2                          = 1UL << 13,

        /// <summary>
        /// Identifies the AVX-512F CPU feature.
        /// </summary>
        Avx512F                       = 1UL << 14,

        /// <summary>
        /// Identifies the fma CPU feature option.
        /// </summary>
        Fma                           = 1UL << 15,

        /// <summary>
        /// Identifies the BMI1 CPU feature.
        /// </summary>
        Bmi1                          = 1UL << 16,

        /// <summary>
        /// Identifies the BMI2 CPU feature.
        /// </summary>
        Bmi2                          = 1UL << 17,

        /// <summary>
        /// Identifies the sha CPU feature option.
        /// </summary>
        Sha                           = 1UL << 18,

        /// <summary>
        /// Identifies the vmx CPU feature option.
        /// </summary>
        Vmx                           = 1UL << 19,

        /// <summary>
        /// Identifies the svm CPU feature option.
        /// </summary>
        Svm                           = 1UL << 20,

        /// <summary>
        /// Identifies the X 2 apic CPU feature option.
        /// </summary>
        X2Apic                        = 1UL << 21,

        /// <summary>
        /// Identifies the hyper threading CPU feature option.
        /// </summary>
        HyperThreading                = 1UL << 22,

        /// <summary>
        /// Identifies the rdrand CPU feature option.
        /// </summary>
        Rdrand                        = 1UL << 23,

        /// <summary>
        /// Identifies the rdseed CPU feature option.
        /// </summary>
        Rdseed                        = 1UL << 24,

        /// <summary>
        /// Identifies the adx CPU feature option.
        /// </summary>
        Adx                           = 1UL << 25,

        /// <summary>
        /// Identifies the invariant timestamp counter CPU feature option.
        /// </summary>
        InvariantTimestampCounter     = 1UL << 26,

        /// <summary>
        /// Identifies the APERF MPERF CPU feature option.
        /// </summary>
        AperfMperf                    = 1UL << 27,

        /// <summary>
        /// Identifies the digital thermal sensor CPU feature option.
        /// </summary>
        DigitalThermalSensor          = 1UL << 28,

        /// <summary>
        /// Identifies the package thermal management CPU feature option.
        /// </summary>
        PackageThermalManagement      = 1UL << 29,

        /// <summary>
        /// Identifies the hybrid CPU feature option.
        /// </summary>
        Hybrid                        = 1UL << 30,

        /// <summary>
        /// Identifies the hardware P states CPU feature option.
        /// </summary>
        HardwarePStates               = 1UL << 31,

        /// <summary>
        /// Identifies the secure memory encryption CPU feature option.
        /// </summary>
        SecureMemoryEncryption        = 1UL << 32,

        /// <summary>
        /// Identifies the secure encrypted virtualization CPU feature option.
        /// </summary>
        SecureEncryptedVirtualization = 1UL << 33,

        /// <summary>
        /// Identifies the cache line flush CPU feature option.
        /// </summary>
        CacheLineFlush                = 1UL << 34,

        /// <summary>
        /// Identifies the carryless multiplication CPU feature option.
        /// </summary>
        CarrylessMultiplication       = 1UL << 35,

        /// <summary>
        /// Identifies the population count CPU feature option.
        /// </summary>
        PopulationCount               = 1UL << 36,

        /// <summary>
        /// Identifies the xsave CPU feature option.
        /// </summary>
        Xsave                         = 1UL << 37,

        /// <summary>
        /// Identifies the osxsave CPU feature option.
        /// </summary>
        Osxsave                       = 1UL << 38,

        /// <summary>
        /// Identifies the F 1 CPU feature option.
        /// </summary>
        F16c                          = 1UL << 39,

        /// <summary>
        /// Identifies the movbe CPU feature option.
        /// </summary>
        Movbe                         = 1UL << 40,

        /// <summary>
        /// Identifies the tsc deadline CPU feature option.
        /// </summary>
        TscDeadline                   = 1UL << 41,

        /// <summary>
        /// Identifies the fsgsbase CPU feature option.
        /// </summary>
        Fsgsbase                      = 1UL << 42,

        /// <summary>
        /// Identifies the smep CPU feature option.
        /// </summary>
        Smep                          = 1UL << 43,

        /// <summary>
        /// Identifies the smap CPU feature option.
        /// </summary>
        Smap                          = 1UL << 44,

        /// <summary>
        /// Identifies the cache line flush optimized CPU feature option.
        /// </summary>
        CacheLineFlushOptimized       = 1UL << 45,

        /// <summary>
        /// Identifies the cache line write back CPU feature option.
        /// </summary>
        CacheLineWriteBack            = 1UL << 46,

        /// <summary>
        /// Identifies the AVX-512DQ CPU feature.
        /// </summary>
        Avx512DQ                      = 1UL << 47,

        /// <summary>
        /// Identifies the AVX-512CD CPU feature.
        /// </summary>
        Avx512CD                      = 1UL << 48,

        /// <summary>
        /// Identifies the AVX-512BW CPU feature.
        /// </summary>
        Avx512BW                      = 1UL << 49,

        /// <summary>
        /// Identifies the AVX-512VL CPU feature.
        /// </summary>
        Avx512VL                      = 1UL << 50,

        /// <summary>
        /// Identifies the avx vnni CPU feature option.
        /// </summary>
        AvxVnni                       = 1UL << 51,

        /// <summary>
        /// Identifies the sgx CPU feature option.
        /// </summary>
        Sgx                           = 1UL << 52,

        /// <summary>
        /// Identifies the resource director monitoring CPU feature option.
        /// </summary>
        ResourceDirectorMonitoring    = 1UL << 53,

        /// <summary>
        /// Identifies the resource director allocation CPU feature option.
        /// </summary>
        ResourceDirectorAllocation    = 1UL << 54,

        /// <summary>
        /// Identifies the turbo boost CPU feature option.
        /// </summary>
        TurboBoost                    = 1UL << 55,

        /// <summary>
        /// Identifies the energy performance bias CPU feature option.
        /// </summary>
        EnergyPerformanceBias         = 1UL << 56,

        /// <summary>
        /// Identifies the hardware feedback interface CPU feature option.
        /// </summary>
        HardwareFeedbackInterface     = 1UL << 57,

        /// <summary>
        /// Identifies the no execute CPU feature option.
        /// </summary>
        NoExecute                     = 1UL << 58,

        /// <summary>
        /// Identifies the rdtscp CPU feature option.
        /// </summary>
        Rdtscp                        = 1UL << 59,

        /// <summary>
        /// Identifies the long mode CPU feature option.
        /// </summary>
        LongMode                      = 1UL << 60,

        /// <summary>
        /// Identifies the lzcnt CPU feature option.
        /// </summary>
        Lzcnt                         = 1UL << 61,

        /// <summary>
        /// Identifies the topology extensions CPU feature option.
        /// </summary>
        TopologyExtensions            = 1UL << 62,

        /// <summary>
        /// Identifies the cmp legacy CPU feature option.
        /// </summary>
        CmpLegacy                     = 1UL << 63,
    }
}
