// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using System.Text;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides the memory extension profile decoder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MemoryExtensionProfileDecoder
    {
        #region Fields

        /// <summary>
        /// Stores the known EXPO signature entries used by this component.
        /// </summary>
        private static readonly byte[] s_EXPOSignature = Encoding.ASCII.GetBytes("EXPO");

        /// <summary>
        /// Stores the known XMP signature entries used by this component.
        /// </summary>
        private static readonly byte[] s_XMPSignature  = Encoding.ASCII.GetBytes("XMP");

        /// <summary>
        /// Defines the byte offset used to locate DDR5 XMP header offset in the native payload.
        /// </summary>
        private const int    DDR5XMPHeaderOffset                       = 0x2DC;

        /// <summary>
        /// Defines the byte offset used to locate DDR5 XMP profile offset in the native payload.
        /// </summary>
        private const int    DDR5XMPProfileOffset                      = 0x31C;

        /// <summary>
        /// Defines the fixed DDR5 XMP profile stride value used by this component.
        /// </summary>
        private const int    DDR5XMPProfileStride                      = 0x40;

        /// <summary>
        /// Defines the expected size of DDR5 XMP maximum profile count.
        /// </summary>
        private const int    DDR5XMPMaximumProfileCount                = 5;

        /// <summary>
        /// Defines the expected size of DDR5 EXPO maximum profile count.
        /// </summary>
        private const int    DDR5EXPOMaximumProfileCount               = 2;

        /// <summary>
        /// Defines the fixed DDR5 EXPO profile voltage offset from signature value used by this component.
        /// </summary>
        private const int    DDR5EXPOProfileVoltageOffsetFromSignature = 10;

        /// <summary>
        /// Defines the fixed DDR5 EXPO profile stride value used by this component.
        /// </summary>
        private const int    DDR5EXPOProfileStride                     = 40;

        /// <summary>
        /// Defines the fixed DDR5 XMP signature value used by this component.
        /// </summary>
        private const ushort DDR5XMPSignature                          = 0x4A0C;

        #endregion

        #region Public

        /// <summary>
        /// Processes decode for the memory extension profile decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The decode entries.</returns>
        public static IReadOnlyList<MemoryExtensionProfile> Decode(byte[] SPD)
        {
            var profiles = new List<MemoryExtensionProfile>();

            AddDDR5XMPProfiles(profiles, SPD);

            AddDDR5EXPOProfiles(profiles, SPD);

            AddASCIIProfileIfPresent(profiles, SPD, s_XMPSignature , MemoryExtensionProfileKind.XMP );
            AddASCIIProfileIfPresent(profiles, SPD, s_EXPOSignature, MemoryExtensionProfileKind.EXPO);

            return profiles;
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds ASCII profile if present.
        /// </summary>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        private static void AddASCIIProfileIfPresent(
            List<MemoryExtensionProfile> profiles,
            byte[] SPD,
            byte[] signature,
            MemoryExtensionProfileKind kind)
        {
            var offset = IndexOf(SPD, signature);

            if (offset < 0
             || profiles.Any(profile => profile.ProfileKind == kind))
            {
                return;
            }

            profiles.Add(new MemoryExtensionProfile(kind, offset, string.Empty, hasASCIISignature: true));
        }

        /// <summary>
        /// Adds DDR5 XMP profiles.
        /// </summary>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void AddDDR5XMPProfiles(List<MemoryExtensionProfile> profiles, byte[] SPD)
        {
            // The XMP directory has a fixed location in DDR5 SPD. Validate the complete header before reading revision,
            // PMIC, or voltage-step fields from it.
            if (!ByteArrayExtensions.HasRange(SPD, DDR5XMPHeaderOffset, 9)
             || SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, DDR5XMPHeaderOffset) != DDR5XMPSignature)
            {
                return;
            }

            var revision                  = SPDDecoderUtilities.DecodeRevision(SPD[DDR5XMPHeaderOffset + 2]);
            int PMICCount                 = SPD[DDR5XMPHeaderOffset + 7];
            int PMICVoltageStepMillivolts = (SPD[DDR5XMPHeaderOffset + 8] & 0x04) != 0 ? 10 : 5;

            // Profiles occupy fixed-size slots. Stop rather than skip when the remaining SPD image is truncated because
            // no later slot can be complete either.
            for (int profileIndex = 0; profileIndex < DDR5XMPMaximumProfileCount; ++profileIndex)
            {
                int offset = DDR5XMPProfileOffset + profileIndex * DDR5XMPProfileStride;

                if (!ByteArrayExtensions.HasRange(SPD, offset, DDR5XMPProfileStride))
                {
                    return;
                }

                if (StartsWith(SPD, offset, s_EXPOSignature))
                {
                    // Some modules place an EXPO block where another XMP slot would normally begin. Its parser owns the
                    // remaining extension data and prevents it from being misclassified as XMP.
                    return;
                }

                var minimumCycleTimePicoseconds = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, offset + 5);

                if (minimumCycleTimePicoseconds < 10
                 || minimumCycleTimePicoseconds == 0xFFFF)
                {
                    continue;
                }

                // Voltage bytes use the PMIC step size declared by the header. Preserve their source offsets so reports
                // can trace every decoded rail back to the original SPD payload.
                var voltages = new[]
                {
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(offset + 1, MemoryVoltageRail.VDD             , SPD[offset + 1]),
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(offset + 2, MemoryVoltageRail.VDDQ            , SPD[offset + 2]),
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(offset    , MemoryVoltageRail.VPP             , SPD[offset]    ),
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(offset + 4, MemoryVoltageRail.MemoryController, SPD[offset + 4]),
                };

                profiles.Add(
                    new MemoryExtensionProfile(
                        MemoryExtensionProfileKind.XMP,
                        offset,
                        revision,
                        profileIndex + 1,
                        PMICCount: PMICCount,
                        PMICVoltageStepMillivolts: PMICVoltageStepMillivolts,
                        voltages: voltages));
            }
        }

        /// <summary>
        /// Adds DDR5 EXPO profiles.
        /// </summary>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void AddDDR5EXPOProfiles(List<MemoryExtensionProfile> profiles, byte[] SPD)
        {
            var signatureOffset = IndexOf(SPD, s_EXPOSignature);

            if (signatureOffset < 0
             || !ByteArrayExtensions.HasRange(SPD, signatureOffset, 8))
            {
                return;
            }

            var revision                  = SPDDecoderUtilities.DecodeRevision(SPD[signatureOffset + 4]);
            int PMICVoltageStepMillivolts = (SPD[signatureOffset + 7] & 0x01) != 0 ? 10 : 5;

            // Advance by the format-defined stride and verify each profile's voltage bytes are present.
            for (int profileIndex = 0; profileIndex < DDR5EXPOMaximumProfileCount; ++profileIndex)
            {
                int profileEnableNibble = (SPD[signatureOffset + 5] >> (profileIndex * 4)) & 0x0F;

                if ((profileEnableNibble & 0x01) == 0)
                {
                    continue;
                }

                int profileTimingNibble = (SPD[signatureOffset + 6] >> (profileIndex * 4)) & 0x0F;
                int voltageOffset       = signatureOffset
                                        + DDR5EXPOProfileVoltageOffsetFromSignature
                                        + profileIndex * DDR5EXPOProfileStride;

                if (!ByteArrayExtensions.HasRange(SPD, voltageOffset, 4))
                {
                    return;
                }

                var voltages = new List<MemoryVoltageData>
                {
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(voltageOffset    , MemoryVoltageRail.VDD , SPD[voltageOffset]    ),
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(voltageOffset + 1, MemoryVoltageRail.VDDQ, SPD[voltageOffset + 1]),
                    MemoryVoltageDecoder.CreateDDR5ProfileVoltage(voltageOffset + 2, MemoryVoltageRail.VPP , SPD[voltageOffset + 2]),
                };

                if (SPD[voltageOffset + 3] != 0)
                {
                    voltages.Add(
                        MemoryVoltageDecoder.CreateDDR5ProfileVoltage(
                            voltageOffset + 3,
                            MemoryVoltageRail.VDDP,
                            SPD[voltageOffset + 3]));
                }

                profiles.Add(
                    new MemoryExtensionProfile(
                        MemoryExtensionProfileKind.EXPO,
                        voltageOffset,
                        revision,
                        profileIndex + 1,
                        PMICVoltageStepMillivolts: PMICVoltageStepMillivolts,
                        profileFlags: (byte)profileEnableNibble,
                        timingFlags: (byte)profileTimingNibble,
                        voltages: voltages));
            }
        }

        /// <summary>
        /// Processes index of for the memory extension profile decoder component.
        /// </summary>
        /// <param name="haystack">The haystack used by the operation.</param>
        /// <param name="needle">The needle used by the operation.</param>
        /// <returns>The value produced by index of.</returns>
        private static int IndexOf(byte[] haystack, byte[] needle)
        {
            // Search the raw SPD extension payload without text decoding; profile signatures can
            // contain arbitrary binary bytes.
            if (haystack == null || needle == null || needle.Length == 0 || needle.Length > haystack.Length)
            {
                return -1;
            }

            // Test every viable starting offset until the complete byte signature matches.
            for (int i = 0; i <= haystack.Length - needle.Length; ++i)
            {
                bool found = true;

                for (int j = 0; j < needle.Length; ++j)
                {
                    if (haystack[i + j] != needle[j])
                    {
                        found = false;

                        break;
                    }
                }

                if (found)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Starts s with.
        /// </summary>
        /// <param name="haystack">The haystack used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="needle">The needle used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool StartsWith(byte[] haystack, int offset, byte[] needle)
        {
            if (!ByteArrayExtensions.HasRange(haystack, offset, needle?.Length ?? 0))
            {
                return false;
            }

            for (int i = 0; i < needle.Length; ++i)
            {
                if (haystack[offset + i] != needle[i])
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
