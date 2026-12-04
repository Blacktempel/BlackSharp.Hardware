// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Chipset.Models;

namespace BlackSharp.Hardware.Chipset.Detection
{
    /// <summary>
    /// Provides the AMD PMT clock layout database implementation used by the hardware monitoring system.
    /// </summary>
    public static class AmdPmtClockLayoutDatabase
    {
        #region Fields

        /// <summary>
        /// Stores the known layouts entries used by this component.
        /// </summary>
        private static readonly AmdPmtClockLayoutInfo[]              s_layouts         =
        {
            new AmdPmtClockLayoutInfo(0x1E0001, 0x570 , 0x460, 0x464, -1   ),
            new AmdPmtClockLayoutInfo(0x1E0002, 0x570 , 0x474, 0x478, -1   ),
            new AmdPmtClockLayoutInfo(0x1E0003, 0x608 , 0x298, 0x29C, -1   ),
            new AmdPmtClockLayoutInfo(0x1E0004, 0x608 , 0x298, 0x29C, -1   ),
            new AmdPmtClockLayoutInfo(0x1E0005, 0x608 , 0x298, 0x29C, -1   ),
            new AmdPmtClockLayoutInfo(0x1E000A, 0x608 , 0x298, 0x29C, -1   ),
            new AmdPmtClockLayoutInfo(0x1E0101, 0x608 , 0x298, 0x29C, -1   ),
            new AmdPmtClockLayoutInfo(0x260001, 0x608 , 0x28 , 0x2C , -1   ),
            new AmdPmtClockLayoutInfo(0x370000, 0x884 , 0x4B4, 0x4B8, -1   ),
            new AmdPmtClockLayoutInfo(0x370001, 0x88C , 0x5A4, 0x5A8, -1   ),
            new AmdPmtClockLayoutInfo(0x370002, 0x8AC , 0x5AC, 0x5B0, -1   ),
            new AmdPmtClockLayoutInfo(0x370003, 0x8C8 , 0x5CC, 0x5D0, -1   ),
            new AmdPmtClockLayoutInfo(0x370004, 0x8C8 , 0x5CC, 0x5D0, -1   ),
            new AmdPmtClockLayoutInfo(0x370005, 0x8C0 , 0x5E8, 0x5EC, -1   ),
            new AmdPmtClockLayoutInfo(0x400001, 0x8D0 , 0x624, 0x628, -1   ),
            new AmdPmtClockLayoutInfo(0x400002, 0x8D0 , 0x63C, 0x640, -1   ),
            new AmdPmtClockLayoutInfo(0x400003, 0x944 , 0x660, 0x664, -1   ),
            new AmdPmtClockLayoutInfo(0x400004, 0x944 , 0x664, 0x668, -1   ),
            new AmdPmtClockLayoutInfo(0x400005, 0x944 , 0x664, 0x668, -1   ),
            new AmdPmtClockLayoutInfo(0x450004, 0xAA4 , 0x6A4, 0x6A8, -1   ),
            new AmdPmtClockLayoutInfo(0x450005, 0xAB0 , 0x6B0, 0x6B4, -1   ),
            new AmdPmtClockLayoutInfo(0x240002, 0x7E4 , 0xBC , 0xC4 , -1   ),
            new AmdPmtClockLayoutInfo(0x240502, 0x7E4 , 0xBC , 0xC4 , -1   ),
            new AmdPmtClockLayoutInfo(0x240802, 0x7E0 , 0xBC , 0xC4 , -1   ),
            new AmdPmtClockLayoutInfo(0x240902, 0x514 , 0xBC , 0xC4 , -1   ),
            new AmdPmtClockLayoutInfo(0x240003, 0x18AC, 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x240503, 0xD7C , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x240603, 0xAB0 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x240703, 0x7E4 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x240803, 0x7E4 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x240903, 0x518 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x2D0008, 0x1AB0, 0xD0 , 0xD8 , -1   ),
            new AmdPmtClockLayoutInfo(0x2D0803, 0x894 , 0xBC , 0xC4 , -1   ),
            new AmdPmtClockLayoutInfo(0x2D0903, 0x7E4 , 0xBC , 0xC4 , -1   ),
            new AmdPmtClockLayoutInfo(0x380005, 0x1BB0, 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380505, 0xF30 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380605, 0xC10 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380705, 0x8F0 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380804, 0x8A4 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380805, 0x8F0 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380904, 0x5A4 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x380905, 0x5D0 , 0xC0 , 0xC8 , -1   ),
            new AmdPmtClockLayoutInfo(0x540100, 0x618 , 0x158, 0x15C, -1   ),
            new AmdPmtClockLayoutInfo(0x540101, 0x61C , 0x158, 0x15C, -1   ),
            new AmdPmtClockLayoutInfo(0x540102, 0x66C , 0x18C, 0x190, -1   ),
            new AmdPmtClockLayoutInfo(0x540103, 0x68C , 0x18C, 0x190, -1   ),
            new AmdPmtClockLayoutInfo(0x540104, 0x6A8 , 0x1A4, 0x1A8, -1   ),
            new AmdPmtClockLayoutInfo(0x540105, 0x6B4 , 0x1A4, 0x1A8, -1   ),
            new AmdPmtClockLayoutInfo(0x540108, 0x6BC , 0x1A8, 0x1AC, -1   ),
            new AmdPmtClockLayoutInfo(0x540000, 0x828 , 0x158, 0x15C, -1   ),
            new AmdPmtClockLayoutInfo(0x540001, 0x82C , 0x158, 0x15C, -1   ),
            new AmdPmtClockLayoutInfo(0x540002, 0x87C , 0x18C, 0x190, -1   ),
            new AmdPmtClockLayoutInfo(0x540003, 0x89C , 0x18C, 0x190, -1   ),
            new AmdPmtClockLayoutInfo(0x540004, 0x8BC , 0x1A4, 0x1A8, -1   ),
            new AmdPmtClockLayoutInfo(0x540005, 0x8C8 , 0x1A4, 0x1A8, -1   ),
            new AmdPmtClockLayoutInfo(0x540208, 0x8D0 , 0x1A8, 0x1AC, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0002, 0x1E3C, 0x16C, 0x174, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0003, 0x1E48, 0x174, 0x17C, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0102, 0x1A14, 0x16C, 0x174, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0103, 0x1A20, 0x174, 0x17C, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0202, 0x15EC, 0x16C, 0x174, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0203, 0x15F8, 0x174, 0x17C, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0302, 0xD9C , 0x16C, 0x174, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0303, 0xDA8 , 0x174, 0x17C, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0402, 0x974 , 0x16C, 0x174, -1   ),
            new AmdPmtClockLayoutInfo(0x5C0403, 0x980 , 0x174, 0x17C, -1   ),
            new AmdPmtClockLayoutInfo(0x4C0003, 0xB18 , 0x37C, 0x380, 0x384),
            new AmdPmtClockLayoutInfo(0x4C0004, 0xB1C , 0x37C, 0x380, 0x384),
            new AmdPmtClockLayoutInfo(0x4C0005, 0xAF8 , 0x37C, 0x380, 0x384),
            new AmdPmtClockLayoutInfo(0x4C0006, 0xAFC , 0x37C, 0x380, 0x384),
            new AmdPmtClockLayoutInfo(0x4C0007, 0xB00 , 0x380, 0x384, 0x388),
            new AmdPmtClockLayoutInfo(0x4C0008, 0xAF0 , 0x370, 0x374, 0x378),
            new AmdPmtClockLayoutInfo(0x4C0009, 0xB00 , 0x37C, 0x380, 0x384),
            new AmdPmtClockLayoutInfo(0x621102, 0x724 , 0x1A0, 0x1A4, -1   ),
            new AmdPmtClockLayoutInfo(0x621202, 0x994 , 0x1C4, 0x1C8, -1   ),
            new AmdPmtClockLayoutInfo(0x620205, 0x994 , 0x11C, 0x12C, 0x13C),
            new AmdPmtClockLayoutInfo(0x620105, 0x724 , 0x1C4, 0x1C8, -1   ),
            new AmdPmtClockLayoutInfo(0x730204, 0xB1C , 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x730404, 0x1004, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x730604, 0x14EC, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x730804, 0x19D4, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x730A04, 0x1EBC, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x730C04, 0x23A4, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x730E04, 0x288C, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x731004, 0x2D74, 0x1E8, 0x1F0, -1   ),
            new AmdPmtClockLayoutInfo(0x190001, 0x400 , 0x84 , -1   , -1   ),
            new AmdPmtClockLayoutInfo(0x190101, 0x400 , 0x84 , -1   , -1   ),
            new AmdPmtClockLayoutInfo(0x190201, 0x400 , 0x84 , -1   , -1   ),
            new AmdPmtClockLayoutInfo(0x2B0000, 0x400 , 0x84 , -1   , -1   ),
            new AmdPmtClockLayoutInfo(0x2D0208, 0x1000, 0xD0 , 0xD8 , -1   ),
            new AmdPmtClockLayoutInfo(0x470004, 0x1D00, 0x178, 0x180, -1   ),
        };

        /// <summary>
        /// Stores the known read only layouts entries used by this component.
        /// </summary>
        private static readonly IReadOnlyList<AmdPmtClockLayoutInfo> s_readOnlyLayouts = Array.AsReadOnly(s_layouts);

        #endregion

        #region Public

        /// <summary>
        /// Retrieves layouts.
        /// </summary>
        /// <returns>The requested layouts entries.</returns>
        public static IReadOnlyList<AmdPmtClockLayoutInfo> GetLayouts()
        {
            return s_readOnlyLayouts;
        }

        /// <summary>
        /// Attempts to get.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="layout">When this method returns, contains the layout result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGet(uint version, out AmdPmtClockLayoutInfo layout)
        {
            return s_layouts.TryGetFirst(candidate => candidate.Version == version, out layout);
        }

        #endregion
    }
}
