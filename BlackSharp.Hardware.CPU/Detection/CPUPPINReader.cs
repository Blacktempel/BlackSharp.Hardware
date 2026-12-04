// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.CPU.Access;
using BlackSharp.Hardware.CPU.Models;
using System.Globalization;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.CPU.Detection
{
    /// <summary>
    /// Reads the protected processor inventory number of a physical CPU package.
    /// </summary>
    internal static class CPUPPINReader
    {
        #region Constants

        /// <summary>
        /// Defines the number of logical processors represented by one processor group.
        /// </summary>
        private const int ProcessorsPerGroup = 64;

        /// <summary>
        /// Identifies the AMD extended CPUID leaf containing PPIN support.
        /// </summary>
        private const uint AmdExtendedFeaturesLeaf = 0x80000008;

        /// <summary>
        /// Identifies the AMD PPIN capability bit in the extended feature leaf's EBX register.
        /// </summary>
        private const int AmdPPINFeatureBit = 23;

        /// <summary>
        /// Identifies the Intel structured feature CPUID leaf.
        /// </summary>
        private const uint IntelStructuredFeaturesLeaf = 7;

        /// <summary>
        /// Identifies the Intel PPIN feature subleaf.
        /// </summary>
        private const uint IntelPPINFeatureSubleaf = 1;

        /// <summary>
        /// Selects the Intel PPIN capability bit in the feature subleaf's EBX register.
        /// </summary>
        private const uint IntelPPINFeatureMask = 1u;

        /// <summary>
        /// Identifies the Intel CPU family containing the older PPIN-capable server models.
        /// </summary>
        private const int IntelFamily6 = 6;

        /// <summary>
        /// Identifies the Ivy Bridge-X CPU model.
        /// </summary>
        private const int IntelModelIvyBridgeX = 0x3E;

        /// <summary>
        /// Identifies the Haswell-X CPU model.
        /// </summary>
        private const int IntelModelHaswellX = 0x3F;

        /// <summary>
        /// Identifies the Broadwell-X CPU model.
        /// </summary>
        private const int IntelModelBroadwellX = 0x4F;

        /// <summary>
        /// Identifies the Skylake-X CPU model.
        /// </summary>
        private const int IntelModelSkylakeX = 0x55;

        /// <summary>
        /// Identifies the Broadwell-D CPU model.
        /// </summary>
        private const int IntelModelBroadwellD = 0x56;

        /// <summary>
        /// Identifies the Xeon Phi Knights Landing CPU model.
        /// </summary>
        private const int IntelModelXeonPhiKNL = 0x57;

        /// <summary>
        /// Identifies the Ice Lake-X CPU model.
        /// </summary>
        private const int IntelModelIceLakeX = 0x6A;

        /// <summary>
        /// Identifies the Ice Lake-D CPU model.
        /// </summary>
        private const int IntelModelIceLakeD = 0x6C;

        /// <summary>
        /// Identifies the Xeon Phi Knights Mill CPU model.
        /// </summary>
        private const int IntelModelXeonPhiKNM = 0x85;

        /// <summary>
        /// Identifies the Sapphire Rapids-X CPU model.
        /// </summary>
        private const int IntelModelSapphireRapidsX = 0x8F;

        /// <summary>
        /// Identifies the Emerald Rapids-X CPU model.
        /// </summary>
        private const int IntelModelEmeraldRapidsX = 0xCF;

        /// <summary>
        /// Identifies Intel's PPIN control MSR.
        /// </summary>
        private const uint IntelPPINControlMSR = 0x0000004E;

        /// <summary>
        /// Identifies Intel's PPIN value MSR.
        /// </summary>
        private const uint IntelPPINMSR = 0x0000004F;

        /// <summary>
        /// Identifies AMD's PPIN control MSR.
        /// </summary>
        private const uint AmdPPINControlMSR = 0xC00102F0;

        /// <summary>
        /// Identifies AMD's PPIN value MSR.
        /// </summary>
        private const uint AmdPPINMSR = 0xC00102F1;

        /// <summary>
        /// Selects the PPIN enable bit in either vendor's control MSR.
        /// </summary>
        private const ulong PPINEnabledMask = 1UL << 1;

        #endregion

        #region Internal

        /// <summary>
        /// Reads PPIN from Linux topology or from an enabled, supported CPU MSR.
        /// </summary>
        /// <param name="access">The CPU access implementation.</param>
        /// <param name="vendor">The CPU vendor.</param>
        /// <param name="family">The decoded CPU family.</param>
        /// <param name="model">The decoded CPU model.</param>
        /// <param name="maximumBasicLeaf">The maximum basic CPUID leaf.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended CPUID leaf.</param>
        /// <param name="target">A logical processor in the requested physical package.</param>
        /// <param name="linuxSysfsRoot">The Linux sysfs root, or <see langword="null"/> to omit the sysfs lookup.</param>
        /// <returns>The PPIN, or <see langword="null"/> if it cannot be read.</returns>
        internal static ulong? Read(
            ICPUAccess access,
            CPUVendor vendor,
            int family,
            int model,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf,
            CPULogicalProcessorTarget target,
            string linuxSysfsRoot)
        {
            if (PlatformOperatingSystem.IsLinux() && !string.IsNullOrWhiteSpace(linuxSysfsRoot))
            {
                var processorIndex = target.Group * ProcessorsPerGroup + target.Number;

                var path = Path.Combine(linuxSysfsRoot, "devices", "system", "cpu",
                    "cpu" + processorIndex.ToString(CultureInfo.InvariantCulture), "topology", "ppin");

                try
                {
                    // Linux enables PPIN during CPU initialization and exposes one value per physical package.
                    if (TryParseLinuxPPIN(File.ReadAllText(path), out var linuxPPIN))
                    {
                        return linuxPPIN;
                    }
                }
                catch (Exception)
                {
                    // Missing files and restricted permissions must not suppress the CPU package.
                }
            }

            return ReadFromMSR(access, vendor, family, model, maximumBasicLeaf, maximumExtendedLeaf, target);
        }

        /// <summary>
        /// Reads a PPIN from the vendor's MSRs when CPU enumeration and the enable bit permit it.
        /// </summary>
        /// <param name="access">The CPU access implementation.</param>
        /// <param name="vendor">The CPU vendor.</param>
        /// <param name="family">The decoded CPU family.</param>
        /// <param name="model">The decoded CPU model.</param>
        /// <param name="maximumBasicLeaf">The maximum basic CPUID leaf.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended CPUID leaf.</param>
        /// <param name="target">A logical processor in the requested physical package.</param>
        /// <returns>The PPIN, or <see langword="null"/> if it cannot be read.</returns>
        internal static ulong? ReadFromMSR(
            ICPUAccess access,
            CPUVendor vendor,
            int family,
            int model,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf,
            CPULogicalProcessorTarget target)
        {
            if (!IsSupported(access, vendor, family, model, maximumBasicLeaf, maximumExtendedLeaf, target))
            {
                return null;
            }

            var controlMSR = vendor == CPUVendor.Intel ? IntelPPINControlMSR : AmdPPINControlMSR;
            var ppinMSR    = vendor == CPUVendor.Intel ? IntelPPINMSR        : AmdPPINMSR;

            try
            {
                // A locked or disabled PPIN must not be enabled merely for hardware discovery.
                if (!access.TryReadMSR(target, controlMSR, out var control, out _)
                 || (control & PPINEnabledMask) == 0
                 || !access.TryReadMSR(target, ppinMSR, out var ppin, out _)
                 || ppin == 0)
                {
                    return null;
                }

                return ppin;
            }
            catch (Exception)
            {
                // Failure to read an optional identifier must not suppress the CPU package.
                return null;
            }
        }

        /// <summary>
        /// Parses the hexadecimal PPIN shown in Linux CPU topology.
        /// </summary>
        /// <param name="text">The topology file contents.</param>
        /// <param name="ppin">The parsed nonzero PPIN when the method succeeds.</param>
        /// <returns><see langword="true"/> if the file contains a valid PPIN.</returns>
        internal static bool TryParseLinuxPPIN(string text, out ulong ppin)
        {
            var value = text?.Trim();

            if (value != null && value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(2);
            }

            return ulong.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ppin)
                && ppin != 0;
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks the vendor's PPIN CPUID bit or one of Intel's older PPIN-capable server models.
        /// </summary>
        /// <param name="access">The CPU access implementation.</param>
        /// <param name="vendor">The CPU vendor.</param>
        /// <param name="family">The decoded CPU family.</param>
        /// <param name="model">The decoded CPU model.</param>
        /// <param name="maximumBasicLeaf">The maximum basic CPUID leaf.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended CPUID leaf.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <returns><see langword="true"/> if the processor advertises PPIN support.</returns>
        private static bool IsSupported(
            ICPUAccess access,
            CPUVendor vendor,
            int family,
            int model,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf,
            CPULogicalProcessorTarget target)
        {
            try
            {
                if (vendor == CPUVendor.Amd)
                {
                    return maximumExtendedLeaf >= AmdExtendedFeaturesLeaf
                        && access.TryExecuteCPUID(target, AmdExtendedFeaturesLeaf, 0, out var amdFeatures, out _)
                        && (amdFeatures.Ebx & (1u << AmdPPINFeatureBit)) != 0;
                }

                if (vendor != CPUVendor.Intel)
                {
                    return false;
                }

                if (maximumBasicLeaf >= IntelStructuredFeaturesLeaf
                 && access.TryExecuteCPUID(target, IntelStructuredFeaturesLeaf, 0, out var structured, out _)
                 && structured.Eax >= IntelPPINFeatureSubleaf
                 && access.TryExecuteCPUID(target, IntelStructuredFeaturesLeaf, IntelPPINFeatureSubleaf, out var intelFeatures, out _)
                 && (intelFeatures.Ebx & IntelPPINFeatureMask) != 0)
                {
                    return true;
                }

                // These older server models predate architectural PPIN enumeration through CPUID.7.1.
                return family == IntelFamily6
                    && (model == IntelModelIvyBridgeX       || model == IntelModelHaswellX
                     || model == IntelModelBroadwellX       || model == IntelModelSkylakeX
                     || model == IntelModelBroadwellD       || model == IntelModelXeonPhiKNL
                     || model == IntelModelIceLakeX         || model == IntelModelIceLakeD
                     || model == IntelModelXeonPhiKNM       || model == IntelModelSapphireRapidsX
                     || model == IntelModelEmeraldRapidsX);
            }
            catch (Exception)
            {
                return false;
            }
        }

        #endregion
    }
}
