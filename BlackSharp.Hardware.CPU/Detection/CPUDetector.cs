// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Numerics;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.CPU.Access;
using BlackSharp.Hardware.CPU.Models;
using System.Globalization;
using System.Text;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.CPU.Detection
{
    /// <summary>
    /// Provides the CPU detector implementation used by the hardware monitoring system.
    /// </summary>
    static class CPUDetector
    {
        #region Public

        /// <summary>
        /// Processes detect for the CPU detector component.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>The detect entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public static IReadOnlyList<CPUIdentity> Detect(ICPUAccess access)
        {
            return Detect(access, null, "/sys");
        }

        /// <summary>
        /// Detects CPU packages from supplied logical processor targets, or enumerates the platform targets.
        /// </summary>
        /// <param name="access">The source of CPU register readings.</param>
        /// <param name="targets">The logical processor targets, or <see langword="null"/> to enumerate them.</param>
        /// <param name="linuxSysfsRoot">The Linux sysfs root, or <see langword="null"/> to omit the sysfs PPIN lookup.</param>
        /// <returns>The identities of the detected CPU packages.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="access"/> is <see langword="null"/>.</exception>
        internal static IReadOnlyList<CPUIdentity> Detect(
            ICPUAccess access,
            IReadOnlyList<CPULogicalProcessorTarget> targets,
            string linuxSysfsRoot)
        {
            if (access == null)
            {
                throw new ArgumentNullException(nameof(access));
            }

            targets ??= EnumerateTargets();

            // Every logical target is queried separately because hybrid processors may expose different core types and feature sets.
            if (targets.Count == 0)
            {
                return Array.Empty<CPUIdentity>();
            }

            var firstTarget = targets[0];

            if (!access.TryExecuteCPUID(firstTarget, 0, 0, out var basic, out _)
             || !access.TryExecuteCPUID(firstTarget, 0x80000000, 0, out var extended, out _)
             || !access.TryExecuteCPUID(firstTarget, 1, 0, out var version, out _))
            {
                return Array.Empty<CPUIdentity>();
            }

            var vendorID    = DecodeVendorID(basic);
            var vendor      = DecodeVendor(vendorID);
            var brand       = DecodeBrand(access, firstTarget, extended.Eax);

            DecodeFamilyModelStepping(version.Eax, out var family, out var model, out var stepping);

            var platformID = ReadPlatformID(access, firstTarget, vendor);
            var brandID    = (int)(version.Ebx & 0xFF);

            var processors = new List<CPULogicalProcessor>(targets.Count);

            // Detect the topology and features of every logical processor target exposed by the platform.
            for (int globalIndex = 0; globalIndex < targets.Count; ++globalIndex)
            {
                var target = targets[globalIndex];

                var processorIndex = PlatformOperatingSystem.IsLinux()
                    ? target.Group * 64 + target.Number
                    : globalIndex;

                var processor = DetectLogicalProcessor(access, target, processorIndex, vendor, basic.Eax, extended.Eax);

                if (processor != null)
                {
                    processors.Add(processor);
                }
            }

            var identities = new List<CPUIdentity>();

            // Consolidate logical processors into package identities with shared features, caches and model data.
            foreach (var package in processors.GroupBy(processor => processor.PackageID).OrderBy(group => group.Key))
            {
                var packageProcessors = package
                    .OrderBy(processor => processor.CoreID     )
                    .ThenBy (processor => processor.ThreadID   )
                    .ThenBy (processor => processor.GlobalIndex)
                    .ToArray();

                var features         = CombineFeatures(packageProcessors, false);
                var commonFeatures   = CombineFeatures(packageProcessors, true );
                var caches           = DetectPackageCaches(access, packageProcessors, vendor, basic.Eax, extended.Eax);
                var ppin             = CPUPPINReader.Read(access, vendor, family, model, basic.Eax, extended.Eax,
                    packageProcessors[0].Target, linuxSysfsRoot);

                var modelInformation = vendor == CPUVendor.Intel
                    ? IntelCPUArchitectureDatabase.Find(version.Eax, platformID)
                    : null;

                identities.Add(new CPUIdentity(
                    vendor,
                    vendorID,
                    brand,
                    version.Eax,
                    family,
                    model,
                    stepping,
                    package.Key,
                    platformID,
                    brandID,
                    ppin,
                    features,
                    commonFeatures,
                    modelInformation,
                    caches,
                    packageProcessors,
                    basic.Eax,
                    extended.Eax));
            }

            return identities;
        }

        /// <summary>
        /// Processes decode family model stepping for the CPU detector component.
        /// </summary>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="family">When this method returns, contains the family result.</param>
        /// <param name="model">When this method returns, contains the model result.</param>
        /// <param name="stepping">When this method returns, contains the stepping result.</param>
        public static void DecodeFamilyModelStepping(uint signature, out int family, out int model, out int stepping)
        {
            stepping = (int)(signature & 0xF);

            // Extract the base and extended family or model fields from the CPUID signature.
            // Combine them according to the vendor's family rules.
            var baseModel      = (int)((signature >>  4) & 0xF );
            var baseFamily     = (int)((signature >>  8) & 0xF );
            var extendedModel  = (int)((signature >> 16) & 0xF );
            var extendedFamily = (int)((signature >> 20) & 0xFF);

            family = baseFamily == 0xF ? baseFamily + extendedFamily : baseFamily;

            model = baseFamily == 0x6 || baseFamily == 0xF
                ? baseModel | (extendedModel << 4)
                : baseModel;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads the online processor list and applies the Linux process affinity.
        /// </summary>
        /// <param name="onlineCpuListPath">The path to the system's list of online processors.</param>
        /// <param name="processStatusPath">The path to the process status file containing the CPU affinity list.</param>
        /// <param name="fallbackProcessorCount">The logical processor count to use if neither list provides a target.</param>
        /// <returns>The logical processor targets in ascending processor index order.</returns>
        internal static List<CPULogicalProcessorTarget> EnumerateLinuxTargets(
            string onlineCpuListPath,
            string processStatusPath,
            int fallbackProcessorCount)
        {
            var processorIndexes = ReadLinuxCpuList(onlineCpuListPath);
            var allowedIndexes   = ReadLinuxAllowedCpuList(processStatusPath);

            if (allowedIndexes.Count > 0)
            {
                processorIndexes = processorIndexes.Count > 0
                    ? processorIndexes.Intersect(allowedIndexes).OrderBy(index => index).ToList()
                    : allowedIndexes;
            }

            if (processorIndexes.Count == 0)
            {
                processorIndexes = Enumerable.Range(0, fallbackProcessorCount).ToList();
            }

            return processorIndexes
                .Where(index => index >= 0 && index < 1024)
                .Distinct()
                .OrderBy(index => index)
                .Select(index => new CPULogicalProcessorTarget((ushort)(index / 64), (ushort)(index % 64)))
                .ToList();
        }

        /// <summary>
        /// Parses Linux CPU list.
        /// </summary>
        /// <param name="value">The value to use for parse Linux CPU list.</param>
        /// <returns>The parsed Linux CPU list entries.</returns>
        internal static IReadOnlyList<int> ParseLinuxCpuList(string value)
        {
            // Expand the sysfs ranges into distinct processor indices. Trim whitespace around the tokens.
            var result = new SortedSet<int>();

            if (string.IsNullOrWhiteSpace(value))
            {
                return result.ToArray();
            }

            // Expand each comma-separated processor index or range into the normalized affinity set.
            foreach (var item in value.Split(','))
            {
                var range = item.Trim().Split('-');

                if (range.Length == 1
                 && int.TryParse(range[0], NumberStyles.None, CultureInfo.InvariantCulture, out var processorIndex)
                 && processorIndex >= 0
                 && processorIndex < 1024)
                {
                    result.Add(processorIndex);
                }
                else if (range.Length == 2
                      && int.TryParse(range[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                      && int.TryParse(range[1], NumberStyles.None, CultureInfo.InvariantCulture, out var last )
                      && first >= 0
                      && first <= last)
                {
                    last = Math.Min(last, 1023);

                    for (var index = first; index <= last; ++index)
                    {
                        result.Add(index);
                    }
                }
            }

            return result.ToArray();
        }

        #endregion

        #region Private

        /// <summary>
        /// Enumerates targets.
        /// </summary>
        /// <returns>The enumerate targets entries.</returns>
        private static List<CPULogicalProcessorTarget> EnumerateTargets()
        {
            if (PlatformOperatingSystem.IsLinux())
            {
                return EnumerateLinuxTargets(
                    "/sys/devices/system/cpu/online",
                    "/proc/self/status",
                    Environment.ProcessorCount);
            }

            var targets = new List<CPULogicalProcessorTarget>();

            var groupCount = Kernel32.GetActiveProcessorGroupCount();

            for (ushort group = 0; group < groupCount; ++group)
            {
                var count = Kernel32.GetActiveProcessorCount(group);

                for (ushort number = 0; number < count && number < 64; ++number)
                {
                    targets.Add(new CPULogicalProcessorTarget(group, number));
                }
            }

            return targets;
        }

        /// <summary>
        /// Reads Linux allowed CPU list from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The Linux allowed CPU list entries read from the underlying device or platform.</returns>
        private static List<int> ReadLinuxAllowedCpuList(string path)
        {
            try
            {
                // Read the process affinity field.
                foreach (var line in File.ReadLines(path))
                {
                    const string Prefix = "Cpus_allowed_list:";

                    if (line.StartsWith(Prefix, StringComparison.Ordinal))
                    {
                        return ParseLinuxCpuList(line.Substring(Prefix.Length)).ToList();
                    }
                }
            }
            catch
            {
                // Fall back to the system-wide online CPU list.
            }

            return new List<int>();
        }

        /// <summary>
        /// Reads Linux CPU list from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The Linux CPU list entries read from the underlying device or platform.</returns>
        private static List<int> ReadLinuxCpuList(string path)
        {
            try
            {
                return ParseLinuxCpuList(File.ReadAllText(path)).ToList();
            }
            catch
            {
                return new List<int>();
            }
        }

        /// <summary>
        /// Detects logical processor.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="globalIndex">The global index used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <returns>The value produced by detect logical processor.</returns>
        private static CPULogicalProcessor DetectLogicalProcessor(
            ICPUAccess access,
            CPULogicalProcessorTarget target,
            int globalIndex,
            CPUVendor vendor,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf)
        {
            if (!access.TryExecuteCPUID(target, 1, 0, out var version, out _))
            {
                return null;
            }

            var features    = DetectFeatures(access, target, maximumBasicLeaf, maximumExtendedLeaf, version);
            var rawCoreType = ReadCoreType(access, target, maximumBasicLeaf);
            var topology    = default(Topology);

            // Prefer the v2 topology leaf, fall back to leaf 0x0B, and use vendor-specific legacy decoding only when needed.
            uint topologyLeaf;

            if (maximumBasicLeaf >= 0x1F)
            {
                topologyLeaf = 0x1F;
            }
            else if (maximumBasicLeaf >= 0x0B)
            {
                topologyLeaf = 0x0B;
            }
            else
            {
                topologyLeaf = 0;
            }

            if (topologyLeaf == 0
             || !TryDecodeExtendedTopology(access, target, topologyLeaf, out topology))
            {
                var amdTopologyAvailable = vendor == CPUVendor.Amd
                                        && maximumExtendedLeaf >= 0x8000001E
                                        && TryDecodeAmdTopology(access, target, maximumExtendedLeaf, version, out topology);

                if (!amdTopologyAvailable)
                {
                    topology = DecodeLegacyTopology(
                        access,
                        target,
                        vendor,
                        maximumBasicLeaf,
                        maximumExtendedLeaf,
                        version,
                        globalIndex);
                }
            }

            return new CPULogicalProcessor(
                target,
                globalIndex,
                topology.X2ApicID,
                topology.PackageID,
                topology.DieID,
                topology.TileID,
                topology.ModuleID,
                topology.NodeID,
                topology.CoreID,
                topology.ThreadID,
                rawCoreType,
                features);
        }

        /// <summary>
        /// Attempts to decode extended topology.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="leaf">The CPUID leaf to query.</param>
        /// <param name="topology">When this method returns, contains the topology result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryDecodeExtendedTopology(
            ICPUAccess access,
            CPULogicalProcessorTarget target,
            uint leaf,
            out Topology topology)
        {
            uint x2ApicID     = 0u;
            int  smtShift     = 0;
            int  coreShift    = 0;
            int  moduleShift  = 0;
            int  tileShift    = 0;
            int  dieShift     = 0;
            int  packageShift = 0;
            bool found        = false;

            // Each topology level contributes a cumulative APIC-ID bit width; EBX == 0 marks the end of the list.
            for (uint subleaf = 0; subleaf < 32; ++subleaf)
            {
                if (!access.TryExecuteCPUID(target, leaf, subleaf, out var registers, out _)
                 || (registers.Ebx & 0xFFFF) == 0)
                {
                    break;
                }

                found    = true;
                x2ApicID = registers.Edx;

                var levelType = (int)((registers.Ecx >> 8) & 0xFF);
                var shift     = (int)(registers.Eax & 0x1F);

                if (shift > packageShift)
                {
                    packageShift = shift;
                }

                switch (levelType)
                {
                    case 1:
                    {
                        smtShift = shift;
                    } break;
                    case 2:
                    {
                        coreShift = shift;
                    } break;
                    case 3:
                    {
                        moduleShift = shift;
                    } break;
                    case 4:
                    {
                        tileShift = shift;
                    } break;
                    case 5:
                    {
                        dieShift = shift;
                    } break;
                }
            }

            if (!found)
            {
                topology = default;

                return false;
            }

            if (coreShift < smtShift)
            {
                coreShift = smtShift;
            }

            if (packageShift < coreShift)
            {
                packageShift = coreShift;
            }

            topology = new Topology
            {
                X2ApicID  = x2ApicID,
                PackageID = packageShift == 0 ? 0 : (int)(x2ApicID >> packageShift),

                DieID    = dieShift    > 0 ? ExtractBits(x2ApicID, GetDomainLowerShift(tileShift, moduleShift, coreShift), packageShift) : -1,
                TileID   = tileShift   > 0 ? ExtractBits(x2ApicID, GetDomainLowerShift(moduleShift, coreShift), packageShift           ) : -1,
                ModuleID = moduleShift > 0 ? ExtractBits(x2ApicID, coreShift, packageShift                                             ) : -1,

                NodeID   = -1,
                CoreID   = ExtractBits(x2ApicID, smtShift, packageShift),
                ThreadID = ExtractBits(x2ApicID, 0, smtShift),
            };

            return true;
        }

        /// <summary>
        /// Attempts to decode AMD topology.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="topology">When this method returns, contains the topology result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryDecodeAmdTopology(
            ICPUAccess access,
            CPULogicalProcessorTarget target,
            uint maximumExtendedLeaf,
            CPUIDRegisters version,
            out Topology topology)
        {
            // Extended leaf 0x8000001E provides AMD's x2APIC, core, and node identifiers. Leaf
            // 0x80000008 refines the package boundary when the processor implements it.
            if (!access.TryExecuteCPUID(target, 0x8000001E, 0, out var registers, out _))
            {
                topology = default;

                return false;
            }

            var x2ApicID       = registers.Eax;
            var threadsPerCore = (int)(((registers.Ebx >> 8) & 0xFF) + 1);
            var threadShift    = CeilingLog2(threadsPerCore);
            var coreID         = (int)(registers.Ebx & 0xFF);
            var nodeID         = (int)(registers.Ecx & 0xFF);
            int packageShift   = 0;

            if (maximumExtendedLeaf >= 0x80000008
             && access.TryExecuteCPUID(target, 0x80000008, 0, out var addressSize, out _))
            {
                packageShift = (int)((addressSize.Ecx >> 12) & 0xF);

                if (packageShift == 0)
                {
                    var logicalProcessors = (int)((addressSize.Ecx & 0xFF) + 1);

                    packageShift = CeilingLog2(logicalProcessors);
                }
            }

            if (packageShift == 0)
            {
                var logicalProcessors = (int)((version.Ebx >> 16) & 0xFF);

                packageShift = CeilingLog2(Math.Max(logicalProcessors, 1));
            }

            topology = new Topology
            {
                X2ApicID  = x2ApicID,
                PackageID = packageShift == 0 ? 0 : (int)(x2ApicID >> packageShift),
                DieID     = -1,
                TileID    = -1,
                ModuleID  = -1,
                NodeID    = nodeID,
                CoreID    = coreID,
                ThreadID  = ExtractBits(x2ApicID, 0, threadShift),
            };

            return true;
        }

        /// <summary>
        /// Processes decode legacy topology for the CPU detector component.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="globalIndex">The global index used by the operation.</param>
        /// <returns>The value produced by decode legacy topology.</returns>
        private static Topology DecodeLegacyTopology(
            ICPUAccess access,
            CPULogicalProcessorTarget target,
            CPUVendor vendor,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf,
            CPUIDRegisters version,
            int globalIndex)
        {
            // Legacy topology derives core counts from vendor-specific leaves, then reconstructs
            // thread/core/package masks from the logical-processor count reported by CPUID.1.
            var x2ApicID          = version.Ebx >> 24;
            var logicalProcessors = Math.Max((int)((version.Ebx >> 16) & 0xFF), 1);
            int cores             = 1;

            if (vendor == CPUVendor.Intel
             && maximumBasicLeaf >= 4
             && access.TryExecuteCPUID(target, 4, 0, out var deterministicCache, out _))
            {
                cores = (int)(((deterministicCache.Eax >> 26) & 0x3F) + 1);
            }
            else if (vendor == CPUVendor.Amd
                  && maximumExtendedLeaf >= 0x80000008
                  && access.TryExecuteCPUID(target, 0x80000008, 0, out var addressSize, out _))
            {
                cores = (int)((addressSize.Ecx & 0xFF) + 1);
            }

            cores = MathEx.Clamp(cores, 1, Math.Max(1, logicalProcessors));

            var threadsPerCore = Math.Max(logicalProcessors / cores, 1);
            var threadShift    = CeilingLog2(threadsPerCore);
            var packageShift   = CeilingLog2(logicalProcessors);

            if (x2ApicID == 0 && globalIndex != 0)
            {
                x2ApicID = unchecked((uint)globalIndex);
            }

            return new Topology
            {
                X2ApicID  = x2ApicID,
                PackageID = packageShift == 0 ? 0 : (int)(x2ApicID >> packageShift),
                DieID     = -1,
                TileID    = -1,
                ModuleID  = -1,
                NodeID    = -1,
                CoreID    = ExtractBits(x2ApicID, threadShift, packageShift),
                ThreadID  = ExtractBits(x2ApicID, 0, threadShift),
            };
        }

        /// <summary>
        /// Detects features.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <returns>The value produced by detect features.</returns>
        private static CPUFeature DetectFeatures(
            ICPUAccess access,
            CPULogicalProcessorTarget target,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf,
            CPUIDRegisters version)
        {
            var result = CPUFeature.None;

            // CPUID leaf 1 contains the architectural baseline shared by both Intel and AMD processors.
            if ((version.Edx & (1u <<  0)) != 0) result |= CPUFeature.Fpu;
            if ((version.Edx & (1u <<  4)) != 0) result |= CPUFeature.TimestampCounter;
            if ((version.Edx & (1u <<  5)) != 0) result |= CPUFeature.Msr;
            if ((version.Edx & (1u <<  9)) != 0) result |= CPUFeature.Apic;
            if ((version.Edx & (1u << 19)) != 0) result |= CPUFeature.CacheLineFlush;
            if ((version.Edx & (1u << 23)) != 0) result |= CPUFeature.Mmx;
            if ((version.Edx & (1u << 25)) != 0) result |= CPUFeature.Sse;
            if ((version.Edx & (1u << 26)) != 0) result |= CPUFeature.Sse2;
            if ((version.Edx & (1u << 28)) != 0) result |= CPUFeature.HyperThreading;

            if ((version.Ecx & (1u <<  0)) != 0) result |= CPUFeature.Sse3;
            if ((version.Ecx & (1u <<  1)) != 0) result |= CPUFeature.CarrylessMultiplication;
            if ((version.Ecx & (1u <<  5)) != 0) result |= CPUFeature.Vmx;
            if ((version.Ecx & (1u <<  9)) != 0) result |= CPUFeature.Ssse3;
            if ((version.Ecx & (1u << 12)) != 0) result |= CPUFeature.Fma;
            if ((version.Ecx & (1u << 19)) != 0) result |= CPUFeature.Sse41;
            if ((version.Ecx & (1u << 20)) != 0) result |= CPUFeature.Sse42;
            if ((version.Ecx & (1u << 21)) != 0) result |= CPUFeature.X2Apic;
            if ((version.Ecx & (1u << 22)) != 0) result |= CPUFeature.Movbe;
            if ((version.Ecx & (1u << 23)) != 0) result |= CPUFeature.PopulationCount;
            if ((version.Ecx & (1u << 24)) != 0) result |= CPUFeature.TscDeadline;
            if ((version.Ecx & (1u << 25)) != 0) result |= CPUFeature.Aes;
            if ((version.Ecx & (1u << 26)) != 0) result |= CPUFeature.Xsave;
            if ((version.Ecx & (1u << 27)) != 0) result |= CPUFeature.Osxsave;
            if ((version.Ecx & (1u << 28)) != 0) result |= CPUFeature.Avx;
            if ((version.Ecx & (1u << 29)) != 0) result |= CPUFeature.F16c;
            if ((version.Ecx & (1u << 30)) != 0) result |= CPUFeature.Rdrand;

            if (maximumBasicLeaf >= 6
             && access.TryExecuteCPUID(target, 6, 0, out var thermal, out _))
            {
                if ((thermal.Eax & (1u <<  0)) != 0) result |= CPUFeature.DigitalThermalSensor;
                if ((thermal.Eax & (1u <<  1)) != 0) result |= CPUFeature.TurboBoost;
                if ((thermal.Eax & (1u <<  6)) != 0) result |= CPUFeature.PackageThermalManagement;
                if ((thermal.Eax & (1u <<  7)) != 0) result |= CPUFeature.HardwarePStates;
                if ((thermal.Eax & (1u << 19)) != 0) result |= CPUFeature.HardwareFeedbackInterface;

                if ((thermal.Ecx & (1u <<  0)) != 0) result |= CPUFeature.AperfMperf;
                if ((thermal.Ecx & (1u <<  3)) != 0) result |= CPUFeature.EnergyPerformanceBias;
            }

            if (maximumBasicLeaf >= 7
             && access.TryExecuteCPUID(target, 7, 0, out var structured, out _))
            {
                if ((structured.Ebx & (1u <<  0)) != 0) result |= CPUFeature.Fsgsbase;
                if ((structured.Ebx & (1u <<  2)) != 0) result |= CPUFeature.Sgx;
                if ((structured.Ebx & (1u <<  3)) != 0) result |= CPUFeature.Bmi1;
                if ((structured.Ebx & (1u <<  5)) != 0) result |= CPUFeature.Avx2;
                if ((structured.Ebx & (1u <<  7)) != 0) result |= CPUFeature.Smep;
                if ((structured.Ebx & (1u <<  8)) != 0) result |= CPUFeature.Bmi2;
                if ((structured.Ebx & (1u << 12)) != 0) result |= CPUFeature.ResourceDirectorMonitoring;
                if ((structured.Ebx & (1u << 15)) != 0) result |= CPUFeature.ResourceDirectorAllocation;
                if ((structured.Ebx & (1u << 16)) != 0) result |= CPUFeature.Avx512F;
                if ((structured.Ebx & (1u << 17)) != 0) result |= CPUFeature.Avx512DQ;
                if ((structured.Ebx & (1u << 18)) != 0) result |= CPUFeature.Rdseed;
                if ((structured.Ebx & (1u << 19)) != 0) result |= CPUFeature.Adx;
                if ((structured.Ebx & (1u << 20)) != 0) result |= CPUFeature.Smap;
                if ((structured.Ebx & (1u << 23)) != 0) result |= CPUFeature.CacheLineFlushOptimized;
                if ((structured.Ebx & (1u << 24)) != 0) result |= CPUFeature.CacheLineWriteBack;
                if ((structured.Ebx & (1u << 28)) != 0) result |= CPUFeature.Avx512CD;
                if ((structured.Ebx & (1u << 29)) != 0) result |= CPUFeature.Sha;
                if ((structured.Ebx & (1u << 30)) != 0) result |= CPUFeature.Avx512BW;
                if ((structured.Ebx & (1u << 31)) != 0) result |= CPUFeature.Avx512VL;

                if ((structured.Edx & (1u << 15)) != 0) result |= CPUFeature.Hybrid;

                if (structured.Eax >= 1
                 && access.TryExecuteCPUID(target, 7, 1, out var structuredSubleaf, out _))
                {
                    if ((structuredSubleaf.Eax & (1u << 4)) != 0) result |= CPUFeature.AvxVnni;
                }
            }

            if (maximumExtendedLeaf >= 0x80000001
             && access.TryExecuteCPUID(target, 0x80000001, 0, out var extendedFeatures, out _))
            {
                if ((extendedFeatures.Ecx & (1u <<  1)) != 0) result |= CPUFeature.CmpLegacy;
                if ((extendedFeatures.Ecx & (1u <<  2)) != 0) result |= CPUFeature.Svm;
                if ((extendedFeatures.Ecx & (1u <<  5)) != 0) result |= CPUFeature.Lzcnt;
                if ((extendedFeatures.Ecx & (1u << 22)) != 0) result |= CPUFeature.TopologyExtensions;

                if ((extendedFeatures.Edx & (1u << 20)) != 0) result |= CPUFeature.NoExecute;
                if ((extendedFeatures.Edx & (1u << 27)) != 0) result |= CPUFeature.Rdtscp;
                if ((extendedFeatures.Edx & (1u << 29)) != 0) result |= CPUFeature.LongMode;
            }

            if (maximumExtendedLeaf >= 0x80000007
             && access.TryExecuteCPUID(target, 0x80000007, 0, out var advancedPower, out _))
            {
                if ((advancedPower.Edx & (1u << 8)) != 0) result |= CPUFeature.InvariantTimestampCounter;
            }

            if (maximumExtendedLeaf >= 0x8000001F
             && access.TryExecuteCPUID(target, 0x8000001F, 0, out var memoryEncryption, out _))
            {
                if ((memoryEncryption.Eax & (1u << 0)) != 0) result |= CPUFeature.SecureMemoryEncryption;
                if ((memoryEncryption.Eax & (1u << 1)) != 0) result |= CPUFeature.SecureEncryptedVirtualization;
            }

            return result;
        }

        /// <summary>
        /// Detects package caches.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="processors">The processors used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <returns>The detect package caches entries.</returns>
        private static IReadOnlyList<CPUCacheInfo> DetectPackageCaches(
            ICPUAccess access,
            IReadOnlyList<CPULogicalProcessor> processors,
            CPUVendor vendor,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf)
        {
            var result = new List<CPUCacheInfo>();

            // Query one logical processor per core type. Hybrid processors can report different cache layouts.
            foreach (var coreType in processors
                .GroupBy(processor => processor.RawCoreType)
                .OrderBy(group => group.Key))
            {
                var processor = coreType.First();

                result.AddRange(DetectCaches(
                    access,
                    processor.Target,
                    vendor,
                    maximumBasicLeaf,
                    maximumExtendedLeaf,
                    processor.RawCoreType));
            }

            return result
                .OrderBy(cache => cache.RawCoreType)
                .ThenBy(cache => cache.Level)
                .ThenBy(cache => cache.Type)
                .ToArray();
        }

        /// <summary>
        /// Detects caches.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <param name="rawCoreType">The raw core type used by the operation.</param>
        /// <returns>The detect caches entries.</returns>
        private static IReadOnlyList<CPUCacheInfo> DetectCaches(
            ICPUAccess access,
            CPULogicalProcessorTarget target,
            CPUVendor vendor,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf,
            byte rawCoreType)
        {
            uint leaf;

            // Use extended leaf 0x8000001D for AMD when available. Otherwise use basic leaf 4.
            if (vendor == CPUVendor.Amd && maximumExtendedLeaf >= 0x8000001D)
            {
                leaf = 0x8000001D;
            }
            else if (maximumBasicLeaf >= 4)
            {
                leaf = 4;
            }
            else
            {
                leaf = 0;
            }

            if (leaf == 0)
            {
                return Array.Empty<CPUCacheInfo>();
            }

            var result = new List<CPUCacheInfo>();

            // Cache descriptors are enumerated by subleaf until CPUID reports cache type zero.
            for (uint subleaf = 0; subleaf < 32; ++subleaf)
            {
                if (!access.TryExecuteCPUID(target, leaf, subleaf, out var registers, out _))
                {
                    break;
                }

                var typeValue = (int)(registers.Eax & 0x1F);

                if (typeValue == 0)
                {
                    break;
                }

                CPUCacheType type;

                if (typeValue == 1)
                {
                    type = CPUCacheType.Data;
                }
                else if (typeValue == 2)
                {
                    type = CPUCacheType.Instruction;
                }
                else if (typeValue == 3)
                {
                    type = CPUCacheType.Unified;
                }
                else
                {
                    type = CPUCacheType.Unknown;
                }

                var level       = (int  ) ((registers.Eax >>  5) & 0x7       );
                var sharedCount = (int  )(((registers.Eax >> 14) & 0xFFF) + 1);

                var lineSize    = (ulong) ((registers.Ebx        & 0xFFF) + 1);
                var partitions  = (ulong)(((registers.Ebx >> 12) & 0x3FF) + 1);
                var ways        = (ulong)(((registers.Ebx >> 22) & 0x3FF) + 1);

                var sets        = (ulong)   registers.Ecx + 1;

                if (!TryMultiply(lineSize, partitions, out var size)
                 || !TryMultiply(size, ways, out size)
                 || !TryMultiply(size, sets, out size)
                 || size     > long.MaxValue
                 || lineSize > int.MaxValue
                 || ways     > int.MaxValue
                 || sets     > int.MaxValue)
                {
                    continue;
                }

                result.Add(new CPUCacheInfo(
                    level,
                    type,
                    (long)size,
                    (int)lineSize,
                    (int)ways,
                    (int)sets,
                    sharedCount,
                    rawCoreType));
            }

            return result;
        }

        /// <summary>
        /// Processes combine features for the CPU detector component.
        /// </summary>
        /// <param name="processors">The processors used by the operation.</param>
        /// <param name="common">The common used by the operation.</param>
        /// <returns>The value produced by combine features.</returns>
        private static CPUFeature CombineFeatures(IReadOnlyList<CPULogicalProcessor> processors, bool common)
        {
            if (processors.Count == 0)
            {
                return CPUFeature.None;
            }

            var result = common ? processors[0].Features : CPUFeature.None;

            // Intersection describes features safe to use on every logical processor; union preserves everything
            // exposed anywhere in a heterogeneous package for reporting purposes.
            for (var index = common ? 1 : 0; index < processors.Count; ++index)
            {
                result = common
                    ? result & processors[index].Features
                    : result | processors[index].Features;
            }

            return result;
        }

        /// <summary>
        /// Reads core type from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <returns>The core type value read from the underlying device or platform.</returns>
        private static byte ReadCoreType(ICPUAccess access, CPULogicalProcessorTarget target, uint maximumBasicLeaf)
        {
            if (maximumBasicLeaf >= 0x1A
             && access.TryExecuteCPUID(target, 0x1A, 0, out var hybrid, out _))
            {
                return (byte)(hybrid.Eax >> 24);
            }

            return 0;
        }

        /// <summary>
        /// Reads platform ID from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The platform ID value read from the underlying device or platform.</returns>
        private static int ReadPlatformID(ICPUAccess access, CPULogicalProcessorTarget target, CPUVendor vendor)
        {
            if (vendor == CPUVendor.Intel
             && access.TryReadMSR(target, 0x17, out var value, out _))
            {
                return (int)((value >> 50) & 0x7);
            }

            return -1;
        }

        /// <summary>
        /// Processes decode vendor ID for the CPU detector component.
        /// </summary>
        /// <param name="registers">The registers used by the operation.</param>
        /// <returns>The value produced by decode vendor ID.</returns>
        private static string DecodeVendorID(CPUIDRegisters registers)
        {
            var bytes = new byte[12];

            Buffer.BlockCopy(BitConverter.GetBytes(registers.Ebx), 0, bytes, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(registers.Edx), 0, bytes, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(registers.Ecx), 0, bytes, 8, 4);

            return Encoding.ASCII.GetString(bytes).TrimEnd('\0', ' ');
        }

        /// <summary>
        /// Processes decode vendor for the CPU detector component.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <returns>The value produced by decode vendor.</returns>
        private static CPUVendor DecodeVendor(string vendorID)
        {
            if (string.Equals(vendorID, "GenuineIntel", StringComparison.Ordinal))
            {
                return CPUVendor.Intel;
            }

            if (string.Equals(vendorID, "AuthenticAMD", StringComparison.Ordinal))
            {
                return CPUVendor.Amd;
            }

            return CPUVendor.Unknown;
        }

        /// <summary>
        /// Processes decode brand for the CPU detector component.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        /// <returns>The value produced by decode brand.</returns>
        private static string DecodeBrand(ICPUAccess access, CPULogicalProcessorTarget target, uint maximumExtendedLeaf)
        {
            if (maximumExtendedLeaf < 0x80000004)
            {
                return string.Empty;
            }

            var bytes = new byte[48];

            // Concatenate the three extended CPUID leaves that encode the processor brand string.
            for (uint leaf = 0x80000002; leaf <= 0x80000004; ++leaf)
            {
                if (!access.TryExecuteCPUID(target, leaf, 0, out var registers, out _))
                {
                    return string.Empty;
                }

                var offset = (int)(leaf - 0x80000002) * 16;

                Buffer.BlockCopy(BitConverter.GetBytes(registers.Eax), 0, bytes, offset     , 4);
                Buffer.BlockCopy(BitConverter.GetBytes(registers.Ebx), 0, bytes, offset + 4 , 4);
                Buffer.BlockCopy(BitConverter.GetBytes(registers.Ecx), 0, bytes, offset + 8 , 4);
                Buffer.BlockCopy(BitConverter.GetBytes(registers.Edx), 0, bytes, offset + 12, 4);
            }

            return string.Join(
                " ",
                Encoding.ASCII.GetString(bytes)
                    .TrimEnd('\0', ' ')
                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>
        /// Retrieves domain lower shift.
        /// </summary>
        /// <param name="shifts">The shifts used by the operation.</param>
        /// <returns>The requested domain lower shift.</returns>
        private static int GetDomainLowerShift(params int[] shifts)
        {
            for (int index = 0; index < shifts.Length; ++index)
            {
                if (shifts[index] > 0)
                {
                    return shifts[index];
                }
            }

            return 0;
        }

        /// <summary>
        /// Processes extract bits for the CPU detector component.
        /// </summary>
        /// <param name="value">The value to use for extract bits.</param>
        /// <param name="lowerShift">The lower shift used by the operation.</param>
        /// <param name="upperShift">The upper shift used by the operation.</param>
        /// <returns>The value produced by extract bits.</returns>
        private static int ExtractBits(uint value, int lowerShift, int upperShift)
        {
            if (upperShift <= lowerShift)
            {
                return 0;
            }

            var width   = upperShift - lowerShift;
            var shifted = value >> lowerShift;

            if (width >= 32)
            {
                // Shifting a 32-bit one by 32 would wrap the shift count, so the full-width case bypasses the mask.
                return unchecked((int)shifted);
            }

            var mask = (1u << width) - 1;

            return (int)(shifted & mask);
        }

        /// <summary>
        /// Attempts to multiply.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <param name="result">When this method returns, contains the result result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryMultiply(ulong left, ulong right, out ulong result)
        {
            if (left != 0 && right > ulong.MaxValue / left)
            {
                result = 0;

                return false;
            }

            result = left * right;

            return true;
        }

        /// <summary>
        /// Processes ceiling log 2 for the CPU detector component.
        /// </summary>
        /// <param name="value">The value to use for ceiling log 2.</param>
        /// <returns>The value produced by ceiling log 2.</returns>
        private static int CeilingLog2(int value)
        {
            if (value <= 1)
            {
                return 0;
            }

            int result  = 0;
            var current = value - 1;

            // Count the bits of value minus one to compute the rounded-up base-two exponent.
            while (current > 0)
            {
                current >>= 1;
                ++result;
            }

            return result;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents topology data.
        /// </summary>
        struct Topology
        {
            #region Fields

            /// <summary>
            /// Carries the X 2 apic ID value exchanged with the native API.
            /// </summary>
            public uint X2ApicID;

            /// <summary>
            /// Carries the package ID value exchanged with the native API.
            /// </summary>
            public int  PackageID;

            /// <summary>
            /// Carries the die ID value exchanged with the native API.
            /// </summary>
            public int  DieID;

            /// <summary>
            /// Carries the tile ID value exchanged with the native API.
            /// </summary>
            public int  TileID;

            /// <summary>
            /// Carries the module ID value exchanged with the native API.
            /// </summary>
            public int  ModuleID;

            /// <summary>
            /// Carries the node ID value exchanged with the native API.
            /// </summary>
            public int  NodeID;

            /// <summary>
            /// Carries the core ID value exchanged with the native API.
            /// </summary>
            public int  CoreID;

            /// <summary>
            /// Carries the thread ID value exchanged with the native API.
            /// </summary>
            public int  ThreadID;

            #endregion
        }

        #endregion
    }
}
